/* Jendela Pengaturan Tepi */
(function () {
  "use strict";
  var D = window.TepiSetelan, H = window.TepiDesk;
  var root = document.getElementById("st");
  if (!D || !H || !root || root.firstChild) return;

  var P = {};
  var cache = {};
  var cur = "", before = "", uid = 0;
  var HELP = 5;
  var noGlyph = H.noGlyph();

  function L(p) { return p ? (H.lang() === "en" && p[1] ? p[1] : p[0]) : ""; }
  function R(s) { return H.lang() === "en" && D.rs[s] ? D.rs[s] : s; }
  var T = {
    hint: ["Cari pengaturan", "Search settings"], res: ['Hasil untuk "{0}"', 'Results for "{0}"'], none: ["Tidak ada yang cocok", "No matches"],
    of: ["{0} dari {1}", "{0} of {1}"], skip: ["Lewati", "Skip"], back: ["Kembali", "Back"], next: ["Lanjut", "Next"], done: ["Selesai", "Done"],
    hide: ["Sembunyikan", "Hide"], off: ["Mati", "Off"], no: ["tidak", "off"], mid: ["tengah", "center"], left: ["kiri", "left"], right: ["kanan", "right"],
    press: ["Tekan kombinasi", "Press the keys"], empty: ["Kosong", "None"], app: ["Jalan di aplikasi Tepi", "Runs in the Tepi app"],
    cats: ["Kategori", "Categories"], back2: ["Semua pengaturan", "All settings"], ask: ["Mau dukung pembuat Tepi?", "Want to support the creator of Tepi?"], askd: ["Tepi gratis. Dukungan lewat QRIS.", "Tepi is free. Support goes through QRIS."],
    later: ["Nanti saja", "Not now"], sure: ["Mau", "Sure"]
  };
  function tr(k) { return L(T[k]); }
  function f(s) { var a = arguments; return s.replace(/\{(\d)\}/g, function (m, i) { return a[+i + 1]; }); }
  function esc(s) { return String(s).replace(/[&<>"]/g, function (c) { return { "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;" }[c]; }); }
  function el(tag, cls, htm) { var e = document.createElement(tag); if (cls) e.className = cls; if (htm !== undefined) e.innerHTML = htm; return e; }
  function gl(g) {
    if (!g) return "";
    if (g === "m") return '<svg class="gl-m" viewBox="0 0 16 16" aria-hidden="true"><rect x="4.2" y="4" width="2.6" height="8" rx="1.3"/><rect x="9.2" y="4" width="2.6" height="8" rx="1.3"/></svg>';
    return noGlyph ? "" : '<i class="gl" aria-hidden="true">&#x' + g + ";</i>";
  }

  // State: defaults, this desktop, live values
  function eachRow(fn) {
    Object.keys(D.pages).forEach(function (id) { D.pages[id].gr.forEach(function (g) { g.r.forEach(function (r) { fn(r, id); }); }); });
  }
  eachRow(function (r) { if (r.k && P[r.k] === undefined) P[r.k] = r.v === undefined ? (r.y === "sw" ? false : r.y === "hk" ? "" : r.o ? r.o[0][0] : "") : r.v; });
  Object.keys(D.site).forEach(function (k) { P[k] = D.site[k]; });
  function val(k) { if (!H.live(k)) return P[k]; var v = H.get(k); return v === undefined ? P[k] : v; }
  function put(k, v) { P[k] = v; if (H.live(k)) H.set(k, v); refresh(); }
  function ev(c) {
    if (c === undefined || c === true) return true;
    if (c === false) return false;
    switch (c[0]) {
      case "on": return !!val(c[1]);
      case "off": return !val(c[1]);
      case "eq": return c.slice(2).indexOf(val(c[1])) >= 0;
      case "ne": return val(c[1]) !== c[2];
      case "and": return c.slice(1).every(ev);
      case "or": return c.slice(1).some(ev);
    }
    return true;
  }
  function optL(r, v) { var o = (r.o || []).filter(function (x) { return x[0] === v; })[0]; return o ? L(o) : String(v); }
  function sliderTxt(r, v) {
    if (r.vf === "position") return v === 0 ? tr("mid") : (v < 0 ? tr("left") : tr("right")) + " " + Math.abs(v) + "%";
    if (r.vf === "dockbar.mag" && v <= 100) return tr("off");
    if (r.vf === "pray.before" && v === 0) return tr("no");
    var u = r.u ? L(r.u) : "";
    return v + (u && /^[a-z]/i.test(u) && !/^(px|ms)$/.test(u) ? " " : "") + u;
  }

  // Shell
  var side = el("nav", "st-side");
  side.setAttribute("aria-label", tr("cats"));
  var find = el("label", "st-find", gl("E721") + '<input type="search" autocomplete="off" spellcheck="false">');
  var q = find.querySelector("input");
  var list = el("div", "st-list");
  var pill = el("i", "st-pill");
  list.appendChild(pill);
  side.appendChild(find);
  side.appendChild(list);
  var main = el("div", "st-main");
  main.tabIndex = -1;
  var phoneBack = el("button", "st-pback");
  phoneBack.type = "button";
  root.appendChild(side);
  root.appendChild(phoneBack);
  root.appendChild(main);
  var sideBtns = [];
  function sideFill() {
    $all(list, ".st-sb,.st-gh").forEach(function (n) { n.remove(); });
    sideBtns = [];
    D.cats.forEach(function (c, i) {
      if (i === HELP) {
        list.appendChild(el("p", "st-gh", esc(L(c.t))));
        c.p.forEach(function (id) { sideBtns.push(sideBtn(id, D.pages[id].g, L(D.pages[id].t))); });
      } else sideBtns.push(sideBtn(c.p.length > 1 ? "cat:" + i : c.p[0], c.g, L(c.t)));
    });
    q.placeholder = tr("hint");
    q.setAttribute("aria-label", tr("hint"));
    phoneBack.innerHTML = gl("E72B") + "<span>" + esc(tr("back2")) + "</span>";
    markSide();
  }
  function sideBtn(to, g, label) {
    var b = el("button", "st-sb", gl(g) + "<span>" + esc(label) + "</span>");
    b.type = "button";
    b.dataset.to = to;
    b.addEventListener("click", function () { q.value = ""; go(to); if (H.phone()) main.focus(); });
    list.appendChild(b);
    return b;
  }
  function $all(r, s) { return Array.prototype.slice.call(r.querySelectorAll(s)); }
  function sideId(to) {
    if (!to || to === "find") return null;
    if (/^cat:/.test(to)) return to;
    var p = D.pages[to];
    if (p.up) p = D.pages[p.up];
    if (p.c === HELP) return to === undefined ? null : (D.pages[to].up || to);
    return D.cats[p.c].p.length > 1 ? "cat:" + p.c : D.cats[p.c].p[0];
  }
  function markSide() {
    var id = sideId(cur);
    var hit = null;
    sideBtns.forEach(function (b) { var on = b.dataset.to === id; if (on) { b.setAttribute("aria-current", "page"); hit = b; } else b.removeAttribute("aria-current"); });
    pill.style.opacity = hit ? "1" : "0";
    // Side rows never move: read once
    if (hit) { if (!hit._top) hit._top = hit.offsetTop; pill.style.transform = "translateY(" + hit._top + "px)"; }
  }

  // Runtime values for {n}, as the app's Lang.F
  var SPOTIFY_REDIRECT = "http://127.0.0.1:43897/callback";
  function optOf(k, v) { var o = null; eachRow(function (x) { if (x.k === k && x.o) x.o.forEach(function (y) { if (y[0] === v) o = y; }); }); return o ? L(o) : v; }
  function lumOf(hex) {
    var n = parseInt(String(hex || "#000").slice(1), 16);
    return [n >> 16, (n >> 8) & 255, n & 255].map(function (c) { c /= 255; return c <= 0.03928 ? c / 12.92 : Math.pow((c + 0.055) / 1.055, 2.4); })
      .reduce(function (a, c, i) { return a + c * [0.2126, 0.7152, 0.0722][i]; }, 0);
  }
  function hm() {
    var d = new Date(), h = d.getHours(), m = ("0" + d.getMinutes()).slice(-2);
    return /^14/.test(H.get("clock.24") || "14") ? ("0" + h).slice(-2) + "." + m : (h % 12 || 12) + "." + m + (h < 12 ? " am" : " pm");
  }
  function args(s) {
    switch (s) {
      case "Offline, model {0}": return [String(optOf("dictate.model", val("dictate.model"))).split(" · ")[0]];
      case "{0}, key tersimpan": case "Ditulis {0}, layanan teks di halaman AI": return [optOf("ai.text", val("ai.text"))];
      case "{0} · diatur di halaman AI": return [val("ai.stt") === "Offline" ? "Offline" : optOf("ai.stt", val("ai.stt"))];
      case "Key {0}": case "Buat key {0}": return ["Groq"];
      case "2. Buat key {0}": case "3. Key {0} sudah tersimpan": return ["OpenAI"];
      case "Buka Terminal, jalankan {0}. Sekitar 2 GB.": return ["ollama pull llama3.2"];
      case "Skrip relay dan perintah ssh -R ke port {0}": return [val("agent.port") || 47821];
      case "Tahan {0}, bicara, lepas. Teks ditempel di aplikasi yang sedang aktif.": return [optOf("dictate.key", val("dictate.key") || "Ctrl kanan")];
      case "{0} istilah, {1} pengganti, {2} snippet": return [0, 0, 0];
      case "Ringkasan Tepi {0}": return ["2.6.5"];
      case "Tab Detail membagi dengan {0} prosesor logis": return [navigator.hardwareConcurrency || 8];
      case "Diperiksa {0}": return [hm()];
      case "Tempel {0}, centang Web API, lalu Save": return [SPOTIFY_REDIRECT];
      case "Alamat {0}": return ["192.168.1.8:49217"];
    }
    return null;
  }
  function fill(p) {
    if (!p) return "";
    if (p[0] === "Kontras dengan latar {0}:1") {
      var a = lumOf(val("look.text")), b = lumOf(val("look.bg")), c = (Math.max(a, b) + 0.05) / (Math.min(a, b) + 0.05);
      var v = c.toFixed(1).replace(".", H.lang() === "en" ? "." : ",");
      return f(L(c >= 4.5 ? p : ["Kontras {0}:1, teks sulit dibaca", "Contrast {0}:1, text is hard to read"]), v);
    }
    var x = args(p[0]);
    return x ? f.apply(null, [L(p)].concat(x)) : L(p);
  }
  function filled(p) { return !!p && /\{\d\}/.test(p[0]); }

  // Rows
  function rowEl(r) {
    var id = "st" + (++uid);
    var tall = r.y === "pl";
    var row = el(r.y === "nv" ? "button" : "div", "st-row" + (r.d ? " det" : "") + (tall ? " tall" : "") + (r.y === "nv" ? " nav" : "") + (r.ro ? " ro" : ""));
    if (r.y === "nv") row.type = "button";
    var icon = gl(r.g);
    var title = fill(r.t), ttl = r.sx ? esc(title.slice(0, title.length - r.sx.length)) + "<small>" + esc(r.sx) + "</small>" : esc(title);
    var h = (r.ro ? '<span class="st-grip" aria-hidden="true"></span>' : "") + (icon ? '<span class="st-ic">' + icon + "</span>" : "") +
      '<span class="st-tx"><span class="st-t" id="' + id + '">' + ttl + "</span>" + (r.d ? '<span class="st-d" id="' + id + 'd">' + esc(fill(r.d)) + "</span>" : "") + "</span>";
    row.innerHTML = h;
    if (!icon) row.classList.add("noic");
    row._r = r;
    var ctl = control(r, id, row);
    if (ctl) { var box = el("span", "st-ctl"); box.appendChild(ctl); row.appendChild(box); }
    if (r.y === "nv") { row.insertAdjacentHTML("beforeend", '<span class="st-chev">' + (gl("E76C") || "›") + "</span>"); row.addEventListener("click", function () { go(r.to); }); }
    return row;
  }
  function control(r, id, row) {
    var v = r.k ? val(r.k) : undefined, b;
    switch (r.y) {
      case "sw":
        b = el("button", "st-sw");
        b.type = "button";
        b.setAttribute("role", "switch");
        b.setAttribute("aria-labelledby", id);
        if (r.d) b.setAttribute("aria-describedby", id + "d");
        b.addEventListener("click", function () { put(r.k || id, !(r.k ? val(r.k) : P[id])); });
        if (!r.k) P[id] = false;
        b._k = r.k || id;
        return b;
      case "sg":
        b = el("span", "st-seg");
        b.setAttribute("role", "radiogroup");
        b.setAttribute("aria-labelledby", id);
        b.style.setProperty("--n", r.o.length);
        b.appendChild(el("i", "st-seg-pill"));
        r.o.forEach(function (o, i) {
          var x = el("button", "", esc(L(o)));
          x.type = "button";
          x.setAttribute("role", "radio");
          x.dataset.v = o[0];
          x.addEventListener("click", function () { put(r.k, o[0]); });
          b.appendChild(x);
        });
        b.addEventListener("keydown", function (e) {
          var d = { ArrowRight: 1, ArrowDown: 1, ArrowLeft: -1, ArrowUp: -1 }[e.key];
          if (!d) return;
          e.preventDefault();
          var i = r.o.map(function (o) { return o[0]; }).indexOf(val(r.k));
          var n = r.o[(i + d + r.o.length) % r.o.length][0];
          put(r.k, n);
          var t = b.querySelector('[data-v="' + n.replace(/"/g, '\\"') + '"]');
          if (t) t.focus();
        });
        b._k = r.k;
        return b;
      case "sl":
        b = el("button", "st-pop");
        b.type = "button";
        b.setAttribute("aria-haspopup", "menu");
        b.setAttribute("aria-expanded", "false");
        b.addEventListener("click", function () { popup(b, r); });
        b._k = r.k || id;
        if (!r.k) P[id] = r.v || (r.o && r.o[0][0]);
        b._r = r;
        return b;
      case "sd":
        b = el("span", "st-sld");
        b.innerHTML = '<span class="st-sv"></span><input type="range" min="' + r.mi + '" max="' + r.ma + '" step="' + (r.st || 1) + '" aria-labelledby="' + id + '">';
        var inp = b.querySelector("input");
        inp.addEventListener("input", function () { put(r.k, +inp.value); });
        b._k = r.k;
        b._r = r;
        return b;
      case "bt":
        var wrap = el("span", "st-pair");
        [r.b, r.b2].forEach(function (lab, i) {
          if (!lab) return;
          var x = r.url && !i ? el("a", "st-btn" + (r.pr ? " pri" : ""), esc(L(lab))) : el("button", "st-btn" + (r.pr && !i ? " pri" : ""), esc(L(lab)));
          if (r.url && !i) { x.href = r.url; x.target = "_blank"; x.rel = "noopener"; }
          if (r.url && !i && /#kopi$/.test(r.url)) x.addEventListener("click", function (e) { e.preventDefault(); H.coffee(); });
          else { x.type = "button"; x.addEventListener("click", function () { act(r, x, row); }); }
          x.setAttribute("aria-describedby", id);
          if (r.tg) x._tg = r.tg;
          wrap.appendChild(x);
        });
        return wrap.firstChild ? wrap : null;
      case "tx":
      case "ls":
        var pr = el("span", "st-pair");
        var fld = el("input", "st-field" + (r.y === "ls" ? " wide" : ""));
        fld.type = r.sc ? "password" : "text";
        fld.autocomplete = "off";
        fld.spellcheck = false;
        fld.setAttribute("aria-labelledby", id);
        if (r.ph) fld.placeholder = L(r.ph);
        if (r.k) { fld.value = P[r.k] || ""; fld.addEventListener("change", function () { put(r.k, fld.value); }); }
        pr.appendChild(fld);
        if (r.b) {
          var sb = el("button", "st-btn" + (r.pr ? " pri" : ""), esc(L(r.b)));
          sb.type = "button";
          sb.addEventListener("click", function () { if (r.k) put(r.k, fld.value); fld.blur(); });
          pr.appendChild(sb);
        }
        return pr;
      case "co":
        var cw = el("span", "st-pair");
        var sw = el("button", "st-swatch");
        sw.type = "button";
        sw.setAttribute("aria-haspopup", "menu");
        sw.setAttribute("aria-labelledby", id);
        var hex = el("input", "st-field hex");
        hex.setAttribute("aria-labelledby", id);
        hex.maxLength = 7;
        function paint() { var c = P[r.k] || (r.ps && r.ps[0][0]) || "#000000"; sw.style.background = c; hex.value = c.toUpperCase(); }
        hex.addEventListener("change", function () { if (/^#[0-9a-f]{6}$/i.test(hex.value)) put(r.k, hex.value); paint(); });
        sw.addEventListener("click", function () { popup(sw, { k: r.k, o: r.ps.map(function (p) { return [p[0]].concat(p.slice(1)); }), color: 1 }, paint); });
        paint();
        cw.appendChild(sw);
        cw.appendChild(hex);
        return cw;
      case "hk":
        b = el("button", "st-key");
        b.type = "button";
        b.setAttribute("aria-labelledby", id);
        if (r.d) b.setAttribute("aria-describedby", id + "d");
        b.addEventListener("click", function () { grab(b, r); });
        b._k = r.k;
        b._r = r;
        return b;
      case "pl":
        b = el("span", "st-place");
        b.setAttribute("role", "radiogroup");
        b.setAttribute("aria-labelledby", id);
        r.o.forEach(function (o, i) {
          var x = el("button", "st-spot s" + i);
          x.type = "button";
          x.setAttribute("role", "radio");
          x.setAttribute("aria-label", L(o));
          x.dataset.v = o[0];
          x.addEventListener("click", function () { put(r.k, o[0]); });
          b.appendChild(x);
        });
        b._k = r.k;
        return b;
    }
    return null;
  }
  // Sync controls and conditions with state
  function sync(scope) {
    $all(scope, ".st-row").forEach(function (row) {
      var r = row._r;
      row.hidden = !row._find && !ev(r.c);
      var off = !ev(r.e);
      row.classList.toggle("dis", off);
      $all(row, "button,input,a").forEach(function (x) { if (x.tagName === "A") x.setAttribute("aria-disabled", off ? "true" : "false"); else x.disabled = off && !row.classList.contains("nav"); });
      if (r.y === "pl" && r.k) { var d = row.querySelector(".st-d"); if (d) d.textContent = optL(r, val(r.k)); }
      if (r.dt || r.ad) { var nd = row.querySelector(".st-d"); if (nd) nd.textContent = navDesc(r); }
      // Filled text follows its source values
      else if (filled(r.d)) { var fd = row.querySelector(".st-d"); if (fd) fd.textContent = fill(r.d); }
      if (filled(r.t) && !r.sx) { var ft = row.querySelector(".st-t"); if (ft) ft.textContent = fill(r.t); }
    });
    $all(scope, ".st-sw").forEach(function (b) { b.setAttribute("aria-checked", val(b._k) ? "true" : "false"); });
    $all(scope, ".st-seg,.st-place").forEach(function (g) {
      var v = val(g._k), i = 0, at = 0;
      $all(g, "[role=radio]").forEach(function (x) { var on = x.dataset.v === v; if (on) at = i; i++; x.setAttribute("aria-checked", on ? "true" : "false"); x.tabIndex = on ? 0 : -1; });
      g.style.setProperty("--i", at);
    });
    $all(scope, ".st-pop").forEach(function (b) { b.innerHTML = "<span>" + esc(optL(b._r, val(b._k))) + "</span><i aria-hidden=\"true\"></i>"; });
    $all(scope, ".st-sld").forEach(function (s) {
      var v = val(s._k), inp = s.querySelector("input");
      if (+inp.value !== v) inp.value = v;
      s.querySelector(".st-sv").textContent = sliderTxt(s._r, v);
      inp.setAttribute("aria-valuetext", sliderTxt(s._r, v));
      inp.style.setProperty("--p", ((v - s._r.mi) / (s._r.ma - s._r.mi) * 100).toFixed(1) + "%");
    });
    $all(scope, ".st-key").forEach(function (b) { if (b !== grabbing) b.textContent = val(b._k) || tr("empty"); });
    $all(scope, ".st-btn").forEach(function (b) { if (b._tg) b.textContent = P[b._tg] ? tr("hide") : L(b.parentNode.parentNode.parentNode._r.b); });
    $all(scope, ".st-grp").forEach(function (g) {
      var any = $all(g, ".st-row").some(function (r) { return !r.hidden; });
      g.parentNode.hidden = !any;
    });
  }
  function refresh() { if (main.firstChild) sync(main.firstChild); }
  function rowsOf(id) { var o = []; D.pages[id].gr.forEach(function (g) { o = o.concat(g.r); }); return o; }
  function navDesc(r) {
    if (!D.pages[r.to]) return L(r.d);
    var rows = rowsOf(r.to);
    if (r.ad) {
      var lead = rows.filter(function (x) { return x.y === "sw" && r.ad[0].indexOf(x.t[0]) === 0; })[0];
      return lead && val(lead.k) ? L(r.ad) : L(r.d);
    }
    var keys = rows.filter(function (x) { return x.y === "hk"; });
    if (keys.length) return f(L(r.dt), keys.filter(function (x) { return !!val(x.k); }).length, keys.length);
    var sw = rows.filter(function (x) { return x.y === "sw" && x.k; })[0];
    return f(L(r.dt), R(sw && val(sw.k) ? "Nyala" : "Mati"));
  }

  // Buttons
  function act(r, b, row) {
    var lab = r.t[0];
    if (r.tg) { P[r.tg] = !P[r.tg]; refresh(); return; }
    if (lab === "Pintasan bawaan") { eachRow(function (x) { if (x.y === "hk") put(x.k, x.v || ""); }); return; }
    if (lab === "Setel ulang pengaturan") { H.reset(); location.reload(); return; }
    if (lab === "Ekspor pengaturan") { exportPrefs(); return; }
    if (lab === "Impor pengaturan") { importPrefs(); return; }
    if (lab === "Apa yang baru") { H.open("baru"); return; }
    if (lab === "Tur Pengaturan") { tour(0); return; }
    if (lab === "2. Isi Redirect URIs") { H.copy(SPOTIFY_REDIRECT); return; }
    if (lab === "2. Unduh satu model") { H.copy("ollama pull llama3.2"); return; }
    H.note(tr("app"));
  }
  function exportPrefs() {
    var out = {};
    Object.keys(P).forEach(function (k) { if (!/^steps\./.test(k)) out[k] = val(k); });
    var a = el("a");
    a.href = URL.createObjectURL(new Blob([JSON.stringify(out, null, 1)], { type: "application/json" }));
    a.download = "tepi-pengaturan.json";
    document.body.appendChild(a);
    a.click();
    setTimeout(function () { URL.revokeObjectURL(a.href); a.remove(); }, 500);
  }
  function importPrefs() {
    var inp = el("input");
    inp.type = "file";
    inp.accept = ".json,application/json";
    inp.addEventListener("change", function () {
      var fl = inp.files && inp.files[0];
      if (!fl) return;
      fl.text().then(function (s) {
        var o = JSON.parse(s), n = 0;
        Object.keys(o).forEach(function (k) { if (k in P) { put(k, o[k]); n++; } });
        if (!n) H.note(R("Tidak ada pengaturan Tepi di berkas itu"));
      }).catch(function () { H.note(R("Tidak ada pengaturan Tepi di berkas itu")); });
    });
    inp.click();
  }

  // Popup list for selects and swatches
  var pop = null;
  function popClose(focus) {
    if (!pop) return;
    pop.btn.setAttribute("aria-expanded", "false");
    pop.el.remove();
    document.removeEventListener("pointerdown", popOut, true);
    if (focus) pop.btn.focus();
    pop = null;
  }
  function popOut(e) { if (pop && !pop.el.contains(e.target) && e.target !== pop.btn) popClose(); }
  function popup(btn, r, after) {
    if (pop) { var same = pop.btn === btn; popClose(); if (same) return; }
    var m = el("div", "st-menu");
    m.setAttribute("role", "menu");
    var k = btn._k || r.k, v = val(k);
    r.o.forEach(function (o) {
      var it = el("button", "", (r.color ? '<i class="st-dot" style="background:' + o[0] + '"></i>' : "") + "<span>" + esc(r.color ? L(o.slice(1)) : L(o)) + "</span>");
      it.type = "button";
      it.setAttribute("role", "menuitemradio");
      it.setAttribute("aria-checked", o[0] === v ? "true" : "false");
      it.addEventListener("click", function () { put(k, o[0]); popClose(true); if (after) after(); });
      m.appendChild(it);
    });
    m.addEventListener("keydown", function (e) {
      var items = $all(m, "button"), i = items.indexOf(document.activeElement);
      var d = { ArrowDown: 1, ArrowUp: -1 }[e.key];
      if (d) { e.preventDefault(); items[(i + d + items.length) % items.length].focus(); }
      else if (e.key === "Escape" || e.key === "Tab") { e.preventDefault(); e.stopPropagation(); popClose(true); }
      else if (e.key === "Home" || e.key === "End") { e.preventDefault(); items[e.key === "Home" ? 0 : items.length - 1].focus(); }
    });
    root.appendChild(m);
    var rr = root.getBoundingClientRect(), br = btn.getBoundingClientRect();
    var top = br.bottom - rr.top + 4, h = m.offsetHeight;
    if (top + h > rr.height - 8) top = Math.max(8, br.top - rr.top - h - 4);
    m.style.top = top + "px";
    m.style.left = Math.max(8, Math.min(rr.width - m.offsetWidth - 8, br.right - rr.left - m.offsetWidth)) + "px";
    btn.setAttribute("aria-expanded", "true");
    pop = { el: m, btn: btn };
    document.addEventListener("pointerdown", popOut, true);
    var sel = m.querySelector('[aria-checked="true"]') || m.firstChild;
    sel.focus();
    if (sel.scrollIntoView) sel.scrollIntoView({ block: "nearest" });
  }

  // Hotkey capture
  var grabbing = null;
  function grab(b, r) {
    if (grabbing && grabbing !== b) grabEnd(grabbing);
    grabbing = b;
    b.classList.add("grab");
    b.textContent = tr("press") + "…";
    b.addEventListener("keydown", onGrab);
    b.addEventListener("blur", onBlur);
  }
  function onBlur() { if (grabbing) grabEnd(grabbing); }
  function grabEnd(b) { b.classList.remove("grab"); b.removeEventListener("keydown", onGrab); b.removeEventListener("blur", onBlur); grabbing = null; b.textContent = val(b._k) || tr("empty"); }
  function onGrab(e) {
    var b = e.currentTarget;
    e.preventDefault();
    e.stopPropagation();
    if (e.key === "Escape") { grabEnd(b); return; }
    if (e.key === "Backspace") { put(b._k, ""); grabEnd(b); return; }
    if (/^(Control|Alt|Shift|Meta|AltGraph)$/.test(e.key)) return;
    var mods = (e.ctrlKey ? "Ctrl+" : "") + (e.altKey ? "Alt+" : "") + (e.shiftKey ? "Shift+" : "") + (e.metaKey ? "Win+" : "");
    if (!mods) return;
    var key = e.code === "Space" ? "Space" : /^Arrow/.test(e.key) ? e.key.slice(5) : /^Key[A-Z]$/.test(e.code) ? e.code.slice(3) : /^Digit\d$/.test(e.code) ? e.code.slice(5) : e.key.length === 1 ? e.key.toUpperCase() : e.key;
    put(b._k, mods + key);
    grabEnd(b);
  }

  // Pages
  function header(g, crumbTo, crumb, title, note) {
    var h = el("header", "st-hd");
    var icon = gl(g);
    h.innerHTML = (icon ? '<span class="st-hd-ic">' + icon + "</span>" : "") + '<div class="st-hd-tx"><h3 class="st-h"></h3>' + (note ? '<p class="st-note">' + esc(note) + "</p>" : "") + "</div>";
    var h3 = h.querySelector("h3");
    if (crumb) {
      var c = el("button", "st-crumb", esc(crumb));
      c.type = "button";
      c.addEventListener("click", function () { go(crumbTo); });
      h3.appendChild(c);
      h3.insertAdjacentHTML("beforeend", '<span class="st-sep" aria-hidden="true">' + (gl("E76C") || "›") + "</span>");
    }
    h3.appendChild(document.createTextNode(title));
    return h;
  }
  function group(title, rows, gi) {
    var w = el("section", "st-gw");
    if (gi !== undefined) w.dataset.gi = gi;
    if (title) w.appendChild(el("h4", "st-cap", esc(title)));
    var g = el("div", "st-grp");
    rows.forEach(function (r) { g.appendChild(rowEl(r)); });
    w.appendChild(g);
    return w;
  }
  function build(to) {
    var pg = el("div", "st-pg");
    if (/^cat:/.test(to)) {
      var c = D.cats[+to.slice(4)];
      pg.appendChild(header(c.g, null, "", L(c.t), L(c.n)));
      pg.appendChild(group("", c.p.map(function (id) { var p = D.pages[id]; return { y: "nv", t: p.t, d: p.n, g: p.g, to: id }; })));
    } else {
      var p = D.pages[to], cat = D.cats[p.c];
      var crumbTo = p.up || (cat.p.length > 1 && p.c !== HELP ? "cat:" + p.c : "");
      var crumb = p.up ? L(D.pages[p.up].t) : crumbTo ? L(cat.t) : "";
      pg.appendChild(header(p.g, crumbTo, crumb, L(p.t), L(p.n)));
      p.gr.forEach(function (g, gi) { pg.appendChild(group(L(g.t), g.r, gi)); });
    }
    return pg;
  }
  function results(text) {
    var pg = el("div", "st-pg"), found = 0, ql = text.toLowerCase();
    pg.appendChild(el("h3", "st-h st-rh", esc(f(tr("res"), text))));
    // Each hit says where it lives, such as "Dock dan taskbar › Perilaku"
    Object.keys(D.pages).forEach(function (id) {
      var p = D.pages[id];
      if (id === "beban" || id === "sehat") return;
      var hits = [];
      p.gr.forEach(function (g) { g.r.forEach(function (r) { if (r.c === false) return; if ((L(r.t) + " " + L(r.d)).toLowerCase().indexOf(ql) >= 0) hits.push(r); }); });
      if (!hits.length) return;
      found += hits.length;
      var gw = group(p.up ? L(D.pages[p.up].t) + " › " + L(p.t) : L(p.t), hits);
      $all(gw, ".st-row").forEach(function (n) { n._find = true; });
      pg.appendChild(gw);
    });
    if (!found) pg.appendChild(el("h4", "st-cap", esc(tr("none"))));
    return pg;
  }
  // Support offer, once until answered
  var ask = null;
  function askDone() { try { return !!sessionStorage.getItem("tepi.support.asked"); } catch (e) { return !!ask && ask._done; } }
  function askEl() {
    if (ask) return ask;
    ask = el("section", "st-gw st-ask");
    ask.innerHTML = '<div class="st-grp"><div class="st-row det"><span class="st-ic"><svg class="ic" aria-hidden="true"><use href="#i-cup"/></svg></span>' +
      '<span class="st-tx"><span class="st-t" id="st-ask-t"></span><span class="st-d" id="st-ask-d"></span></span>' +
      '<span class="st-ctl"><span class="st-pair"><button type="button" class="st-btn" data-a="0"></button><button type="button" class="st-btn pri" data-a="1" aria-haspopup="dialog"></button></span></span></div></div>';
    ask.setAttribute("aria-labelledby", "st-ask-t");
    ask.querySelector(".st-row")._r = {};
    ask.addEventListener("click", function (e) {
      var b = e.target.closest("[data-a]");
      if (!b) return;
      ask._done = true;
      try { sessionStorage.setItem("tepi.support.asked", "1"); } catch (x) { }
      ask.remove();
      if (b.dataset.a === "1") H.coffee();
      else main.focus();
    });
    return ask;
  }
  // Support window: once a session, after the tour
  var dk = document.getElementById("dukung"), askT = 0;
  function askWinLater() {
    clearTimeout(askT);
    askT = setTimeout(function () {
      var w = root.closest(".win");
      if (!dk || (w && !w.classList.contains("on")) || root.classList.contains("touring")) return;
      if (pop) { askWinLater(); return; }
      try { if (sessionStorage.getItem("tepi.support.win")) return; } catch (e) { }
      if (H.supportWin && H.supportWin()) try { sessionStorage.setItem("tepi.support.win", "1"); } catch (e) { }
    }, H.still() ? 0 : 450);
  }
  if (dk) dk.addEventListener("click", function (e) {
    var b = e.target.closest("[data-dk]");
    if (!b) return;
    H.close("dukung");
    if (b.dataset.dk !== "1") return;
    // Mau here also ends the row
    try { sessionStorage.setItem("tepi.support.asked", "1"); } catch (x) { }
    if (ask) { ask._done = true; ask.remove(); }
    H.coffee();
  });
  function askPlace(pg) {
    if (askDone() || cur === "find" || root.classList.contains("touring")) { if (ask) ask.remove(); return; }
    var a = askEl(), hd = pg && pg.querySelector(".st-hd");
    if (!hd) return;
    a.querySelector("#st-ask-t").textContent = tr("ask");
    a.querySelector("#st-ask-d").textContent = tr("askd");
    a.querySelector('[data-a="0"]').textContent = tr("later");
    a.querySelector('[data-a="1"]').textContent = tr("sure");
    if (hd.nextSibling !== a) hd.parentNode.insertBefore(a, hd.nextSibling);
  }
  function swap(pg, soft) {
    var old = main.firstChild;
    var k = H.still() ? 0 : H.k();
    if (old && old !== pg) {
      if (k) {
        old.classList.add("st-out");
        old._out = old.animate([{ opacity: 1 }, { opacity: 0 }], { duration: (soft ? 180 : 90) * k });
        old._out.onfinish = function () { if (old.classList.contains("st-out")) old.remove(); };
      } else old.remove();
    }
    // A cached page may still carry its fade-out
    pg.classList.remove("st-out");
    if (pg._out) { pg._out.onfinish = null; pg._out.cancel(); pg._out = null; }
    askPlace(pg);
    main.insertBefore(pg, main.firstChild);
    sync(pg);
    requestAnimationFrame(function () { fitTitle(pg); });
    main.scrollTop = 0;
    if (k) pg.animate(soft ? [{ opacity: 0 }, { opacity: 1 }] : [{ opacity: 0, transform: "translateY(12px)" }, { opacity: 1, transform: "none" }],
      { duration: (soft ? 180 : 300) * k, easing: "cubic-bezier(0.33, 1, 0.68, 1)" });
  }
  // Long sub page titles shrink until they fit
  function fitTitle(pg) {
    var h = pg.querySelector(".st-h");
    if (!h || !h.clientWidth) return;
    h.style.fontSize = "";
    for (var px = 24; px > 15 && h.scrollWidth > h.clientWidth; px -= 1) h.style.fontSize = px - 1 + "px";
  }
  function go(to, soft) {
    if (pop) popClose();
    if (to !== "find") before = to;
    cur = to;
    var pg;
    if (to === "find") pg = results(q.value.trim());
    else pg = cache[to] || (cache[to] = build(to));
    swap(pg, soft || to === "find");
    markSide();
    root.classList.toggle("in", true);
    H.title(to === "find" ? "" : /^cat:/.test(to) ? L(D.cats[+to.slice(4)].t) : L(D.pages[to].t));
  }
  var findT = 0;
  q.addEventListener("input", function () {
    clearTimeout(findT);
    findT = setTimeout(function () { if (q.value.trim()) go("find"); else go(before || "general", true); }, 120);
  });
  q.addEventListener("keydown", function (e) { if (e.key === "Escape" && q.value) { e.stopPropagation(); q.value = ""; go(before || "general", true); } });
  phoneBack.addEventListener("click", function () { root.classList.remove("in"); var b = list.querySelector("[aria-current]") || list.querySelector(".st-sb"); b.focus(); });

  // Tour
  var tc = null, tAt = 0;
  function tour(i) {
    if (!tc) {
      tc = el("div", "st-tour");
      tc.setAttribute("role", "dialog");
      tc.innerHTML = '<p class="st-tn"></p><h4 class="st-tt" id="st-tt"></h4><p class="st-tb"></p><div class="st-tbtn"><button type="button" class="st-btn" data-t="skip"></button><span></span><button type="button" class="st-btn" data-t="back"></button><button type="button" class="st-btn pri" data-t="next"></button></div>';
      tc.setAttribute("aria-labelledby", "st-tt");
      tc.addEventListener("click", function (e) {
        var b = e.target.closest("[data-t]");
        if (!b) return;
        if (b.dataset.t === "skip") tourEnd();
        else if (b.dataset.t === "back") tour(tAt - 1);
        else if (tAt + 1 >= D.tour.length) tourEnd();
        else tour(tAt + 1);
      });
      tc.addEventListener("keydown", function (e) { if (e.key === "Escape") { e.stopPropagation(); tourEnd(); } });
      root.appendChild(tc);
    }
    tAt = Math.max(0, i);
    var s = D.tour[tAt];
    find.classList.toggle("lit", s.to === "search");
    if (s.to !== "search") { q.value = ""; go(s.to); }
    litGroup(s);
    tc.querySelector(".st-tn").textContent = f(tr("of"), tAt + 1, D.tour.length);
    tc.querySelector(".st-tt").textContent = L(s.t);
    tc.querySelector(".st-tb").textContent = tourText(s);
    tc.querySelector('[data-t="skip"]').textContent = tr("skip");
    var bk = tc.querySelector('[data-t="back"]');
    bk.textContent = tr("back");
    bk.disabled = tAt === 0;
    var nx = tc.querySelector('[data-t="next"]');
    nx.textContent = tAt + 1 >= D.tour.length ? tr("done") : tr("next");
    tc.hidden = false;
    nx.focus();
    H.saw();
  }
  function keyRow(k) { var o = null; eachRow(function (r) { if (r.k === k && !o) o = r; }); return o; }
  function tourText(s) {
    if (!s.xt) return L(s.x);
    var unset = R("belum terpasang");
    if (s.n === 7) return f(L(s.xt), val("key.nav") || unset, val("key.search") || unset);
    if (s.n === 9) { var dk = keyRow("dictate.key"); return f(L(s.xt), dk ? optL(dk, val("dictate.key")) : ""); }
    if (s.n === 8) {
      var all = [], open = [];
      eachRow(function (r) { if (r.y === "hk" && all.indexOf(r.k) < 0) { all.push(r.k); if (!val(r.k)) open.push(r); } });
      if (!open.length) return L(s.fb);
      var text = D.pages.keys.gr[1].r.filter(function (r) { return r.y === "hk" && !val(r.k); })[0] || open[0];
      return f(L(s.xt), open.length, all.length, L(text.t));
    }
    return L(s.x);
  }
  // Open the page holding row k, row lit
  function spot(k) {
    var at = null;
    eachRow(function (r, id) { if (!at && r.k === k) at = id; });
    if (!at) return;
    go(at);
    var row = $all(main.firstChild, ".st-row").filter(function (n) { return n._r && n._r.k === k; })[0];
    if (!row) return;
    $all(root, ".st-spot-on").forEach(function (n) { n.classList.remove("st-spot-on"); });
    row.classList.add("st-spot-on");
    main.scrollTop = Math.max(0, row.offsetTop - main.clientHeight / 3);
    setTimeout(function () { row.classList.remove("st-spot-on"); }, 2400);
  }
  // The step's group gets an accent ring and scrolls above the card
  function litGroup(s) {
    $all(root, ".st-lit").forEach(function (n) { n.classList.remove("st-lit"); });
    root.classList.add("touring");
    if (ask) ask.remove();
    if (s.lt === undefined || s.lt === null || s.to === "search") return;
    var gi = s.lo && val(s.lo[0]) ? s.lo[1] : s.lt;
    var g = main.firstChild && main.firstChild.querySelector('.st-gw[data-gi="' + gi + '"]');
    if (!g) return;
    g.classList.add("st-lit");
    main.scrollTop = Math.max(0, g.offsetTop - 16);
  }
  function tourEnd() {
    if (!tc) return;
    tc.hidden = true;
    find.classList.remove("lit");
    root.classList.remove("touring");
    $all(root, ".st-lit").forEach(function (n) { n.classList.remove("st-lit"); });
    askPlace(main.firstChild);
    main.focus();
    askWinLater();
  }
  // Escape during the tour ends only the tour
  root.addEventListener("keydown", function (e) { if (e.key === "Escape" && tc && !tc.hidden && !pop) { e.stopPropagation(); tourEnd(); } }, true);

  // Language and outside changes
  H.onLang(function () {
    cache = {};
    prebuild();
    if (pop) popClose();
    sideFill();
    if (cur) go(cur, true);
    if (tc && !tc.hidden) tour(tAt);
  });
  H.onChange(refresh);
  window.addEventListener("resize", function () { markSide(); if (main.firstChild) fitTitle(main.firstChild); });

  // Build the other pages in idle time
  var idleQ = [];
  function prebuild() {
    if (H.warm) { var g = []; JSON.stringify(D).replace(/"g":"([0-9A-F]{4})"/g, function (m, c) { g.push(c); }); H.warm(g); }
    idleQ = D.cats.map(function (c, i) { return "cat:" + i; }).concat(Object.keys(D.pages));
    idleStep();
  }
  function idleStep() {
    var later = window.requestIdleCallback || function (fn) { return setTimeout(function () { fn({ timeRemaining: function () { return 8; } }); }, 60); };
    later(function (d) {
      while (idleQ.length && d.timeRemaining() > 4) { var id = idleQ.shift(); if (!cache[id]) cache[id] = build(id); }
      if (idleQ.length) idleStep();
    });
  }
  // Build once; tour needs open window
  var booted = false;
  var toured = false;
  function boot(first) {
    if (!booted) {
      booted = true;
      sideFill();
      go(first || "general");
      prebuild();
      root.classList.remove("in");
    }
    // Tour only in a window the user opened
    var w = root.closest(".win");
    if (!toured && H.firstVisit() && (!w || w.classList.contains("on"))) { toured = true; setTimeout(function () { tour(0); }, H.still() ? 0 : 350); }
    else askWinLater();
  }
  H.ready({ go: function (id) { if (booted) go(id); else boot(id); }, tour: function (i) { toured = true; boot(); tour(i); }, val: val, boot: function () { boot(); }, spot: function (k) { boot(); spot(k); } });
  boot();
})();
