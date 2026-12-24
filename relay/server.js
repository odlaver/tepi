'use strict';
// Tepi relay: laptop holds an outbound WebSocket, phone requests ride through it.
// Bodies stay sealed end to end (laptop<->phone key); relay never sees plaintext.
const http = require('http');
const crypto = require('crypto');
const { WebSocketServer } = require('ws');

const PORT = parseInt(process.env.PORT || '8787', 10);
const HOST = process.env.HOST || '0.0.0.0';
// Behind cloudflared every socket is local: trust CF-Connecting-IP
const TRUST_CF = process.env.TRUST_CF !== '0';
const BODY_MAX = 1024 * 1024;
const WS_MAX = 4 * 1024 * 1024;
const WAIT_MS = 90 * 1000;
const PING_MS = 25 * 1000;
const PENDING_MAX = 16;
// Per IP per minute
const RATE_X = parseInt(process.env.RATE_X || '600', 10);
const RATE_LINK = parseInt(process.env.RATE_LINK || '20', 10);

const ID_RE = /^[0-9a-f]{32}$/;
const PATH_RE = /^phone\/[a-z]{1,16}$/;
const PASS_HEADERS = ['content-type', 'x-tepi-mac', 'x-tepi-time', 'x-tepi-nonce'];

// id -> { ws, pending: Map(rid -> {res, timer}) }
const laptops = new Map();
let ridSeq = 0;

// Optional admin key for GET /stats; unset = endpoint hidden (404)
const adminKey = () => process.env.RELAY_ADMIN || '';
const STARTED = Date.now();

const ALLOW = (process.env.RELAY_IDS || '').split(',').map((s) => s.trim().toLowerCase()).filter((s) => /^[0-9a-f]{8,32}$/.test(s));

function idOf(secret) {
  return crypto.createHash('sha256').update(secret, 'utf8').digest('hex').substring(0, 32);
}

function ipOf(req) {
  const cf = TRUST_CF && req.headers['cf-connecting-ip'];
  return (typeof cf === 'string' && cf) || req.socket.remoteAddress || '?';
}

// Fixed one-minute windows, small and enough
const buckets = new Map();
function allowed(kind, ip, max) {
  const key = kind + '|' + ip;
  const now = Date.now();
  let b = buckets.get(key);
  if (!b || now - b.start >= 60000) { b = { start: now, n: 0 }; buckets.set(key, b); }
  return ++b.n <= max;
}
setInterval(() => {
  const now = Date.now();
  for (const [k, b] of buckets) if (now - b.start >= 60000) buckets.delete(k);
}, 60000).unref();

// Usage counters, memory only (reset on restart). Keyed by the 8-char id prefix, never the full id.
const DAYS = 7;
const usage = new Map();
const totals = { requests: 0, bytesIn: 0, bytesOut: 0, links: 0 };
function dayKey(t) { return new Date(t).toISOString().substring(0, 10); }
function useOf(id) {
  const k = id.substring(0, 8);
  let u = usage.get(k);
  if (!u) { u = { requests: 0, bytesIn: 0, bytesOut: 0, lastSeen: 0, linkSince: 0, links: 0, days: new Map() }; usage.set(k, u); }
  return u;
}
// bytesIn = phone -> laptop body, bytesOut = laptop -> phone body
function count(id, bytesIn, bytesOut, isReq) {
  const u = useOf(id);
  const now = Date.now();
  if (isReq) { u.requests++; totals.requests++; }
  u.bytesIn += bytesIn; u.bytesOut += bytesOut;
  totals.bytesIn += bytesIn; totals.bytesOut += bytesOut;
  u.lastSeen = now;
  const d = dayKey(now);
  u.days.set(d, (u.days.get(d) || 0) + bytesIn + bytesOut);
  if (u.days.size > DAYS) for (const k of [...u.days.keys()].sort().slice(0, u.days.size - DAYS)) u.days.delete(k);
}
function isAdmin(req) {
  const got = req.headers['x-relay-admin'];
  if (typeof got !== 'string' || !got) return false;
  // Hash both sides so lengths match and the compare stays constant time
  const a = crypto.createHash('sha256').update(got, 'utf8').digest();
  const b = crypto.createHash('sha256').update(adminKey(), 'utf8').digest();
  return crypto.timingSafeEqual(a, b);
}
function iso(t) { return t ? new Date(t).toISOString() : null; }
function stats() {
  const laps = {};
  for (const [k, u] of usage) {
    const days = {};
    for (const d of [...u.days.keys()].sort()) days[d] = u.days.get(d);
    laps[k] = {
      online: u.linkSince > 0,
      requests: u.requests, bytesIn: u.bytesIn, bytesOut: u.bytesOut,
      lastSeen: iso(u.lastSeen), linkUpSince: iso(u.linkSince), links: u.links,
      bytesPerDay: days,
    };
  }
  return { ok: true, startedAt: iso(STARTED), uptime: Math.floor((Date.now() - STARTED) / 1000), laptops: laptops.size, totals: Object.assign({}, totals), perLaptop: laps };
}

// Debug trail: endpoint + status only, never bodies
function trail(id, path, status) {
  if (process.env.RELAY_LOG === '0') return;
  console.log(new Date().toISOString(), 'req', (id || '-').substring(0, 8), path, status);
}

function json(res, status, obj) {
  const body = JSON.stringify(obj);
  res.writeHead(status, { 'Content-Type': 'application/json', 'Content-Length': Buffer.byteLength(body), 'Cache-Control': 'no-store' });
  res.end(body);
}

function readBody(req, max) {
  return new Promise((resolve, reject) => {
    const tooBig = () => Object.assign(new Error('too big'), { code: 413 });
    if (parseInt(req.headers['content-length'] || '0', 10) > max) { reject(tooBig()); req.resume(); return; }
    const parts = [];
    let size = 0;
    // Over the cap: drain, keep nothing, answer 413
    req.on('data', (c) => {
      size += c.length;
      if (size <= max) parts.push(c);
    });
    req.on('end', () => (size > max ? reject(tooBig()) : resolve(Buffer.concat(parts))));
    req.on('error', reject);
  });
}

async function forward(req, res, id, path) {
  if (!allowed('x', ipOf(req), RATE_X)) return json(res, 429, { ok: false, error: 'rate' });
  const lap = laptops.get(id);
  if (!lap) { trail(id, path, 503); return json(res, 503, { ok: false, error: 'offline' }); }
  if (lap.pending.size >= PENDING_MAX) return json(res, 429, { ok: false, error: 'busy' });
  let body;
  try { body = await readBody(req, BODY_MAX); }
  catch (e) { return json(res, e.code === 413 ? 413 : 400, { ok: false, error: e.code === 413 ? 'too big' : 'body' }); }
  // Laptop may have dropped while the body arrived
  const cur = laptops.get(id);
  if (!cur || cur.ws.readyState !== 1) return json(res, 503, { ok: false, error: 'offline' });
  const headers = {};
  for (const h of PASS_HEADERS) if (typeof req.headers[h] === 'string') headers[h] = req.headers[h];
  count(id, body.length, 0, true);
  const rid = (++ridSeq).toString(36);
  const msg = JSON.stringify({ t: 'req', rid, method: req.method, path: '/' + path, headers, bodyBase64: body.toString('base64') });
  const timer = setTimeout(() => {
    cur.pending.delete(rid);
    json(res, 504, { ok: false, error: 'timeout' });
  }, WAIT_MS);
  cur.pending.set(rid, { res, timer, id, path });
  // Phone gave up: free the slot
  res.on('close', () => { if (cur.pending.delete(rid)) clearTimeout(timer); });
  cur.ws.send(msg, (err) => {
    if (!err) return;
    const p = cur.pending.get(rid);
    if (!p) return;
    cur.pending.delete(rid);
    clearTimeout(p.timer);
    json(res, 502, { ok: false, error: 'send' });
  });
}

function answer(lap, data) {
  let m;
  try { m = JSON.parse(data); } catch (e) { return; }
  if (!m || typeof m !== 'object') return;
  if (m.t === 'pong') return;
  if (m.t !== 'res' || typeof m.rid !== 'string') return;
  const p = lap.pending.get(m.rid);
  if (!p) return;
  lap.pending.delete(m.rid);
  clearTimeout(p.timer);
  const status = Number.isInteger(m.status) && m.status >= 200 && m.status <= 599 ? m.status : 502;
  let body;
  try { body = Buffer.from(typeof m.bodyBase64 === 'string' ? m.bodyBase64 : '', 'base64'); } catch (e) { body = Buffer.alloc(0); }
  const out = { 'Content-Length': body.length, 'Cache-Control': 'no-store', 'Content-Type': 'text/plain' };
  if (m.headers && typeof m.headers === 'object') {
    for (const [k, v] of Object.entries(m.headers)) {
      const lk = String(k).toLowerCase();
      if (typeof v === 'string' && (lk === 'x-tepi-mac' || lk === 'content-type') && !/[\r\n]/.test(v)) out[lk === 'x-tepi-mac' ? 'X-Tepi-Mac' : 'Content-Type'] = v;
    }
  }
  trail(p.id, p.path, status);
  count(p.id, 0, body.length, false);
  p.res.writeHead(status, out);
  p.res.end(body);
}

function dropLaptop(id, lap, why) {
  if (laptops.get(id) === lap) laptops.delete(id);
  for (const [, p] of lap.pending) { clearTimeout(p.timer); json(p.res, 502, { ok: false, error: why }); }
  lap.pending.clear();
}

const server = http.createServer((req, res) => {
  const url = new URL(req.url, 'http://relay');
  if (url.pathname === '/healthz') return json(res, 200, { ok: true, laptops: laptops.size, uptime: Math.floor((Date.now() - STARTED) / 1000) });
  if (url.pathname === '/stats') {
    if (!adminKey() || req.method !== 'GET') return json(res, 404, { ok: false, error: 'path' });
    if (!allowed('admin', ipOf(req), 30)) return json(res, 429, { ok: false, error: 'rate' });
    if (!isAdmin(req)) return json(res, 403, { ok: false, error: 'forbidden' });
    return json(res, 200, stats());
  }
  const m = /^\/x\/([^/]+)\/(.+)$/.exec(url.pathname);
  if (m) {
    if (!ID_RE.test(m[1]) || !PATH_RE.test(m[2])) return json(res, 404, { ok: false, error: 'path' });
    forward(req, res, m[1], m[2]).catch(() => { if (!res.headersSent) json(res, 500, { ok: false }); });
    return;
  }
  if (url.pathname === '/') return json(res, 200, { ok: true, name: 'tepi-relay' });
  json(res, 404, { ok: false, error: 'path' });
});
server.requestTimeout = 120 * 1000;
server.headersTimeout = 30 * 1000;

const wss = new WebSocketServer({ noServer: true, maxPayload: WS_MAX, perMessageDeflate: false });

server.on('upgrade', (req, socket, head) => {
  const url = new URL(req.url, 'http://relay');
  const id = url.searchParams.get('id') || '';
  const secret = req.headers['x-tepi-link'];
  const refuse = (code, text) => { socket.write('HTTP/1.1 ' + code + ' ' + text + '\r\nConnection: close\r\nContent-Length: 0\r\n\r\n'); socket.destroy(); };
  if (url.pathname !== '/link') return refuse(404, 'Not Found');
  if (!allowed('link', ipOf(req), RATE_LINK)) return refuse(429, 'Too Many Requests');
  // Only the holder of the secret owns this id
  if (!ID_RE.test(id) || typeof secret !== 'string' || secret.length < 32 || secret.length > 256) return refuse(403, 'Forbidden');
  const want = Buffer.from(idOf(secret)), got = Buffer.from(id);
  if (want.length !== got.length || !crypto.timingSafeEqual(want, got)) return refuse(403, 'Forbidden');
  // Private relay: RELAY_IDS lists the laptops (ids or 8-char prefixes) allowed to link
  if (ALLOW.length && !ALLOW.some((a) => id.startsWith(a))) { console.log(new Date().toISOString(), 'link refused', id.substring(0, 8)); return refuse(403, 'Forbidden'); }
  wss.handleUpgrade(req, socket, head, (ws) => {
    const old = laptops.get(id);
    const lap = { ws, pending: new Map(), alive: true };
    laptops.set(id, lap);
    const u = useOf(id);
    u.linkSince = u.lastSeen = Date.now(); u.links++; totals.links++;
    // Newer replaces older
    if (old) { dropLaptop(id, old, 'replaced'); try { old.ws.close(4000, 'replaced'); } catch (e) { /* gone */ } }
    console.log(new Date().toISOString(), 'link up', id.substring(0, 8), 'laptops', laptops.size);
    ws.on('pong', () => { lap.alive = true; });
    ws.on('message', (data, isBinary) => { lap.alive = true; if (!isBinary) answer(lap, data.toString('utf8')); });
    ws.on('close', () => {
      dropLaptop(id, lap, 'offline');
      if (!laptops.has(id)) useOf(id).linkSince = 0;
      console.log(new Date().toISOString(), 'link down', id.substring(0, 8), 'laptops', laptops.size);
    });
    ws.on('error', () => { /* close follows */ });
  });
});

// Ping both ways: ws ping for us, app ping so the laptop can spot a dead link
const beat = setInterval(() => {
  for (const [id, lap] of laptops) {
    if (!lap.alive) { try { lap.ws.terminate(); } catch (e) { /* gone */ } dropLaptop(id, lap, 'offline'); continue; }
    lap.alive = false;
    try { lap.ws.ping(); lap.ws.send('{"t":"ping"}'); } catch (e) { /* close follows */ }
  }
}, PING_MS);
beat.unref();

if (require.main === module) {
  server.listen(PORT, HOST, () => console.log('tepi-relay on ' + HOST + ':' + PORT));
  const bye = () => { server.close(); for (const [, lap] of laptops) try { lap.ws.close(1001, 'bye'); } catch (e) { /* gone */ } process.exit(0); };
  process.on('SIGTERM', bye);
  process.on('SIGINT', bye);
}

module.exports = { server, idOf };
