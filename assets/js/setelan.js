/* Jendela Pengaturan Tepi */
(function () {
  "use strict";
  var D = window.TepiSetelan, H = window.TepiDesk;
  var root = document.getElementById("st");
  if (!D || !H || !root || root.firstChild) return;

  var P = {};
  var cache = {};
  var cur = "", before = "", uid = 0;
  var noGlyph = H.noGlyph();

  function L(p) { return p ? (H.lang() === "en" && p[1] ? p[1] : p[0]) : ""; }
  var T = {
    hint: ["Cari pengaturan", "Search settings"], res: ['Hasil untuk "{0}"', 'Results for "{0}"'], none: ["Tidak ada yang cocok", "No matches"],
    of: ["{0} dari {1}", "{0} of {1}"], skip: ["Tutup", "Close"], back: ["Kembali", "Back"], next: ["Lanjut", "Next"], done: ["Selesai", "Done"],
    hide: ["Sembunyikan", "Hide"], off: ["Mati", "Off"], no: ["tidak", "off"], mid: ["tengah", "center"], left: ["kiri", "left"], right: ["kanan", "right"],
    press: ["Tekan kombinasi", "Press the keys"],
    noset: ["Tidak ada pengaturan Tepi di berkas itu", "No Tepi settings in that file"],
    jelas: ["Jelaskan halaman ini", "Explain this page"], adv: ["Lanjutan", "Advanced"], restore: ["Kembalikan halaman ini", "Restore this page"],
    restored: ["Dikembalikan ke bawaan", "Back to defaults"], same: ["Sudah sesuai bawaan", "Already at default"], reset: ["Kembalikan", "Restore"], undo: ["Urungkan", "Undo"],
    idle: ["Kalau dibiarkan", "If you leave it"], held: ["Penjelasan halaman {0} dijeda.", "The explanation of {0} is paused."], resume: ["Lanjutkan", "Resume"], how: ["Cara memakai", "How to use"], count: ["{0} fitur", "{0} features"], wait: ["Memuat…", "Loading…"], empty: ["Kosong", "None"], app: ["Jalan di aplikasi Tepi", "Runs in the Tepi app"],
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
      case "not": return !ev(c[1]);
      case "eq": return c.slice(2).indexOf(val(c[1])) >= 0;
      case "ne": return val(c[1]) !== c[2];
      case "and": return c.slice(1).every(ev);
      case "or": return c.slice(1).some(ev);
    }
    return true;
  }
  function OL(o) { return L(o.length > 2 ? o.slice(1) : o); }
  function optL(r, v) { var o = (r.o || []).filter(function (x) { return x[0] === v; })[0]; return o ? OL(o) : String(v); }
  function sliderTxt(r, v) {
    if (r.ex && r.ex[v]) return L(r.ex[v]);
    var u = r.u ? r.u[H.lang() === "en" ? 1 : 0] : ["", ""];
    return u[0] + v + u[1];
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
    D.side.forEach(function (x) {
      if (x.h) list.appendChild(el("p", "st-gh", esc(L(x.h))));
      else sideBtns.push(sideBtn(x.p, D.pages[x.p].g, L(D.pages[x.p].t)));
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
    b.addEventListener("click", function () { q.value = ""; go(to); if (H.phone()) main.focus(); askWinLater(); });
    list.appendChild(b);
    return b;
  }
  function $all(r, s) { return Array.prototype.slice.call(r.querySelectorAll(s)); }
  function sideId(to) {
    if (!to || to === "find") return null;
    var id = to.indexOf("panduan-") === 0 ? "panduan" : to;
    while (D.pages[id] && D.pages[id].up) id = D.pages[id].up;
    return id;
  }
  function markSide() {
    var id = sideId(cur);
    var hit = null;
    sideBtns.forEach(function (b) { var on = b.dataset.to === id; if (on) { b.setAttribute("aria-current", "page"); hit = b; } else b.removeAttribute("aria-current"); });
    pill.style.opacity = hit ? "1" : "0";
    // Side rows never move: read once
    if (hit) { if (!hit._top) hit._top = hit.offsetTop; pill.style.transform = "translateY(" + hit._top + "px)"; }
  }

  // Runtime values the app fills in
  function hm() {
    var d = new Date(), h = d.getHours(), m = ("0" + d.getMinutes()).slice(-2);
    return /^14/.test(H.get("clock.24") || "14") ? ("0" + h).slice(-2) + "." + m : (h % 12 || 12) + "." + m + (h < 12 ? " am" : " pm");
  }
  function fill(p) {
    if (!p) return "";
    if (p[0] === "Diperiksa {0}") return f(L(p), hm());
    if (p[0] === "Port {0}") return f(L(p), val("agent.port") || 47821);
    return L(p);
  }

  // Rows
  function rowEl(r) {
    var id = "st" + (++uid);
    var tall = r.y === "pl";
    if (r.y === "tn") { var line = el("p", "st-row st-tn-row noic", esc(L(r.t))); line._r = r; return line; }
    var row = el(r.y === "nv" ? "button" : "div", "st-row" + (r.d ? " det" : "") + (tall ? " tall" : "") + (r.y === "nv" ? " nav" : "") + (r.ro ? " ro" : ""));
    if (r.y === "nv") row.type = "button";
    if (r.y === "in") row.tabIndex = -1;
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
    var b;
    if (!r.k && /^(sg|sd|pl|co|hk)$/.test(r.y)) { r.k = "ui." + id; P[r.k] = r.v; }
    switch (r.y) {
      case "sw":
        b = el("button", "st-sw");
        b.type = "button";
        b.setAttribute("role", "switch");
        b.setAttribute("aria-labelledby", id);
        if (r.d) b.setAttribute("aria-describedby", id + "d");
        b.addEventListener("click", function () {
          var k = r.k || id, now = b.getAttribute("aria-checked") === "true";
          put(k, r.on ? (now ? r.off : r.on) : !now);
        });
        if (!r.k) P[id] = !!r.v;
        b._on = r.on;
        b._k = r.k || id;
        return b;
      case "sg":
        b = el("span", "st-seg");
        b.setAttribute("role", "radiogroup");
        b.setAttribute("aria-labelledby", id);
        b.style.setProperty("--n", r.o.length);
        b.appendChild(el("i", "st-seg-pill"));
        r.o.forEach(function (o, i) {
          var x = el("button", "", esc(OL(o)));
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
        sw.addEventListener("click", function () { popup(sw, { k: r.k, o: r.ps, color: 1 }, paint); });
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
        if (!r.b) return b;
        // Try button before the keys
        var kp = el("span", "st-pair st-try"), tb = el("button", "st-btn", esc(L(r.b)));
        tb.type = "button";
        tb.setAttribute("aria-describedby", id);
        tb.addEventListener("click", function () { act(r, tb, row); });
        kp.appendChild(tb);
        kp.appendChild(b);
        return kp;
      case "pl":
        b = el("span", "st-place");
        b.setAttribute("role", "radiogroup");
        b.setAttribute("aria-labelledby", id);
        r.o.forEach(function (o, i) {
          var x = el("button", "st-spot s" + i);
          x.type = "button";
          x.setAttribute("role", "radio");
          x.setAttribute("aria-label", OL(o));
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
      var off = !ev(r.e) || !!r.x;
      row.classList.toggle("dis", off);
      $all(row, "button,input,a").forEach(function (x) { if (x.tagName === "A") x.setAttribute("aria-disabled", off ? "true" : "false"); else x.disabled = off && !row.classList.contains("nav"); });
      var dn = row.querySelector(".st-d");
      if (dn) {
        var alt = r.da && r.da.filter(function (a) { return ev(a[0]); })[0];
        dn.textContent = r.y === "pl" ? optL(r, val(r.k)) : fill(alt ? alt[1] : r.d);
      }
    });
    $all(scope, ".st-sw").forEach(function (b) { b.setAttribute("aria-checked", (b._on ? val(b._k) === b._on : val(b._k)) ? "true" : "false"); });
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
      var seen = $all(g, ".st-row").filter(function (r) { return !r.hidden && !r.classList.contains("st-fold"); });
      var fold = g.querySelector(".st-fold");
      if (fold) fold.querySelector(".st-d").textContent = seen.map(function (r) { var t = r.querySelector(".st-t"); return t ? t.textContent : ""; }).filter(Boolean).join(", ");
      g.parentNode.hidden = !seen.length;
    });
  }
  function refresh() {
    if (!main.firstChild) return;
    sync(main.firstChild);
    // Rows may change mid-tour
    if (tc && !tc.hidden && !tHeld) { var at = main.scrollTop; litRows(steps[tAt]); main.scrollTop = at; }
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
    if (lab === "Tur Pengaturan") { explain(null); return; }
    if (r.to) { go(r.to); return; }
    if (lab === "2. Isi Redirect URIs") { H.copy(SPOTIFY_REDIRECT); return; }
    if (lab === "2. Unduh satu model") { H.copy("ollama pull llama3.2"); return; }
    H.note(tr("app"));
  }
  function exportPrefs() {
    var out = {};
    Object.keys(P).forEach(function (k) { if (!/^(steps|ui)\./.test(k)) out[k] = val(k); });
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
        if (!n) H.note(tr("noset"));
      }).catch(function () { H.note(tr("noset")); });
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
      var it = el("button", "", (r.color ? '<i class="st-dot" style="background:' + o[0] + '"></i>' : "") + "<span>" + esc(r.color ? L(o.slice(1)) : OL(o)) + "</span>");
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
  function header(g, crumbTo, crumb, title, note, id) {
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
    if (id) {
      var ex = el("button", "st-btn st-ex", esc(tr("jelas")));
      ex.type = "button";
      ex.addEventListener("click", function () { explain(id); });
      h.appendChild(ex);
    }
    return h;
  }
  function group(title, rows, gi, fold) {
    var w = el("section", "st-gw");
    if (gi !== undefined) w.dataset.gi = gi;
    if (title && !fold) w.appendChild(el("h4", "st-cap", esc(title)));
    var g = el("div", "st-grp");
    if (fold) g.appendChild(foldRow(g));
    rows.forEach(function (r) { var n = rowEl(r); if (fold) n.classList.add("st-folded"); g.appendChild(n); });
    w.appendChild(g);
    return w;
  }
  // Rarely changed rows start closed
  function foldRow(g) {
    var b = el("button", "st-row det nav st-fold", '<span class="st-ic">' + gl("E712") + '</span><span class="st-tx"><span class="st-t">' + esc(tr("adv")) + '</span><span class="st-d"></span></span><span class="st-chev">' + (gl("E70D") || "›") + "</span>");
    b.type = "button";
    b._r = {};
    b.setAttribute("aria-expanded", "false");
    b.addEventListener("click", function () { unfold(g, b.getAttribute("aria-expanded") !== "true"); });
    return b;
  }
  function unfold(g, open) {
    var b = g.querySelector(".st-fold");
    if (!b) return;
    b.setAttribute("aria-expanded", open ? "true" : "false");
    g.classList.toggle("open", open);
  }
  // Page defaults, with one undo
  function footRow(p) {
    var keys = [];
    p.gr.forEach(function (g) { g.r.forEach(function (r) { if (r.k && /^(sw|sg|sl|sd|co|pl|hk)$/.test(r.y)) keys.push(r); }); });
    var w = group("", [{ y: "bt", t: T.restore, g: "E7A7", b: T.reset }]), row = w.querySelector(".st-row"), b = row.querySelector(".st-btn"), undo = null;
    var clone = b.cloneNode(true);
    b.parentNode.replaceChild(clone, b);
    clone.addEventListener("click", function () {
      var d = row.querySelector(".st-t");
      if (undo) { undo.forEach(function (u) { put(u[0], u[1]); }); undo = null; d.textContent = tr("restore"); clone.textContent = tr("reset"); return; }
      var was = [];
      keys.forEach(function (r) {
        var to = D.site.hasOwnProperty(r.k) ? D.site[r.k] : r.v;
        if (to !== undefined && val(r.k) !== to) { was.push([r.k, val(r.k)]); put(r.k, to); }
      });
      d.textContent = tr(was.length ? "restored" : "same");
      if (was.length) { undo = was; clone.textContent = tr("undo"); }
    });
    w.classList.add("st-foot");
    return w;
  }
  function build(to) {
    if (to === "panduan" || to.indexOf("panduan-") === 0) return guidePage(to);
    var pg = el("div", "st-pg"), p = D.pages[to];
    pg.appendChild(header(p.g, p.up, p.up ? L(D.pages[p.up].t) : "", L(p.t), L(p.n), explainable(to) ? to : ""));
    p.gr.forEach(function (g, gi) { pg.appendChild(group(L(g.t), g.r, gi, g.f)); });
    if (p.rs) pg.appendChild(footRow(p));
    return pg;
  }
  function explainable(id) { return !/^(beban|sehat|about|panduan)/.test(id); }

  // Guide and explanations load on demand
  var gLoad = null;
  function guideData() {
    if (window.TepiPanduan) return Promise.resolve(window.TepiPanduan);
    if (!gLoad) gLoad = new Promise(function (res, rej) {
      var s = document.createElement("script");
      s.src = "assets/js/setelan-panduan.js?v=268";
      s.onload = function () { res(window.TepiPanduan); };
      s.onerror = function () { gLoad = null; s.remove(); rej(); };
      document.body.appendChild(s);
    });
    return gLoad;
  }
  function guidePage(to) {
    var pg = el("div", "st-pg"), p = D.pages.panduan;
    function draw(G) {
      pg.textContent = "";
      var bab = G.bab.filter(function (b) { return "panduan-" + b.id === to; })[0];
      if (!bab) {
        pg.appendChild(header(p.g, p.up, L(D.pages[p.up].t), L(p.t), L(p.n)));
        var kinds = [], by = {};
        G.bab.forEach(function (b) { var k = b.k[0]; if (!by[k]) { by[k] = []; kinds.push(k); } by[k].push(b); });
        kinds.forEach(function (k) {
          pg.appendChild(group(L(by[k][0].k), by[k].map(function (b) { var n = String(b.f.length); return { y: "nv", t: b.t, d: [f(T.count[0], n), f(T.count[1], n)], to: "panduan-" + b.id }; })));
        });
      } else {
        pg.appendChild(header(p.g, "panduan", L(p.t), L(bab.t), ""));
        var w = el("section", "st-gw"), g = el("div", "st-grp");
        bab.f.forEach(function (x) {
          var d = el("details", "st-doc");
          d.innerHTML = '<summary class="st-row noic"><span class="st-tx"><span class="st-t">' + esc(L(x[0])) + '</span></span><span class="st-chev">' + (gl("E70D") || "›") + '</span></summary><div class="st-doc-b"><p>' + esc(L(x[1])) + "</p><h5>" + esc(tr("how")) + "</h5><p>" + esc(L(x[2])) + "</p></div>";
          d.firstChild._r = {};
          g.appendChild(d);
        });
        w.appendChild(g);
        pg.appendChild(w);
      }
      sync(pg);
      requestAnimationFrame(function () { fitTitle(pg); });
    }
    if (window.TepiPanduan) draw(window.TepiPanduan);
    else {
      pg.appendChild(header(p.g, p.up, L(D.pages[p.up].t), L(p.t), tr("wait")));
      guideData().then(draw, function () { delete cache[to]; });
    }
    return pg;
  }
  function results(text) {
    var pg = el("div", "st-pg"), found = 0, ql = text.toLowerCase();
    pg.appendChild(el("h3", "st-h st-rh", esc(f(tr("res"), text))));
    // Each hit says where it lives, such as "Dock dan taskbar › Perilaku"
    Object.keys(D.pages).forEach(function (id) {
      var p = D.pages[id];
      if (id === "beban" || id === "sehat" || id === "mulai") return;
      var hits = [];
      p.gr.forEach(function (g) { g.r.forEach(function (r) { if (r.y === "tn" || !ev(r.c)) return; if ((L(r.t) + " " + L(r.d)).toLowerCase().indexOf(ql) >= 0) hits.push(r); }); });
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
    litOff();
    if (to !== "find") before = to;
    cur = to;
    var pg;
    if (to === "find") pg = results(q.value.trim());
    else pg = cache[to] || (cache[to] = build(to));
    swap(pg, soft || to === "find");
    markSide();
    root.classList.toggle("in", true);
    H.title(to === "find" || !D.pages[to] ? "" : L(D.pages[to].t));
    if (tc && !tc.hidden && !tGo) { if (to === steps[tAt].to) tour(tAt, true); else tourHold(); }
  }
  var findT = 0;
  q.addEventListener("input", function () {
    clearTimeout(findT);
    findT = setTimeout(function () { if (q.value.trim()) go("find"); else go(before || "mulai", true); }, 120);
  });
  q.addEventListener("keydown", function (e) { if (e.key === "Escape" && q.value) { e.stopPropagation(); q.value = ""; go(before || "mulai", true); } });
  phoneBack.addEventListener("click", function () { root.classList.remove("in"); markSide(); if (tc && !tc.hidden) tourHold(); var b = list.querySelector("[aria-current]") || list.querySelector(".st-sb"); b.focus(); });

  // Explain one page, or all
  var tc = null, tAt = 0, steps = [], tHeld = false, tGo = false;
  // Page built and up to date
  function ready(k) { var pg = cache[k] || (cache[k] = build(k)); sync(pg); return pg; }
  function explain(id) {
    guideData().then(function (G) {
      var ids = id ? [id] : [];
      if (!id) D.side.forEach(function (x) {
        if (!x.p) return;
        ids.push(x.p);
        Object.keys(D.pages).forEach(function (k) { if (D.pages[k].up === x.p) ids.push(k); });
      });
      var found = [];
      ids.forEach(function (k) {
        if (k === "beban" || k === "sehat" || !G.jelas[k]) return;
        // Steps in row order, absent ones skipped
        var pg = ready(k), all = $all(pg, ".st-row"), only = G.jelas[k].length === 1;
        G.jelas[k].map(function (s, i) { var h = stepRows(pg, s, only)[0]; return { to: k, s: s, only: only, i: i, at: h ? all.indexOf(h.rows[0]) : -1 }; })
          .filter(function (x) { return x.at >= 0; }).sort(function (a, b) { return a.at - b.at || a.i - b.i; }).forEach(function (x) { found.push(x); });
      });
      if (!found.length) return;
      steps = found;
      tAt = 0;
      tour(0);
    }, function () { H.note(tr("app")); });
  }
  function tour(i, quiet) {
    if (!tc) {
      tc = el("div", "st-tour");
      tc.setAttribute("role", "dialog");
      tc.innerHTML = '<p class="st-tn"></p><h4 class="st-tt" id="st-tt" aria-live="polite"></h4><p class="st-tb" aria-live="polite"></p><p class="st-tl"></p><p class="st-ti"></p><div class="st-tbtn"><button type="button" class="st-btn" data-t="skip"></button><span></span><button type="button" class="st-btn" data-t="back"></button><button type="button" class="st-btn pri" data-t="next"></button></div>';
      tc.setAttribute("aria-labelledby", "st-tt");
      tc.addEventListener("click", function (e) {
        var b = e.target.closest("[data-t]");
        if (!b) return;
        if (b.dataset.t === "skip") tourEnd();
        else if (tHeld) tour(tAt);
        else tour(tAt + (b.dataset.t === "back" ? -1 : 1));
      });
      root.appendChild(tc);
    }
    // Skip steps whose rows are gone
    var way = i < tAt ? -1 : 1, at = Math.max(0, i);
    while (steps[at] && !stepRows(ready(steps[at].to), steps[at].s, steps[at].only).length) at += way;
    if (!steps[at]) { if (way > 0) tourEnd(); return; }
    tAt = at;
    tHeld = false;
    var st = steps[at], s = st.s;
    if (cur !== st.to) { q.value = ""; tGo = true; go(st.to); tGo = false; }
    root.classList.add("in");
    say(L(D.pages[st.to].t) + " · " + f(tr("of"), at + 1, steps.length), L(s.t), [L(s.a), L(s.b)].filter(Boolean).join(" "), s.c ? L(s.c) : "", tr(at + 1 >= steps.length ? "done" : "next"));
    tc.querySelector('[data-t="back"]').disabled = at === 0;
    tc.hidden = false;
    litRows(st);
    if (!quiet) tc.querySelector('[data-t="next"]').focus({ preventScroll: true });
  }
  function say(name, title, body, rest, next) {
    function txt(c, s) { tc.querySelector(c).textContent = s; }
    txt(".st-tn", name);
    txt(".st-tt", title);
    txt(".st-tb", body);
    txt(".st-tl", rest ? tr("idle") : "");
    txt(".st-ti", rest);
    txt('[data-t="skip"]', tr("skip"));
    txt('[data-t="back"]', tr("back"));
    txt('[data-t="next"]', next);
    tc.querySelector('[data-t="back"]').hidden = tHeld;
  }
  // Another page mid-tour: the card waits
  function tourHold() {
    var name = L(D.pages[steps[tAt].to].t);
    tHeld = true;
    litOff();
    if (tFold) { unfold(tFold, false); tFold = null; }
    root.classList.add("held");
    say(name, f(tr("held"), name), "", "", tr("resume"));
    tourPlace(main.firstChild);
  }
  // Open the page holding row k, row lit
  function spot(k) {
    var at = null;
    eachRow(function (r, id) { if (!at && r.k === k && id !== "mulai") at = id; });
    if (!at) return;
    go(at);
    var row = $all(main.firstChild, ".st-row").filter(function (n) { return n._r && n._r.k === k; })[0];
    if (!row) return;
    $all(root, ".st-spot-on").forEach(function (n) { n.classList.remove("st-spot-on"); });
    if (row.classList.contains("st-folded")) unfold(row.parentNode, true);
    row.classList.add("st-spot-on");
    main.scrollTop = Math.max(0, row.offsetTop - main.clientHeight / 3);
    setTimeout(function () { row.classList.remove("st-spot-on"); }, 2400);
  }
  // A step's rows, else its group
  function stepRows(pg, s, only) {
    var want = (s.rows || []).map(L), whole = want[0] === "*", taken = [], hits = [];
    var all = $all(pg, ".st-gw:not(.st-foot):not(.st-ask)").filter(function (w) { return !w.hidden; });
    function title(r) { var t = r.querySelector(".st-t"); return t ? t.textContent : ""; }
    function cap(w) { var c = w.querySelector(".st-cap"); return c ? c.textContent : ""; }
    function asked(n) {
      return want.some(function (x) { return x === n || (x.indexOf("{0}") >= 0 && n.indexOf(x.split("{0}")[0]) === 0 && n.slice(-x.split("{0}")[1].length || n.length) === x.split("{0}")[1]); });
    }
    if (!whole) all.forEach(function (w) {
      var rows = $all(w, ".st-row:not(.st-fold)"), got = rows.filter(function (r) { var n = title(r); return n && !r.hidden && taken.indexOf(n) < 0 && asked(n); });
      taken = taken.concat(rows.map(title));
      if (got.length) hits.push({ g: w.querySelector(".st-grp"), rows: got });
    });
    if (hits.length) return hits;
    var at = all.filter(function (w) { return s.g && cap(w) === L(s.g); }).slice(0, 1);
    if (!at.length && s.g && s.g[0] === "Lanjutan") at = all.filter(function (w) { return w.querySelector(".st-fold"); }).slice(0, 1);
    if (!at.length && whole && s.g && s.g[0] === "Lainnya") at = all.slice(1).filter(function (w) { return !cap(w) && !w.querySelector(".st-fold"); }).slice(-1);
    if (!at.length && whole && only) at = all;
    if (!at.length && whole && all.length && !cap(all[0])) at = all.slice(0, 1);
    at.forEach(function (w) {
      var rows = $all(w, ".st-row").filter(function (r) { return !r.hidden; }), open = rows.filter(function (r) { return !r.classList.contains("st-folded"); });
      if (rows.length) hits.push({ g: w.querySelector(".st-grp"), rows: open.length > 1 || !open.length || !open[0].classList.contains("st-fold") ? open : rows });
    });
    return hits;
  }
  function litOff() {
    $all(root, ".st-lit").forEach(function (n) { n.classList.remove("st-lit"); });
    $all(root, ".st-ring").forEach(function (n) { n.remove(); });
  }
  // Rows lit and ringed above the card
  var tFold = null;
  function litRows(st) {
    if (ask) ask.remove();
    var pg = main.firstChild, hits = stepRows(pg, st.s, st.only), keep = null;
    litOff();
    root.classList.add("touring");
    root.classList.toggle("held", !hits.length);
    hits.forEach(function (h) { if (h.rows.some(function (r) { return r.classList.contains("st-folded"); })) keep = h.g; });
    if (tFold && tFold !== keep) { unfold(tFold, false); tFold = null; }
    if (keep && !keep.classList.contains("open")) { unfold(keep, true); tFold = keep; }
    var top = 1e9, end = 0, k = zoom(), at = main.getBoundingClientRect().top - main.scrollTop * k[1];
    hits.forEach(function (h) {
      var box = h.g.getBoundingClientRect(), a = h.rows[0].getBoundingClientRect(), z = h.rows[h.rows.length - 1].getBoundingClientRect(), i = el("i", "st-ring");
      h.rows.forEach(function (r) { r.classList.add("st-lit"); });
      i.style.top = (a.top - box.top) / k[1] + "px";
      i.style.height = (z.bottom - a.top) / k[1] + "px";
      h.g.appendChild(i);
      top = Math.min(top, (a.top - at) / k[1]);
      end = Math.max(end, (z.bottom - at) / k[1]);
    });
    var free = tourPlace(pg), to = Math.max(0, end - free);
    if (to > top - 8) to = Math.max(0, top - (end - top - free < 40 ? 8 : 46));
    main.scrollTop = hits.length ? to : 0;
  }
  // Window size animates through a scale
  function zoom() { var a = root.getBoundingClientRect(); return [a.width / root.offsetWidth || 1, a.height / root.offsetHeight || 1]; }
  // Card as wide as the rows
  function tourPlace(pg) {
    var a = root.getBoundingClientRect(), g = pg.querySelector(".st-grp"), b = g && g.getBoundingClientRect(), wide = b && b.width && root.clientWidth >= 720, k = zoom();
    tc.style.left = wide ? (b.left - a.left) / k[0] + "px" : "";
    tc.style.width = wide ? b.width / k[0] + "px" : "";
    tc.classList.toggle("wide", tc.offsetWidth >= 520 && !tHeld);
    root.style.setProperty("--tour", (main.clientHeight ? main.offsetTop + main.clientHeight : root.clientHeight) - tc.offsetTop + 12 + "px");
    return tc.offsetTop - main.offsetTop - 12;
  }
  function tourEnd() {
    if (!tc) return;
    tc.hidden = true;
    tHeld = false;
    root.classList.remove("touring");
    root.classList.remove("held");
    litOff();
    if (tFold) { unfold(tFold, false); tFold = null; }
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
    if (tc && !tc.hidden && !tHeld) tour(tAt, true);
  });
  H.onChange(refresh);
  window.addEventListener("resize", function () { markSide(); if (main.firstChild) fitTitle(main.firstChild); });
  if (window.ResizeObserver) new ResizeObserver(function () { if (tc && !tc.hidden) { if (tHeld) tourPlace(main.firstChild); else litRows(steps[tAt]); } }).observe(root);

  // Build the other pages in idle time
  var idleQ = [];
  function prebuild() {
    if (H.warm) { var g = []; JSON.stringify(D).replace(/"g":"([0-9A-F]{4})"/g, function (m, c) { g.push(c); }); H.warm(g); }
    idleQ = Object.keys(D.pages).filter(function (k) { return k !== "panduan"; });
    idleStep();
  }
  function idleStep() {
    var later = window.requestIdleCallback || function (fn) { return setTimeout(function () { fn({ timeRemaining: function () { return 8; } }); }, 60); };
    later(function (d) {
      while (idleQ.length && d.timeRemaining() > 4) { var id = idleQ.shift(); if (!cache[id]) cache[id] = build(id); }
      if (idleQ.length) idleStep();
    });
  }
  // Build once on first open
  var booted = false;
  function boot(first) {
    if (!booted) {
      booted = true;
      sideFill();
      go(first || "mulai");
      prebuild();
      root.classList.remove("in");
    }
  }
  H.ready({ go: function (id) { if (booted) go(id); else boot(id); }, tour: function () { boot(); explain(null); }, val: val, boot: function () { boot(); }, spot: function (k) { boot(); spot(k); } });
  boot();
})();
