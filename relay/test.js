'use strict';
// Local check: fake laptop + fake phone against server.js. Run: node test.js
const assert = require('assert');
const crypto = require('crypto');
const WebSocket = require('ws');
const { server, idOf } = require('./server');

const secret = crypto.randomBytes(32).toString('base64');
const id = idOf(secret);
let base;

function post(path, body, headers) {
  return fetch(base + path, { method: 'POST', body, headers: Object.assign({ 'Content-Type': 'text/plain' }, headers || {}) });
}

function laptop(sec, lid) {
  return new Promise((resolve, reject) => {
    const ws = new WebSocket(base.replace('http', 'ws') + '/link?id=' + lid, { headers: { 'X-Tepi-Link': sec } });
    ws.on('open', () => resolve(ws));
    ws.on('unexpected-response', (req, res) => reject(new Error('status ' + res.statusCode)));
    ws.on('error', reject);
  });
}

async function main() {
  await new Promise((r) => server.listen(0, '127.0.0.1', r));
  base = 'http://127.0.0.1:' + server.address().port;

  let r = await fetch(base + '/healthz');
  assert.strictEqual(r.status, 200);
  console.log('ok healthz');

  r = await post('/x/' + id + '/phone/events', 'x');
  assert.strictEqual(r.status, 503);
  console.log('ok offline 503');

  // Wrong secret for this id
  await assert.rejects(laptop(crypto.randomBytes(32).toString('base64'), id), /403/);
  console.log('ok impersonation refused');

  const ws = await laptop(secret, id);
  ws.on('message', (data) => {
    const m = JSON.parse(data.toString());
    if (m.t !== 'req') return;
    assert.ok(!('origin' in m.headers) && !('cookie' in m.headers));
    const body = Buffer.from(m.bodyBase64, 'base64').toString();
    // events: long poll, answered late; others right away
    const delay = m.path === '/phone/events' ? 800 : 0;
    setTimeout(() => ws.send(JSON.stringify({ t: 'res', rid: m.rid, status: 200, headers: { 'X-Tepi-Mac': 'mac-' + m.headers['x-tepi-nonce'] }, bodyBase64: Buffer.from(m.method + ' ' + m.path + ' ' + body.length).toString('base64') })), delay);
  });

  const t0 = Date.now();
  const slow = post('/x/' + id + '/phone/events', 'poll', { 'X-Tepi-Nonce': 'n1', 'X-Tepi-Time': '1', 'X-Tepi-Mac': 'm', Cookie: 'no', Origin: 'https://evil' });
  const fast = await post('/x/' + id + '/phone/decide', 'hello', { 'X-Tepi-Nonce': 'n2' });
  assert.strictEqual(fast.status, 200);
  assert.strictEqual(fast.headers.get('x-tepi-mac'), 'mac-n2');
  assert.strictEqual(await fast.text(), 'POST /phone/decide 5');
  assert.ok(Date.now() - t0 < 700, 'fast not blocked by long poll');
  const s = await slow;
  assert.strictEqual(await s.text(), 'POST /phone/events 4');
  console.log('ok multiplexed, long poll does not block');

  // Put-sized chunk: 384 KB sealed + base64 twice
  const big = crypto.randomBytes(384 * 1024 * 4 / 3 + 100).toString('base64').substring(0, 700 * 1024);
  r = await post('/x/' + id + '/phone/put', big, { 'X-Tepi-Nonce': 'n3' });
  assert.strictEqual(await r.text(), 'POST /phone/put ' + big.length);
  console.log('ok 700 KB body');

  r = await post('/x/' + id + '/phone/put', Buffer.alloc(1024 * 1024 + 1, 65));
  assert.strictEqual(r.status, 413);
  console.log('ok over 1 MB refused');

  r = await post('/x/' + id + '/admin', 'x');
  assert.strictEqual(r.status, 404);
  r = await post('/x/' + id + '/phone/../x', 'x');
  assert.strictEqual(r.status, 404);
  console.log('ok path guard');

  // Newer link replaces older
  const ws2 = await laptop(secret, id);
  await new Promise((res) => ws.once('close', res));
  ws2.on('message', (data) => {
    const m = JSON.parse(data.toString());
    if (m.t === 'req') ws2.send(JSON.stringify({ t: 'res', rid: m.rid, status: 403, headers: {}, bodyBase64: '' }));
  });
  r = await post('/x/' + id + '/phone/pair', 'x');
  assert.strictEqual(r.status, 403);
  console.log('ok replace + status passthrough');

  // /stats: hidden without RELAY_ADMIN, 403 on a wrong key, counters on the right one
  delete process.env.RELAY_ADMIN;
  r = await fetch(base + '/stats', { headers: { 'X-Relay-Admin': 'anything' } });
  assert.strictEqual(r.status, 404);
  process.env.RELAY_ADMIN = 'admin-' + crypto.randomBytes(8).toString('hex');
  r = await fetch(base + '/stats');
  assert.strictEqual(r.status, 403);
  r = await fetch(base + '/stats', { headers: { 'X-Relay-Admin': 'wrong' } });
  assert.strictEqual(r.status, 403);
  r = await fetch(base + '/stats', { headers: { 'X-Relay-Admin': process.env.RELAY_ADMIN } });
  assert.strictEqual(r.status, 200);
  const st = await r.json();
  const raw = JSON.stringify(st);
  assert.ok(!raw.includes(id) && !raw.includes(secret), 'no full id or secret in stats');
  const mine = st.perLaptop[id.substring(0, 8)];
  assert.ok(mine && mine.online && mine.links === 2 && st.laptops === 1);
  // events, decide, put, pair (413 and bad paths never reach the laptop)
  assert.strictEqual(mine.requests, 4);
  assert.strictEqual(mine.bytesIn, 4 + 5 + big.length + 1);
  assert.ok(mine.bytesOut > 0 && st.totals.requests === 4 && st.uptime >= 0);
  assert.strictEqual(Object.values(mine.bytesPerDay).reduce((a, b) => a + b, 0), mine.bytesIn + mine.bytesOut);
  r = await fetch(base + '/healthz');
  const hz = await r.json();
  assert.ok(hz.ok && hz.laptops === 1 && !('perLaptop' in hz));
  console.log('ok stats guarded + counts');

  ws2.close();
  await new Promise((res) => ws2.once('close', res));
  await new Promise((res) => setTimeout(res, 50));
  r = await post('/x/' + id + '/phone/events', 'x');
  assert.strictEqual(r.status, 503);
  r = await fetch(base + '/stats', { headers: { 'X-Relay-Admin': process.env.RELAY_ADMIN } });
  const after = (await r.json()).perLaptop[id.substring(0, 8)];
  assert.ok(!after.online && after.linkUpSince === null && after.requests === 4);
  console.log('ok offline after close');

  console.log('ALL OK');
  server.close();
  process.exit(0);
}

main().catch((e) => { console.error('FAIL', e); process.exit(1); });
