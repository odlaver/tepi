(() => {
  "use strict";
  const D = document, V = window, R = D.documentElement, hp = D.getElementById("hp");
  const $ = (s, r) => (r || hp).querySelector(s), $$ = (s, r) => Array.from((r || hp).querySelectorAll(s));
  const clamp = (v, a, b) => Math.min(b, Math.max(a, v)), lerp = (a, b, p) => a + (b - a) * p;
  const UA = navigator.userAgent, tenang = matchMedia("(prefers-reduced-motion: reduce)");
  const IOS = /iPhone|iPad|iPod/i.test(UA) || (/Macintosh/.test(UA) && navigator.maxTouchPoints > 1);
  if (IOS) R.classList.add("hp-apel");

  // Same language rules as the desktop page
  let S = {};
  try { S = JSON.parse(localStorage.getItem("tepi.desk")) || {}; } catch (e) { }
  const bhs = navigator.languages && navigator.languages.length ? navigator.languages : [navigator.language || "id"];
  let en = ((location.search.match(/[?&]lang=(en|id)\b/) || [])[1] || S.lang || (bhs.some(l => /^(id|in)\b/i.test(l)) ? "id" : "en")) === "en";
  const t = (a, b) => en ? b : a;
  const kabar = s => { $("#hp-kabar").textContent = s; };

  // Icons
  const IC = {
    play: '!<path d="M7 4.5 19 12 7 19.5z"/>',
    jeda: '!<rect x="6" y="4.5" width="4" height="15" rx="1.2"/><rect x="14" y="4.5" width="4" height="15" rx="1.2"/>',
    maju: '!<path d="M5 5 15 12 5 19z"/><rect x="16.5" y="5" width="2.5" height="14" rx="1"/>',
    mundur: '!<path d="M19 5 9 12 19 19z"/><rect x="5" y="5" width="2.5" height="14" rx="1"/>',
    cek: '<path d="M5 12.5 10 17.5 19 7"/>', silang: '<path d="M6 6 18 18M18 6 6 18"/>',
    timer: '<circle cx="12" cy="13.5" r="7.5"/><path d="M12 13.5V9.5M10 3h4M18.5 6 19.8 4.8"/>',
    rumah: '<path d="M4 11 12 4 20 11M6 9.5V20H18V9.5"/><rect x="10" y="14" width="4" height="6" rx="1"/>',
    sembunyi: '<path d="M3 12Q12 3 21 12Q12 21 3 12M4 4 20 20"/>',
    balas: '<path d="M9 5 3.5 10.5 9 16M3.5 10.5H13Q20.5 10.5 20.5 19"/>',
    musik: '<path d="M9 17V5L19 3.5V15"/><circle cx="6.5" cy="17.5" r="2.4" fill="currentColor"/><circle cx="16.5" cy="15.5" r="2.4" fill="currentColor"/>',
    dering: '<path d="M5 17 6.5 15V10.5Q6.5 4.5 12 4.5Q17.5 4.5 17.5 10.5V15L19 17zM10 20.5h4"/>',
    getar: '<rect x="8" y="4" width="8" height="16" rx="2.2"/><path d="M4.5 8.5V15.5M19.5 8.5V15.5"/>',
    senyap: '<path d="M4 9.5H7.5L12 5.5V18.5L7.5 14.5H4zM16 10 20.5 14.5M20.5 10 16 14.5"/>',
    suara: '<path d="M4 9.5H7.5L12 5.5V18.5L7.5 14.5H4zM15.83 9.17A4 4 0 0 1 15.83 14.83M18.2 7.32A7 7 0 0 1 18.2 16.68"/>',
    rak: '<path d="M3.5 13 7 5H17L20.5 13"/><rect x="3.5" y="13" width="17" height="6.5" rx="2"/><path d="M3.5 13H9L10 15.5H14L15 13H20.5"/>',
    atur: '<path d="M4 7H11M17 7H20M4 17H7M13 17H20"/><circle cx="14" cy="7" r="2.6"/><circle cx="10" cy="17" r="2.6"/>',
    laptop: '<rect x="5" y="5" width="14" height="10" rx="1.5"/><path d="M2.5 19H21.5"/>',
    gembok: '<rect x="5" y="10.5" width="14" height="10" rx="2.5"/><path d="M8 10.5V8Q8 3.5 12 3.5Q16 3.5 16 8V10.5M12 14.5V16.5"/>',
    kalender: '<rect x="4" y="5.5" width="16" height="14.5" rx="2.5"/><path d="M4 10H20M8.5 3V7M15.5 3V7"/>',
    senter: '<path d="M7 3.5H17V7L14.5 10.5V20.5H9.5V10.5L7 7zM12 13V15"/>',
    berkas: '<path d="M14 3.5H6V20.5H18V7.5zM14 3.5V7.5H18M9 12.5H15M9 16H13"/>',
    teks: '<path d="M5 6.5V4.5H19V6.5M12 4.5V19.5M9.5 19.5H14.5"/>',
    kirim: '<path d="M20.5 3.5 3.5 10.5 10.5 13.5 13.5 20.5zM20.5 3.5 10.5 13.5"/>',
    turun: '<path d="M12 4V19.5M6 13.5 12 19.5 18 13.5"/>',
    belok: '<path d="M18.5 20V13.5Q18.5 8.5 13.5 8.5H4.5M9.5 3.5 4.5 8.5 9.5 13.5"/>',
    layar: '<rect x="6.5" y="3" width="11" height="18" rx="2.5"/><path d="M12 8.5V13M12 16V16.1"/>',
    chat: '<path d="M4 6Q4 4 6 4H18Q20 4 20 6V14Q20 16 18 16H10L5.5 20V16Q4 16 4 14z"/>',
    tetes: '<path d="M12 3.5Q18.5 10.5 18.5 14.5A6.5 6.5 0 0 1 5.5 14.5Q5.5 10.5 12 3.5z"/>',
    ig: '<rect x="3.5" y="3.5" width="17" height="17" rx="5"/><circle cx="12" cy="12" r="4"/><circle cx="16.8" cy="7.2" r=".6" fill="currentColor"/>',
    kopi: '<path d="M4 9.7h12v5.04a5.16 5.16 0 0 1-5.16 5.16H9.16A5.16 5.16 0 0 1 4 14.74zM16 11.5h1.56a2.64 2.64 0 0 1 0 5.28h-1.92M7.6 4.06c-.72.96.72 1.68 0 2.64M11.2 4.06c-.72.96.72 1.68 0 2.64"/>'
  };
  const ic = (n, s) => { const f = IC[n][0] === "!"; return `<svg class="hp-i${f ? " f" : ""}" width="${s || 18}" height="${s || 18}" viewBox="0 0 24 24" aria-hidden="true">${f ? IC[n].slice(1) : IC[n]}</svg>`; };
  const cincin = (s, w, k) => { const r = (s - w) / 2, c = s / 2; return `<svg class="hp-cincin" width="${s}" height="${s}" aria-hidden="true"><circle cx="${c}" cy="${c}" r="${r}" stroke-width="${w}"/><circle data-c="${k}" cx="${c}" cy="${c}" r="${r}" stroke-width="${w}" pathLength="100" stroke-dasharray="100 100" stroke-dashoffset="100"/></svg>`; };
  const isiCincin = (k, p) => $$(`[data-c="${k}"]`).forEach(c => { c.style.strokeDashoffset = 100 - 100 * clamp(p, 0, 1); c.style.opacity = p > .002 ? 1 : 0; });
  const gambar = n => `url(assets/img/hp-${n}.webp)`;

  // Shape, mirrored around the camera
  const T = 9, SB = 43, DIAM = 39, K = .5522848;
  // Body starts behind the pill
  function bentuk(n, w, b, rb) {
    const S = clamp(b - 30, T, SB), dx = w - n, tall = b - S, s = [];
    let p = [0, T];
    const L = (x, y) => { s.push([p, 0, 0]); p = [x, y]; };
    const C = (a, c, d, e, f, g) => { s.push([p, [a, c], [d, e]]); p = [f, g]; };
    const sudut = (cx, cy, ax, ay, bx, by, r, e) => { const g = e - (4 * e - 2.3431458 * r) / 3; C(cx - ax * g, cy - ay * g, cx + bx * g, cy + by * g, cx + bx * e, cy + by * e); };
    if (dx < .5) {
      const r = Math.min(15, n, (b - T) / 2);
      L(n - r, T); sudut(n, T, 1, 0, 0, 1, r, r); L(n, b - r); sudut(n, b, 0, 1, -1, 0, r, r);
    } else {
      const body = Math.min(rb, w, tall / 2), reach = room => rb >= 16 ? Math.min(body * 1.28, Math.max(body, room)) : body;
      let f = Math.min(12, dx - body, (S - T) / 2);
      if (f < 1) f = 0;
      const top = Math.min(15, n), er = reach(Math.min(dx - f, tall / 2)), eb = reach(Math.min(w, tall / 2));
      L(n - top, T); sudut(n, T, 1, 0, 0, 1, top, top);
      if (dx < body) {
        const a = Math.acos((body - dx) / body), c = Math.cos(a), d = Math.sin(a), k = 4 / 3 * Math.tan(a / 4) * body, cx = w - body, cy = S + body;
        L(n, cy - body * d); C(cx + body * c + k * d, cy - body * d + k * c, w, cy - k, w, cy);
      } else {
        L(n, S - f);
        if (f) C(n, S - f + K * f, n + f - K * f, S, n + f, S);
        L(w - er, S); sudut(w, S, 1, 0, 0, 1, body, er);
      }
      L(w, b - eb); sudut(w, b, 0, 1, -1, 0, body, eb);
    }
    L(0, b);
    const q = v => Math.round(v * 100) / 100;
    let o = `M0 ${T}`;
    s.forEach((e, i) => { const z = i + 1 < s.length ? s[i + 1][0] : p; o += e[1] ? `C${q(e[1][0])} ${q(e[1][1])} ${q(e[2][0])} ${q(e[2][1])} ${q(z[0])} ${q(z[1])}` : `L${q(z[0])} ${q(z[1])}`; });
    for (let i = s.length - 1; i >= 0; i--) { const e = s[i]; o += e[1] ? `C${q(-e[2][0])} ${q(e[2][1])} ${q(-e[1][0])} ${q(e[1][1])} ${q(-e[0][0])} ${q(e[0][1])}` : `L${q(-e[0][0])} ${q(e[0][1])}`; }
    return o + "z";
  }

  // Springs, same constants as the app
  const BUKA = [340, 29], TUTUP = [420, 41];
  const G = { n: [51, .05], w: [51, .05], b: [DIAM, .05], r: [15, .05], x: [0, .0008] };
  for (const k in G) G[k] = { v: G[k][0], to: G[k][0], s: 0, k: 420, c: 41, e: G[k][1], z: 0 };
  function langkah(a, dt) {
    if (a.z > 0) { a.z -= dt; return true; }
    for (let q = dt; q > 0; q -= 1 / 240) { const h = Math.min(q, 1 / 240); a.s += (a.k * (a.to - a.v) - a.c * a.s) * h; a.v += a.s * h; }
    if (Math.abs(a.to - a.v) < a.e && Math.abs(a.s) < a.e * 10) { a.v = a.to; a.s = 0; return false; }
    return true;
  }
  let raf = 0, lalu = 0;
  function jalan() { if (!raf) { lalu = performance.now(); raf = requestAnimationFrame(detik); } }
  function detik(now) {
    const dt = clamp((now - lalu) / 1000, .001, .05); lalu = now;
    let sibuk = false;
    for (const k in G) if (G[k].v !== G[k].to || G[k].s) sibuk = langkah(G[k], dt) || sibuk;
    if (kir.ada) { majuKirim(now); sibuk = true; }
    lukis();
    raf = sibuk ? requestAnimationFrame(detik) : 0;
  }
  function arah(g, buka, v) {
    const m = buka ? BUKA : TUTUP;
    for (const k of ["n", "w", "b", "r"]) {
      const a = G[k];
      a.to = g[k]; a.k = k === "b" && buka ? 300 : m[0]; a.c = m[1]; a.z = k === "b" && buka && !a.s && !v ? .024 : 0;
      if (tenang.matches) { a.v = a.to; a.s = a.z = 0; }
    }
    if (v) G.b.s = v;
    jalan();
  }

  // Island layers
  const isl = $("#hp-isl"), inn = $("#hp-panel"), pil = $("#hp-pil"), jalur = $("#hp-bentuk"), kulit = $(".hp-kulit"), mata = $(".hp-mata");
  let pw = 358, now = { t: "mata" }, tangan = false, ring = null, kartu = null, aktif = 0, tutupSaja = false;
  const lapis = (c, h) => { const e = D.createElement("div"); e.className = "hp-lay " + c; e.innerHTML = h; inn.append(e); return e; };
  const buang = e => { e.classList.remove("on"); e.style.cssText = ""; e.inert = true; setTimeout(() => e.remove(), 220); };
  const baris = lapis("hp-barislirik", "");
  const tab = lapis("hp-tab", '<div class="hp-tabs" role="tablist"></div><div class="hp-hals"></div>');
  tab.inert = true;
  const besar = v => v.t === "kartu" || v.t === "tab";

  function lukis() {
    const n = Math.max(12, G.n.v), s = bentuk(n, Math.max(n, G.w.v), Math.max(DIAM - 4, G.b.v), G.r.v);
    jalur.setAttribute("d", s);
    inn.style.clipPath = `path("${s}")`;
    kulit.style.clipPath = `path("${bentukKulit(s)}")`;
    if (ring) { ring.l.style.transform = `translateX(${-n}px)`; ring.r.style.transform = `translateX(${n - ring.rw}px)`; }
    if (now.t === "tab" || tab.style.opacity) lukisTab();
  }
  // Glass box starts 360 px left
  const bentukKulit = s => isl.dataset.bahan === "hitam" ? s : s.replace(/([MLC ])(-?[\d.]+) (-?[\d.]+)/g, (m, a, x, y) => `${a}${Math.round((+x + 360) * 100) / 100} ${y}`);

  function siapRingkas(c) {
    if (ring && ring.key === c.key) return;
    if (ring) buang(ring.el);
    const el = lapis("hp-ringkas", `<span class="hp-l">${c.l}</span><span class="hp-r${c.tx ? " tx" : ""}">${c.r}</span>`);
    ring = { key: c.key, el, l: $(".hp-l", el), r: $(".hp-r", el) };
    ring.rw = ring.r.offsetWidth; ring.n = Math.max(54, Math.ceil(22 + Math.max(ring.l.offsetWidth, ring.rw)));
  }
  function siapKartu(v) {
    if (kartu && kartu.key === v.key) return;
    if (kartu) buang(kartu.el);
    const el = lapis("hp-kartu", KARTU[v.key]());
    el.setAttribute("role", "group"); el.setAttribute("aria-label", namaKartu(v.key));
    kartu = { key: v.key, el };
  }
  function ukuran(v) {
    if (v.t === "mata") return { n: 51, w: 51, b: DIAM, r: 15 };
    if (v.t === "ringkas") return v.baris ? { n: ring.n, w: Math.max(ring.n + 20, lebarBaris / 2), b: SB + 32, r: 18 } : { n: ring.n, w: ring.n, b: DIAM, r: 15 };
    const e = v.t === "kartu" ? kartu.el : hal[v.i], h = v.t === "kartu" ? e.offsetHeight : tinggiHal(v.i) + 68;
    e.style.touchAction = e.scrollHeight > e.clientHeight + 2 ? "pan-y" : "";
    return { n: 54, w: pw / 2, b: SB + h, r: 24 };
  }
  function siapkan(v) {
    if (v.t === "ringkas") siapRingkas(v);
    if (v.t === "kartu") siapKartu(v);
    if (v.t === "tab") { segarHal(); if (now.t !== "tab") { G.x.v = G.x.to = v.i; G.x.s = 0; } }
  }
  function tampil(v, vel) {
    const lama = now;
    siapkan(v);
    now = v;
    if ((v.t === "tab") !== (lama.t === "tab")) barB = v.t === "tab" ? ukuran(v).b : G.b.to;
    if (v.t === "tab") pilihTab(v.i);
    const kelas = (e, y) => { if (e) { e.classList.toggle("on", !!y); e.inert = !y; } };
    kelas(mata, v.t === "mata"); kelas(ring && ring.el, v.t === "ringkas"); kelas(baris, v.baris);
    kelas(kartu && kartu.el, v.t === "kartu"); kelas(tab, v.t === "tab");
    pil.setAttribute("aria-expanded", besar(v)); isl.classList.toggle("hp-buka", besar(v));
    arah(ukuran(v), besar(v) || (v.t === "ringkas" && lama.t === "mata"), vel);
    const lp = besar(v) ? 112 : Math.max(102, 2 * ukuran(v).n);
    pil.style.width = lp + "px"; pil.style.left = -lp / 2 + "px";
    if (v.t === "ringkas" && v.irama && lama.key !== v.key) irama();
    tutupJam(); kedip(); segar();
  }
  function irama() { isl.classList.remove("hp-bunyi"); if (M.main) { void isl.offsetWidth; isl.classList.add("hp-bunyi"); } }
  let ked = 0;
  function kedip() {
    clearTimeout(ked);
    if (now.t !== "mata" || D.hidden || tenang.matches) return;
    ked = setTimeout(() => { mata.classList.remove("kedip"); void mata.offsetWidth; mata.classList.add("kedip"); kedip(); }, 4000 + Math.random() * 3000);
  }

  // What the island shows now
  let kilatan = null, kt = 0;
  function kilat(v, ms) {
    kilatan = v; tangan = false; tampil(v); clearTimeout(kt);
    kt = setTimeout(() => { kilatan = null; if (!tangan) tampil(diam()); }, ms || 2200);
  }
  const hasil = (i, s) => kilat({ t: "ringkas", key: "h" + s, l: ic(i, 16), r: s, tx: 1 });
  function diam() {
    if (kilatan) return kilatan;
    if (kir.ada) return { t: "ringkas", key: "kirim", l: ic("turun", 16), r: cincin(18, 2.6, "kirim") };
    const a = adegan();
    if (a === "pesan" && St.pesan) return { t: "kartu", key: St.pesan };
    if (a === "rute" && St.rute) return { t: "ringkas", key: "rute", l: ic("belok", 16), r: `<span data-jarak>${jarak()} m</span>`, tx: 1 };
    if (a === "agen" && St.agen) return { t: "kartu", key: "agen" };
    if (a === "lagu" || a === "kunci" || (a === "bahan" && (!St.bahan || !muatPanel()))) return { t: "ringkas", key: "lagu" + M.i, irama: 1, baris: a !== "kunci" || larikKunci === 0, l: `<span class="hp-sampul" style="width:22px;height:22px;background-image:${gambar("lagu-" + (M.i + 1))}"></span>`, r: '<span class="hp-bars"><i></i><i></i><i></i><i></i></span>' };
    if (a === "bahan") return { t: "tab", i: 1 };
    if (W.jenis && (W.lari || W.sisa)) return { t: "ringkas", key: "timer", l: cincin(18, 2.6, "timer"), r: `<span data-waktu>${W.teks()}</span>`, tx: 1 };
    return { t: "mata" };
  }
  function terbuka() {
    const a = adegan();
    if (kir.ada) return { t: "tab", i: 2 };
    if (a === "pesan" && St.pesan) return { t: "kartu", key: St.pesan };
    if (a === "rute" && St.rute) return { t: "kartu", key: "rute" };
    if (a === "agen" && St.agen) return { t: "kartu", key: "agen" };
    if (a === "fokus") return { t: "tab", i: 4 };
    if (a === "kirim") return { t: "tab", i: 2 };
    if (a === "lagu" || a === "kunci" || a === "bahan") return { t: "tab", i: 1 };
    return { t: "tab", i: W.jenis ? 4 : 0 };
  }
  function buka(v, vel) { clearTimeout(kt); kilatan = null; tangan = true; petunjuk(false); muncul(); tampil(v, vel); }
  function tutup(vel) {
    if (now.t === "kartu" && now.key === "agen") St.agen = 0;
    if (now.t === "kartu" && /pesan|balas/.test(now.key)) St.pesan = "";
    if (now.t === "tab" && adegan() === "bahan") St.bahan = 0;
    const dalam = inn.contains(D.activeElement);
    tangan = false; tombolAdegan(); tampil(diam(), vel);
    if (dalam) pil.focus({ preventScroll: true });
  }
  function sembunyi(y) {
    isl.classList.toggle("hp-sembunyi", y); inn.inert = y;
    pil.setAttribute("aria-label", y ? t("Tampilkan lagi island", "Show the island again") : t("Island Tepi", "Tepi island"));
    $(".hp-petunjuk").textContent = y ? t("Island disembunyikan. Ketuk kamera untuk menampilkannya lagi.", "The island is hidden. Tap the camera to show it again.") : t("Island di sekitar kamera ini bisa diketuk.", "The island around this camera responds to taps.");
    petunjuk(y);
  }
  const muncul = () => { if (isl.classList.contains("hp-sembunyi")) sembunyi(false); };
  const petunjuk = y => $(".hp-petunjuk").classList.toggle("on", y);

  // Cards
  const St = { pesan: "pesan", rute: 1, agen: 1, bahan: 1, pernah: 0 };
  const JAWAB = [["10 menit lagi", "In 10 minutes"], ["Aku sudah di jalan", "On my way"], ["Jam 9, ya", "At 9"]];
  const tb = (a, s, i, k) => `<button type="button" class="hp-tb${k ? " kuat" : ""}" data-a="${a}">${i ? ic(i, 16) : ""}${s}</button>`;
  const rani = (b, s, p) => `<div class="hp-orang"><span class="hp-bulat" aria-hidden="true">R</span><div><b>${b}<small>${s}</small></b><p>${p}</p></div></div>`;
  const tanya = () => t("Jadi berangkat jam berapa? Aku sudah di depan gerbang.", "What time are we leaving? I'm already at the gate.");
  const KARTU = {
    pesan: () => rani("Rani", t("baru", "now"), tanya()) + `<div class="hp-tombol">${tb("balas", t("Balas", "Reply"), "balas", 1)}${tb("dibaca", t("Tandai dibaca", "Mark as read"))}</div>`,
    balas: () => rani(t("Balas ke Rani", "Reply to Rani"), "", tanya()) + `<div class="hp-tombol">${JAWAB.map((j, i) => tb("jawab" + i, t(j[0], j[1]))).join("")}</div>`,
    rute: () => `<div class="hp-orang"><span class="hp-bulat kotak">${ic("belok", 22)}</span><div><b>${t("Belok kiri", "Turn left")}</b><p><span data-jarak>${jarak()} m</span>, Jalan Melati</p></div></div><div class="hp-tombol">${tb("akhiri", t("Akhiri rute", "End route"))}</div>`,
    agen: () => `<div class="hp-orang"><span class="hp-bulat">${ic("laptop", 20)}</span><div><b>${t("Claude minta Bash", "Claude wants Bash")}</b><p>${t("toko-buku di laptop", "toko-buku on the laptop")}</p></div></div><div class="hp-kode">npm run build</div><div class="hp-tombol">${tb("tolak", t("Tolak", "Deny"), "silang")}${tb("izinkan", t("Izinkan", "Allow"), "cek", 1)}</div>`,
    menu: () => `<div class="hp-menu"><button type="button" data-a="menu-timer">${ic("timer")}Timer</button><button type="button" data-a="menu-bahan">${ic("tetes")}${t("Bahan island", "Island material")}</button><button type="button" data-a="menu-sembunyi">${ic("sembunyi")}${t("Sembunyi 1 jam", "Hide for 1 hour")}</button></div>`
  };
  const namaKartu = k => ({ pesan: t("Pesan dari Rani", "Message from Rani"), balas: t("Balas ke Rani", "Reply to Rani"), rute: t("Navigasi", "Navigation"), agen: t("Izin agen", "Agent permission"), menu: t("Menu cepat", "Quick menu") })[k];

  // Song
  const bait = (a, b, g) => a.reduce((o, s) => { b.forEach((l, i) => o.push([s + i * g, l])); o.push([s + b.length * g, "♪"]); return o; }, [[0, "♪"]]);
  const LAGU = [
    { j: "Lampu Kota", a: "Senja Rupa", d: 200, l: bait([24, 60.08, 96.16, 132.24], ["Lampu kota menyala satu-satu", "Aku masih di sini, di tepi", "Malam ini tak perlu terburu", "Biar lagu yang menemanimu", "Lampu kota, jangan padam dulu", "Simpan sisa cerita hari ini", "Besok kita mulai dari sini"], 4.4) },
    { j: "Hujan di Kaca", a: "Pagi Biru", d: 187, l: bait([12, 52, 92, 132], ["Hujan mengetuk kaca jendela", "Teh di meja sudah dingin", "Lagu lama diputar lagi", "Semua terasa dekat"], 5) }
  ];
  const M = { i: 0, dari: 23.8, t0: 0, main: false, henti: false };
  const lagu = () => LAGU[M.i];
  const posisi = () => Math.min(lagu().d, M.dari + (M.main ? (performance.now() - M.t0) / 1000 : 0));
  const larik = p => { const l = lagu().l; let i = 0; while (i + 1 < l.length && l[i + 1][0] <= p + .02) i++; return i; };
  function putar(y) { if (M.main === y) return; M.dari = posisi(); M.t0 = performance.now(); M.main = y; if (y) irama(); else isl.classList.remove("hp-bunyi"); segar(); }
  function loncat(p) { M.dari = p; M.t0 = performance.now(); segar(); }
  function ganti(a) { M.i = (M.i + a + LAGU.length) % LAGU.length; M.dari = M.i ? 11.8 : 23.8; M.t0 = performance.now(); bangunLirik(); ukurBaris(); segar(); if (!tangan) tampil(diam()); }
  const mmss = s => { s = Math.max(0, Math.floor(s)); return Math.floor(s / 60) + ":" + String(s % 60).padStart(2, "0"); };

  // Timer
  const W = {
    jenis: "", lama: 0, dari: 0, t0: 0, lari: false, auto: false, sisa: 0, ke: 0,
    lewat() { return W.dari + (W.lari ? (performance.now() - W.t0) / 1000 : 0); },
    nilai() { return W.lama ? Math.max(0, W.lama - W.lewat()) : W.lewat(); },
    teks() { return mmss(W.lama ? Math.ceil(W.nilai() - .02) : W.nilai()); },
    mulai(j, m, a) { Object.assign(W, { jenis: j, lama: m * 60, dari: 0, t0: performance.now(), lari: true, auto: !!a, sisa: 1 }); W.alarm(); segar(); },
    jeda() { W.dari = W.lewat(); W.t0 = performance.now(); W.lari = !W.lari; W.auto = false; W.alarm(); segar(); },
    tambah() { W.lama += 60; W.auto = false; W.alarm(); segar(); },
    henti() { Object.assign(W, { jenis: "", lari: false, sisa: 0 }); clearTimeout(W.ke); segar(); },
    alarm() { clearTimeout(W.ke); if (W.lari && W.lama) W.ke = setTimeout(() => { W.henti(); hasil("cek", t("Selesai", "Done")); kabar(t("Timer selesai.", "The timer is done.")); }, W.nilai() * 1000); }
  };
  const namaTimer = j => j === "sw" ? "Stopwatch" : j[0] === "f" ? t("Fokus ", "Focus ") + j.slice(1) : j + t(" menit", " min");

  // Files
  const FOTO = { n: ["Danau pagi.jpg", "Lake morning.jpg"], d: ["Dari laptop · 2,8 MB · 17.52", "From the laptop · 2.8 MB · 17:52"], g: "danau" };
  let RAK = [
    { n: ["Poster acara.jpg", "Event poster.jpg"], d: ["File · 2,0 MB · 09.12", "File · 2.0 MB · 09:12"], g: "poster" },
    { n: ["Notulen rapat.pdf", "Meeting notes.pdf"], d: ["Dari laptop · 412 kB · 08.55", "From laptop · 412 kB · 08:55"], i: "berkas" },
    { n: ["Kode booking: TPI7K2", "Booking code: TPI7K2"], d: ["Teks · 08.31", "Text · 08:31"], i: "teks" }
  ];
  const kir = { ada: false, t0: 0, p: 0 };
  const mb = p => (2.8 * p).toFixed(1).replace(".", t(",", ".")) + t(" MB dari 2,8 MB", " MB of 2.8 MB");
  function mulaiKirim() {
    if (kir.ada) return;
    RAK = RAK.filter(r => r !== FOTO);
    Object.assign(kir, { ada: true, t0: performance.now() + (tenang.matches ? 0 : 420), p: 0 });
    terbang(); isiRak(); tombolAdegan();
    if (!tangan) tampil(diam());
    kabar(t("Mengirim Danau pagi.jpg ke HP.", "Sending Lake morning.jpg to the phone.")); jalan();
  }
  function majuKirim(n) {
    kir.p = clamp((n - kir.t0) / 2600, 0, 1);
    isiCincin("kirim", kir.p);
    const b = $("[data-prog]"), s = $("[data-mb]");
    if (b) b.style.transform = `scaleX(${kir.p})`;
    if (s) s.textContent = mb(kir.p);
    if (kir.p < 1) return;
    kir.ada = false; RAK = [FOTO, ...RAK]; St.pernah = 1; isiRak(); tombolAdegan();
    kabar(t("Danau pagi.jpg tersimpan di Rak.", "Lake morning.jpg is in the Shelf."));
    if (tangan && now.t === "tab") tampil(now); else buka({ t: "tab", i: 2 });
  }
  function batalKirim() { kir.ada = false; isiRak(); tombolAdegan(); if (now.t === "tab") tampil(now); hasil("silang", t("Dibatalkan", "Canceled")); kabar(t("Kiriman dibatalkan.", "Transfer canceled.")); }
  function terbang() {
    const g = $("#hp-foto img");
    if (tenang.matches || !g.animate) return;
    const a = g.getBoundingClientRect(), c = g.cloneNode(), k = isl.getBoundingClientRect();
    c.style.cssText = "position:absolute;left:0;top:0"; g.parentNode.append(c);
    const x = k.left - a.left - a.width / 2, y = k.top + 24 - a.top - a.height / 2;
    c.animate([{ transform: "none", opacity: 1 }, { transform: `translate(${x}px,${y}px) scale(.05)`, opacity: 1, offset: .92 }, { transform: `translate(${x}px,${y}px) scale(.03)`, opacity: 0 }], { duration: 620, easing: "cubic-bezier(.55,.05,.25,1)" }).onfinish = () => c.remove();
  }

  // Pages
  const TABS = [["rumah", "Beranda", "Home"], ["musik", "Musik", "Music"], ["rak", "Rak", "Shelf"], ["atur", "Kontrol", "Controls"], ["timer", "Timer", "Timer"], ["kopi", "Traktir", "Support"]], UJUNG = TABS.length - 1;
  const hals = $(".hp-hals", tab), bar = $(".hp-tabs", tab), C = { vol: 62, senter: false, dering: 0, layar: false };
  let hal = [], tbs = [], tanda = null, lw = [], kunciLayar = null;
  const DR = [["dering", "Dering", "Ring"], ["getar", "Getar", "Vibrate"], ["senyap", "Senyap", "Silent"]];
  const kepala = (i, a, b) => `<div class="hp-kepala">${ic(i, 16)}${a}<small>${b || ""}</small></div>`;
  const putarTb = (s, c) => `<button type="button" class="hp-bt${c || ""}" data-a="putar" data-putar="${s}"></button>`;
  function bangunHal() {
    hals.innerHTML = [
      `<div class="hp-sapa"><span><small data-sapa></small><b data-jam></b></span><small data-hari></small></div>
       <a class="hp-lagu hp-ig" href="https://www.instagram.com/tepi.app/" draggable="false" aria-label="${t("Instagram, @tepi.app: Check out the new Update! Buka profilnya", "Instagram, @tepi.app: Check out the new Update! Open the profile")}"><span class="hp-avatar"><img src="assets/img/tepi-256.png" width="40" height="40" alt="" draggable="false"><i>${ic("ig", 12)}</i></span><span><b>@tepi.app<small>Instagram · ${t("baru", "now")}</small></b><small>Check out the new Update! 👀</small></span></a>
       <div class="hp-lagu"><span class="hp-sampul" data-sampul style="width:40px;height:40px;border-radius:10px"></span><span><b data-judul></b><small data-artis></small></span><span class="hp-putar">${cincin(38, 2.6, "lagu")}${putarTb(16)}</span></div>
       <div class="hp-tombol">${tb("fokus25", t("Fokus 25", "Focus 25"), "timer", 1)}${tb("menu-bahan", t("Bahan island", "Material"), "tetes")}</div>`,
      `<div class="hp-pemutar"><span class="hp-sampul" data-sampul style="width:50px;height:50px;border-radius:12px"></span><span><b data-judul></b><small data-artis></small></span></div>
       <div class="hp-geser"><u><i data-garis></i></u><input type="range" min="0" max="200" step="1" data-geser aria-label="${t("Posisi lagu", "Song position")}"><em data-titik></em></div>
       <div class="hp-waktu"><span data-kini></span><span data-total></span></div>
       <div class="hp-kendali"><button type="button" class="hp-bt" data-a="mundur" aria-label="${t("Lagu sebelumnya", "Previous song")}">${ic("mundur", 22)}</button>${putarTb(28)}<button type="button" class="hp-bt" data-a="maju" aria-label="${t("Lagu berikutnya", "Next song")}">${ic("maju", 22)}</button></div>
       <div class="hp-duabaris"><div data-l1></div><div data-l2></div></div>`,
      `${kepala("rak", t("Rak", "Shelf"), t("Laptop tersambung", "Laptop connected"))}<div data-rak></div>`,
      `${kepala("atur", t("Kontrol cepat", "Quick controls"))}<div class="hp-vol"><i data-vi></i>${ic("suara")}<b>Volume</b><span data-vt></span><input type="range" min="0" max="100" data-vol aria-label="Volume"></div>
       <div class="hp-ubin"><button type="button" class="hp-tb" data-a="senter"></button><button type="button" class="hp-tb" data-a="dering"></button><button type="button" class="hp-tb" data-a="tahan"></button><button type="button" class="hp-tb" data-a="kunci">${ic("gembok")}${t("Kunci", "Lock")}</button></div>`,
      `${kepala("timer", "Timer", "<span data-jenis></span>")}<div data-timer></div>`,
      `${kepala("kopi", t("Traktir Tepi kopi", "Buy Tepi a coffee"), "QRIS")}<div class="hp-qris"><a href="assets/img/qris-revaldo.jpeg" aria-label="${t("Buka QRIS ukuran penuh", "Open the full-size QRIS")}"><img src="assets/img/qris-kode.png" width="462" height="462" alt="${t("Kode QRIS atas nama Revaldo", "QRIS code for Revaldo")}"></a>
       <div><b>Revaldo</b><small>${t("Bisa dari semua bank dan e‑wallet.", "Works with Indonesian banks and e‑wallets.")}</small><a class="hp-tb kuat" href="assets/img/qris-revaldo.jpeg" download="QRIS-Revaldo.jpeg">${t("Simpan QRIS", "Save QRIS")}</a></div></div>`
    ].map((h, i) => `<div class="hp-hal" role="tabpanel" id="hp-h${i}" aria-labelledby="hp-t${i}">${h}</div>`).join("");
    bar.setAttribute("aria-label", t("Tab island", "Island tabs"));
    bar.innerHTML = "<i></i>" + TABS.map((b, i) => `<button type="button" role="tab" id="hp-t${i}" aria-controls="hp-h${i}" data-tab="${i}" aria-label="${t(b[1], b[2])}">${ic(b[0])}<span>${t(b[1], b[2])}</span></button>`).join("");
    hal = $$(".hp-hal", hals); tanda = $("i", bar);
    tbs = $$("button", bar).map(b => ({ b, i: $("svg", b), s: $("span", b) }));
    isiRak(); isiTimer(true); ubin();
  }
  const tinggiHal = i => Math.min(hal[i].scrollHeight, hal[i].offsetHeight || 1e4);
  function pilihTab(i, v) {
    aktif = i; if (now.t === "tab") now.i = i;
    G.x.to = i; G.x.k = 420; G.x.c = 41; if (v !== undefined) G.x.s = v;
    if (tenang.matches) { G.x.v = i; G.x.s = 0; }
    tbs.forEach((e, k) => { e.b.setAttribute("aria-selected", k === i); e.b.tabIndex = k === i ? 0 : -1; });
    hal.forEach((h, k) => { h.inert = k !== i; });
    jalan();
  }
  const keHal = (i, v) => { pilihTab(i, v); segar(); arah(ukuran(now), false); tutupJam(); };
  // Tab bar waits while opening
  let barB = 0;
  function lukisTab() {
    const p = G.x.v, a = clamp(Math.floor(p), 0, UJUNG), z = Math.min(UJUNG, a + 1), f = clamp(p - a, 0, 1), dalam = pw - 16;
    hal.forEach((h, i) => { const o = i - p, d = Math.abs(o); h.style.visibility = d < 1 ? "inherit" : "hidden"; h.style.transform = tenang.matches ? "" : `translateX(${o * pw}px)`; h.style.opacity = clamp(1 - d * 1.35, 0, 1); });
    if (barB && now.t === "tab" && G.b.v > barB - 1) barB = 0;
    bar.style.transform = `translateY(${(barB || G.b.v) - SB - 56}px)`;
    const w1 = i => lw[i] + 48, dasar = lerp((dalam - w1(a)) / UJUNG, (dalam - w1(z)) / UJUNG, f);
    let x = 0; const xs = [];
    tbs.forEach((e, i) => {
      const q = clamp(1 - Math.abs(i - p), 0, 1), w = lerp(dasar, w1(i), q);
      xs.push(x); e.b.style.transform = `translateX(${x}px)`;
      if (p === i || q === 0) e.b.style.width = w + "px";
      e.i.style.transform = `translateX(${lerp(w / 2 - 9, 12, q)}px)`; e.s.style.transform = "translateX(36px)"; e.s.style.opacity = clamp(q * 3 - 2, 0, 1);
      x += w;
    });
    const l = lerp(xs[a], xs[z], f), w = lerp(w1(a), w1(z), f);
    tanda.style.clipPath = `inset(0 ${dalam - l - w}px 0 ${l}px round 12px)`;
  }
  function isiRak() {
    const w = $("[data-rak]", hals); if (!w) return;
    const petak = r => `<span class="hp-petak"${r.g ? ` style="background-image:${gambar(r.g)}"` : ""}>${r.i ? ic(r.i) : ""}</span>`;
    w.innerHTML = (kir.ada ? `<div class="hp-item"><span class="hp-petak">${ic("turun")}</span><span><b>${t(...FOTO.n)}</b><small data-mb>${mb(kir.p)}</small></span><button type="button" class="hp-bt isi" data-a="batal" aria-label="${t("Batalkan kiriman", "Cancel the transfer")}">${ic("silang", 16)}</button><span class="hp-prog"><i data-prog></i></span></div>` : "") +
      RAK.slice(0, kir.ada ? 2 : 3).map((r, i) => `<div class="hp-item">${petak(r)}<span><b>${t(...r.n)}</b><small>${r.s ? t("Terkirim ke laptop", "Sent to the laptop") : t(...r.d)}</small></span><button type="button" class="hp-bt isi" data-a="kelaptop${i}"${r.s ? " aria-disabled=\"true\"" : ""} aria-label="${t("Kirim ke laptop: ", "Send to the laptop: ") + t(...r.n)}">${ic(r.s ? "cek" : "kirim", 16)}</button><span class="hp-prog" hidden><i></i></span></div>`).join("");
  }
  function keLaptop(i, el) {
    const r = RAK[i]; if (!r || r.s || r.j) return;
    r.j = 1; const p = el.closest(".hp-item").querySelector(".hp-prog"), b = p.firstElementChild;
    p.hidden = false;
    const usai = () => { r.j = 0; r.s = 1; const f = D.activeElement === el; isiRak(); if (f) { const q = $(`[data-a="kelaptop${RAK.indexOf(r)}"]`, hals); if (q) q.focus(); } kabar(t(r.n[0] + " terkirim ke laptop.", r.n[1] + " sent to the laptop.")); };
    if (!b.animate) return usai();
    b.animate([{ transform: "scaleX(0)" }, { transform: "scaleX(1)" }], { duration: 1300, easing: "cubic-bezier(.4,.1,.4,1)", fill: "forwards" }).onfinish = usai;
  }
  let bentukTimer = null;
  function isiTimer(paksa) {
    const w = $("[data-timer]", hals), k = W.jenis + W.lari + en;
    if (!w || (k === bentukTimer && !paksa)) return;
    bentukTimer = k;
    const f = w.contains(D.activeElement);
    w.innerHTML = W.jenis
      ? `<div class="hp-jalan"><div>${cincin(96, 5, "timer")}<span data-waktu></span></div><div><b>${namaTimer(W.jenis)}</b><div class="hp-tombol">${tb("tjeda", W.lari ? t("Jeda", "Pause") : t("Lanjut", "Resume"), "", 1)}${W.lama ? tb("tambah1", t("+1 menit", "+1 min")) : ""}${tb("thenti", t("Berhenti", "Stop"))}</div></div></div>`
      : `<div class="hp-pilih">${["f25", "f50", "sw", "5", "10", "15"].map((j, i) => tb("w-" + j, namaTimer(j), "", !i)).join("")}</div>`;
    if (f) { const b = $("button", w); if (b) b.focus(); }
  }
  function ubin() {
    const s = (a, i, x, y) => { const b = $(`.hp-ubin [data-a="${a}"]`, hals); b.innerHTML = ic(i) + `<span>${x}</span>`; if (y !== undefined) b.setAttribute("aria-pressed", y); };
    s("senter", "senter", C.senter ? t("Senter nyala", "Light on") : t("Senter", "Flashlight"), C.senter);
    s("dering", DR[C.dering][0], t(DR[C.dering][1], DR[C.dering][2]));
    s("tahan", "layar", C.layar ? t("Layar ditahan", "Staying on") : t("Tahan layar", "Stay awake"), C.layar);
    const i = $("[data-vol]", hals); i.value = C.vol; $("[data-vi]", hals).style.transform = `scaleX(${C.vol / 100})`; $("[data-vt]", hals).textContent = C.vol + "%";
  }
  function tahanLayar() {
    C.layar = !C.layar; ubin();
    if (!C.layar) { if (kunciLayar) kunciLayar.release().catch(() => { }); kunciLayar = null; }
    else if (navigator.wakeLock) navigator.wakeLock.request("screen").then(k => { kunciLayar = k; }).catch(() => { });
  }

  // Refresh and the one clock
  const TGL = { h: [["Minggu", "Sunday"], ["Senin", "Monday"], ["Selasa", "Tuesday"], ["Rabu", "Wednesday"], ["Kamis", "Thursday"], ["Jumat", "Friday"], ["Sabtu", "Saturday"]], b: [["Januari", "January"], ["Februari", "February"], ["Maret", "March"], ["April", "April"], ["Mei", "May"], ["Juni", "June"], ["Juli", "July"], ["Agustus", "August"], ["September", "September"], ["Oktober", "October"], ["November", "November"], ["Desember", "December"]] };
  const tanggal = () => { const d = new Date(); return `${t(...TGL.h[d.getDay()])}, ${d.getDate()} ${t(...TGL.b[d.getMonth()])}`; };
  const jamTeks = m => String(Math.floor(m / 60)).padStart(2, "0") + t(".", ":") + String(Math.floor(m % 60)).padStart(2, "0");
  const teks = (s, v) => $$(s).forEach(e => { if (e.textContent !== v) e.textContent = v; });
  function gulung(w, s) {
    if (!w || w.dataset.s === s) return;
    const a = w.lastElementChild; w.dataset.s = s;
    const b = D.createElement("span"); b.textContent = s; w.append(b);
    if (!a) return;
    if (!b.animate) return a.remove();
    const y = tenang.matches ? 0 : 6;
    a.animate([{ opacity: 1, transform: "none" }, { opacity: 0, transform: `translateY(${-y}px)` }], { duration: 170, fill: "forwards" }).onfinish = () => a.remove();
    b.animate([{ opacity: 0, transform: `translateY(${y}px)` }, { opacity: 1, transform: "none" }], { duration: 230, delay: 130, easing: "ease-out", fill: "backwards" });
  }
  const segarHal = () => { isiTimer(); segar(true); };
  function segar(isi) {
    const p = posisi(), l = lagu(), i = larik(p), s = l.l[i][1], s2 = (l.l[i + 1] || ["", ""])[1];
    if (p >= l.d) return ganti(1);
    gulung(baris, s); gulung($("[data-l1]"), s); gulung($("[data-l2]"), s2); geserLirik(i);
    if (now.t === "tab" || isi === true) {
      teks("[data-judul]", l.j); teks("[data-artis]", l.a); teks("[data-kini]", mmss(p)); teks("[data-total]", mmss(l.d));
      $$("[data-sampul]").forEach(e => { e.style.backgroundImage = gambar("lagu-" + (M.i + 1)); });
      const g = $("[data-geser]"); g.max = l.d; if (!g.matches(":active")) g.value = p;
      g.setAttribute("aria-valuetext", mmss(p));
      $("[data-garis]").style.transform = `scaleX(${p / l.d})`; $("[data-titik]").style.transform = `translateX(${p / l.d * (pw - 32)}px)`;
      isiCincin("lagu", p / l.d);
      $$("[data-putar]").forEach(e => { const k = M.main ? "jeda" : "play"; if (e.dataset.k !== k) { e.dataset.k = k; e.innerHTML = ic(k, +e.dataset.putar); } e.setAttribute("aria-label", M.main ? t("Jeda lagu", "Pause the song") : t("Putar lagu", "Play the song")); });
      const m = menit, j = Math.floor(m / 60);
      teks("[data-sapa]", j < 11 ? t("Selamat pagi", "Good morning") : j < 15 ? t("Selamat siang", "Good afternoon") : j < 18 ? t("Selamat sore", "Good evening") : t("Selamat malam", "Good night"));
      teks("[data-jam]", jamTeks(m)); teks("[data-hari]", tanggal());
      teks("[data-jenis]", W.jenis && !W.lari ? t("dijeda", "paused") : "");
      isiTimer();
    }
    if (W.jenis) { teks("[data-waktu]", W.teks()); isiCincin("timer", W.lama ? W.nilai() / W.lama : W.nilai() % 60 / 60); }
    jadwal();
  }
  let jt = 0;
  function jadwal() {
    clearTimeout(jt);
    if (D.hidden) return;
    let n = 1e9; const p = posisi(), l = lagu().l, i = larik(p), h = now.t === "tab" ? aktif : -1;
    if (M.main && (now.baris || h === 1 || adegan() === "kunci")) n = Math.min(n, ((l[i + 1] || [lagu().d])[0] - p) * 1000);
    if (M.main && (h === 0 || h === 1)) n = Math.min(n, (1 - p % 1) * 1000);
    if (W.lari && (h === 4 || (now.t === "ringkas" && now.key === "timer"))) { const s = W.lewat(); n = Math.min(n, (1 - s % 1) * 1000); }
    if (n < 1e9) jt = setTimeout(() => segar(), Math.max(40, n + 12));
  }

  // The day
  const ADE = ["awal", "pesan", "rute", "agen", "fokus", "kirim", "lagu", "kunci", "bahan"], JAM = [390, 500, 521, 545, 570, 1072, 1182, 1307, 1350];
  const LATAR = [0, 1, 2, 1, 1, 3, 4, 5, 3], TERANG = [0, 1, 1, 1, 1, 0, 0, 0, 0], N = ADE.length;
  const hari = $("#hp-hari"), panggung = $(".hp-panggung"), lembar = $("#hp-lembar"), mo = $$(".hp-mo"), walls = $$(".hp-w"), jam = $(".hp-jam"), jamT = $$("text", jam);
  const bars = [$(".hp-bar")]; bars.push(bars[0].cloneNode(true)); bars[1].classList.add("gelap"); bars[0].after(bars[1]);
  const jamK = $$(".hp-jamkecil"), daya = $$(".hp-daya"), rute = $("#hp-rute"), mobil = $("#hp-mobil"), unduh = $(".hp-unduh"), saklar = $("#hp-bhs");
  let idx = -1, luar = false, alir = false, step = 700, H = 700, vw = 0, menit = 390, J = { x: 24, y: 0, u: 100, h: 0, w: 0, ky: 0 }, geserInk = {}, tg = 0;
  const adegan = () => luar ? "luar" : ADE[Math.max(0, idx)];
  mo.forEach((m, i) => m.classList.add(TERANG[i] ? "hp-siang" : "hp-gelap"));
  const halus = p => p * p * (3 - 2 * p);
  const kanvas = D.createElement("canvas").getContext("2d");

  function tata() {
    const q0 = idx < 0 || luar ? -1 : (V.scrollY - hari.offsetTop) / step;
    hari.classList.remove("hp-alir");
    vw = R.clientWidth; H = panggung.clientHeight;
    const lebar = vw >= 640, pendek = lebar && H <= 500, cs = getComputedStyle(R), px = k => parseFloat(cs.getPropertyValue(k)) || 0;
    R.classList.toggle("hp-pendek", pendek);
    const m = mo[1].offsetLeft, mk = $(".hp-bar").offsetLeft + parseFloat(getComputedStyle(bars[0]).paddingLeft), sab = px("--sab"), sat = px("--sat");
    pw = Math.min(vw - 32, lebar && !pendek ? 420 : 380);
    isl.style.setProperty("--pw", pw + "px"); isl.style.setProperty("--maks", Math.max(200, V.innerHeight - SB - 14 - sat) + "px");
    mo.forEach(e => { e.style.setProperty("--tinggi", "auto"); });
    const blok = Math.max(...mo.slice(1, 8).map(e => e.offsetHeight)), dasar = (lebar ? (pendek ? 18 : 32) : IOS ? 26 : 80) + sab, tbl = IOS || !lebar ? 0 : pendek ? 60 : 78, y0 = H - dasar - blok;
    hari.style.setProperty("--bawah", dasar - sab + "px");
    // Shading follows the text height
    const tirai = (k, v) => walls[0].parentNode.style.setProperty(k, v + "px"), hb = mo[8].offsetHeight + dasar;
    tirai("--t0", mo[0].offsetHeight + (lebar ? dasar : 24 + sab)); tirai("--t4", blok + dasar); tirai("--t3", Math.max(blok + dasar, hb));
    alir = y0 < SB + (lebar ? 10 : 46) || mo[0].offsetHeight > H - (lebar ? dasar : 24) - 84 || mo[8].offsetHeight > H - SB - 90;
    hari.classList.toggle("hp-alir", alir); R.classList.toggle("hp-besar", alir);
    mo.forEach((e, i) => { if (i && i < 8) { e.style.setProperty("--atas", y0 + "px"); e.style.setProperty("--tinggi", blok + "px"); } });
    // Clock spans the text width exactly
    kanvas.font = `300 200px ${getComputedStyle(jam).fontFamily}`;
    const u = kanvas.measureText("08.20"), ink = (u.actualBoundingBoxRight + u.actualBoundingBoxLeft) / 200, hh = u.actualBoundingBoxAscent / 200;
    geserInk = {}; for (const c of "012") geserInk[c] = kanvas.measureText(c).actualBoundingBoxLeft / 200;
    const kol = lebar ? (m - mk) - 48 : vw - 2 * mk;
    J.u = Math.min(kol / ink, (lebar ? .27 : .15) * H / hh); J.h = J.u * hh; J.x = mk; J.w = J.u * ink;
    J.y = lebar ? H - dasar - tbl : y0 - 22; J.ky = SB + (lebar && !pendek ? 82 : 74) + J.h;
    jam.style.fontSize = J.u + "px";
    // Scene objects live in stage coordinates
    const kc = $("#hp-kunci"), ft = $("#hp-foto"), pindah = `translate(${mk - m}px,${-y0}px)`;
    kc.style.transform = pindah; kc.style.width = kol + "px";
    $("#hp-tanggal").style.transform = `translateY(${J.ky - J.h - 33}px)`;
    Kz.atas = J.ky + (pendek ? 14 : 24); Kz.bawah = lebar ? H - dasar - tbl + 6 : y0 - 20; Kz.w = kol;
    const fw = kol, fh = Math.min(J.y - J.h - 26 - (SB + 26), fw * .75);
    ft.style.transform = `translate(${mk - m}px,${SB + 26 - y0}px)`; ft.style.setProperty("--fw", (pendek ? Math.min(fw, Math.max(fh * 1.7, 240)) : fw) + "px"); ft.style.setProperty("--fh", fh + "px"); ft.hidden = fh < 60;
    step = H * .94;
    hari.style.height = alir ? "" : step * (N - 1) + H + "px";
    rute.style.strokeDasharray = rute.getTotalLength();
    const sk = Math.max(vw / 1400, V.innerHeight / 1000), yv = y => ((y - V.innerHeight / 2) / sk + 200) / Math.cos(.227);
    ruteA = clamp(700 - yv(J.y - J.h - 44) - 14, 60, 760);
    lw = tbs.map(e => e.s.offsetWidth);
    ukurBaris(); bangunLirik();
    if (q0 > 0 && !alir) V.scrollTo(0, hari.offsetTop + q0 * step);
    tampil(tangan || !St.mulai ? now : diam()); G.x.v = G.x.to = aktif; for (const k in G) { G[k].v = G[k].to; G[k].s = 0; }
    gulir(); lukis();
  }

  function gulir() {
    tg = 0;
    const y = V.scrollY - hari.offsetTop, lt = lembar.getBoundingClientRect().top;
    let q = clamp(y / step, 0, N - 1), i;
    if (alir) { i = 0; mo.forEach((e, k) => { if (e.getBoundingClientRect().top < H * .5) i = k; }); q = i; } else i = Math.round(q);
    const a = Math.min(N - 1, Math.floor(q)), z = Math.min(N - 1, a + 1), m = halus(clamp((q - a - .3) / .4, 0, 1));
    const wa = LATAR[a], wz = LATAR[z];
    walls.forEach((w, k) => {
      let o = 0;
      if (wa === wz) o = k === wa ? 1 : 0;
      else if (k === wa) o = wa < wz ? (m < 1 ? 1 : 0) : 1 - m;
      else if (k === wz) o = wa < wz ? m : m > 0 ? 1 : 0;
      if (lt < 0) o = 0;
      w.classList.toggle("on", o > 0); w.style.opacity = o;
      if (LATAR.some((l, n) => l === k && Math.abs(n - q) < 1.6)) w.classList.add("ada");
    });
    const tinta = alir ? 0 : lerp(TERANG[a], TERANG[z], m), keluar = alir ? i > 0 : lt < 60;
    bars[0].style.opacity = keluar ? 1 : 1 - tinta; bars[1].style.opacity = keluar ? 0 : tinta;
    menit = tenang.matches ? JAM[i] : lerp(JAM[a], JAM[z], m);
    const js = jamTeks(menit); jamK.forEach(e => { if (e.textContent !== js) e.textContent = js; });
    daya.forEach(e => { e.style.transform = `scaleX(${lerp(.96, .38, (menit - 390) / 960)})`; });
    if (!alir) {
      mo.forEach((e, k) => { const f = q - k, d = Math.abs(f); e.style.opacity = clamp((.44 - d) / .14, 0, 1); e.style.transform = tenang.matches || d > .5 ? "" : `translateY(${Math.round(-f * 260) / 10}px)`; e.classList.toggle("on", k === i); });
      // Clock rises to the lock screen
      const naik = a >= 7 ? 1 : a === 6 ? m : 0, muncul = q < 1 ? halus(clamp((q - .42) / .3, 0, 1)) : q > 7 ? 1 - halus(clamp((q - 7.3) / .2, 0, 1)) : 1;
      jam.style.transform = `translate(${J.x + geserInk[js[0]] * J.u}px,${lerp(J.y, J.ky, naik)}px)`; jam.style.opacity = muncul;
      jamT.forEach((e, k) => { if (e.textContent !== js) e.textContent = js; e.style.opacity = k ? tinta : 1 - tinta; });
      if (wa === 2 || wz === 2) jalanRute(clamp((q - 1.6) / .85, 0, 1));
    }
    R.classList.toggle("hp-diluar", keluar); R.classList.toggle("hp-terang", !keluar && tinta > .5);
    unduh.classList.toggle("on", !IOS && (alir ? mo[0].getBoundingClientRect().bottom < 120 : q > .42));
    unduh.inert = !unduh.classList.contains("on");
    saklar.classList.toggle("on", alir ? i === 0 : q < .42); saklar.inert = !saklar.classList.contains("on");
    const l2 = lt < H * .4;
    if (i !== idx || l2 !== luar) masuk(i, l2);
    if (now.t === "tab" && aktif === 0) teks("[data-jam]", js);
  }
  let ruteP = 0, ruteA = 430, ruteZ = 780;
  const jarak = () => Math.max(10, Math.round((200 - 185 * ruteP) / 10) * 10);
  function jalanRute(p) {
    ruteP = p; teks("[data-jarak]", jarak() + " m");
    const s = lerp(ruteA, ruteZ, p), o = rute.getPointAtLength(s);
    mobil.setAttribute("transform", `translate(${o.x} ${o.y})`); rute.style.strokeDashoffset = -s;
  }
  function masuk(i, l) {
    const lama = adegan(); idx = i; luar = l; const a = adegan();
    if (a === lama && St.mulai) return;
    St.mulai = 1;
    if (!tangan) { St.pesan = "pesan"; St.agen = 1; St.rute = 1; St.bahan = 1; }
    if (lama === "fokus" && W.auto) W.henti();
    if (a === "fokus" && !W.jenis) W.mulai("f25", 25, true);
    const bunyi = /lagu|kunci|bahan/.test(a);
    if (!tangan || bunyi) putar(bunyi && !M.henti);
    if (a !== "awal" && !isl.classList.contains("hp-sembunyi")) petunjuk(false);
    if (a === "awal" && !St.tap && !isl.classList.contains("hp-sembunyi")) petunjuk(true);
    if (a === "kunci") susunKunci();
    if (!tangan && !kir.ada) { clearTimeout(kt); kilatan = null; }
    if (!tangan) tampil(diam()); else tutupJam();
    tombolAdegan();
  }
  const tulis = mo.map((e, i) => $$(i ? ":scope>h2,:scope>p,:scope>.hp-ctl" : ":scope>h1,:scope>div", e)), potret = $("#hp-foto"), tgl = $("#hp-tanggal");
  // Half covered parts step back
  function tutupJam() {
    const b = !alir && !luar && besar(now) ? ukuran(now).b + 10 : 0, kiri = vw / 2 - pw / 2 - 10, kanan = vw - kiri, a = adegan(), kunci = a === "kunci";
    const tutup = (e, y, x, w, kena) => e.classList.toggle("tutup", kena && b > y && x < kanan && x + w > kiri);
    tgl.classList.toggle("tutup", tutup(jam, (kunci ? J.ky : J.y) - J.h, J.x, J.w, true) && kunci);
    tulis.forEach((l, i) => l.forEach(h => tutup(h, mo[i].offsetTop + (h.matches(".hp-ctl") ? h.firstElementChild : h).offsetTop, mo[i].offsetLeft + h.offsetLeft, h.offsetWidth, i === idx)));
    tutup(saklar, saklar.offsetTop, saklar.offsetLeft, saklar.offsetWidth, a === "awal");
    tutup(potret, SB + 26, J.x, potret.offsetWidth, a === "kirim"); tutup(lir, Kz.y, J.x, Kz.w, kunci);
    Array.from(kk.children).forEach((e, i) => tutup(e, Kz.atas + i * (TK + SELA), J.x, Kz.w, kunci));
  }
  const muatPanel = () => alir || mo[8].offsetTop > SB + tinggiHal(1) + 68 + 12;
  function tombolAdegan() {
    const s = (a, x) => { const b = $(`[data-a="${a}"]`); if (x !== undefined && b.textContent !== x) b.textContent = x; return b; };
    s("ulangpesan").classList.toggle("tunda", adegan() !== "pesan" || !!St.pesan);
    s("ulangagen").classList.toggle("tunda", adegan() !== "agen" || !!St.agen);
    s("kartu-rute", St.rute ? t("Buka kartu rute", "Open the route card") : t("Mulai lagi rutenya", "Start the route again"));
    s("kirim", kir.ada ? t("Mengirim", "Sending") : St.pernah ? t("Kirim lagi", "Send it again") : t("Kirim ke HP", "Send to the phone")).setAttribute("aria-disabled", kir.ada);
  }
  const keAdegan = k => { const i = ADE.indexOf(k); V.scrollTo({ top: alir ? mo[i].getBoundingClientRect().top + V.scrollY : hari.offsetTop + i * step, behavior: tenang.matches ? "auto" : "smooth" }); };

  // Lock screen
  const Kz = { atas: 0, bawah: 0, w: 300, n: 0, lh: 30 }, lir = $("#hp-lirik"), kk = $("#hp-kartu2");
  let larikKunci = 3, lebarBaris = 230, lp = [];
  const NOTIF = [["chat", "Rani", "Sampai ketemu besok.", "Rani", "See you tomorrow."], ["kalender", "Rapat panitia", "Besok 08.00, ruang serbaguna", "Committee meeting", "Tomorrow 08:00, main hall"], ["chat", "Dimas", "Fotonya bagus, aku simpan ya.", "Dimas", "Great photo, I'm keeping it."], ["dering", "Alarm", "Besok 05.30", "Alarm", "Tomorrow 05:30"], ["chat", "Rani", "Jangan lupa bawa kamera.", "Rani", "Don't forget the camera."], ["berkas", "Download selesai", "Notulen rapat.pdf", "Download finished", "Meeting notes.pdf"], ["chat", "Ibu", "Besok pulang jam berapa?", "Mom", "What time are you home tomorrow?"], ["kalender", "Kereta ke Bandung", "Sabtu 07.15, gerbong 3", "Train to Bandung", "Saturday 07:15, car 3"]];
  function ukurBaris() {
    const e = D.createElement("span"); e.style.cssText = "position:absolute;left:0;width:auto;visibility:hidden"; baris.append(e);
    lebarBaris = 0; lagu().l.forEach(l => { e.textContent = l[1]; lebarBaris = Math.max(lebarBaris, e.offsetWidth); });
    e.remove(); lebarBaris = Math.min(vw - 32, lebarBaris + 40);
  }
  function bangunLirik() {
    lir.innerHTML = lagu().l.map(l => `<p>${l[1]}</p>`).join(""); lp = $$("p", lir);
    lir.style.fontSize = "20px"; const w = Math.max(...lp.map(p => p.offsetWidth)) / 20;
    const f = clamp(Kz.w / w, 15, 38); lir.style.fontSize = f + "px"; Kz.lh = f * 1.5; lir.style.lineHeight = Kz.lh + "px";
    susunKunci(true); geserLirik(larik(posisi()), true);
  }
  // Taller screens get taller cards
  let TK = 62;
  const SELA = 8, maksNotif = () => clamp(Math.floor((Kz.bawah - Kz.atas + 14 + SELA) / (TK + SELA) + .01), 1, NOTIF.length);
  function susunKunci(diamSaja) {
    TK = clamp((Kz.bawah - Kz.atas + 14 + SELA) / NOTIF.length - SELA, 62, 120); kk.style.setProperty("--tk", TK + "px");
    Kz.n = Math.min(Kz.n, maksNotif());
    while (kk.children.length < Kz.n) { const n = NOTIF[kk.children.length], e = D.createElement("div"); e.innerHTML = `<span>${ic(n[0], 20)}</span><span><b>${t(n[1], n[3])}</b><small>${t(n[2], n[4])}</small></span><span>${t("baru", "now")}</span>`; e.style.transform = `translateY(${Kz.atas + kk.children.length * (TK + SELA) - 18}px)`; kk.append(e); void e.offsetWidth; }
    Array.from(kk.children).forEach((e, i) => { const y = i < Kz.n; e.classList.toggle("on", y); e.style.transform = `translateY(${Kz.atas + i * (TK + SELA) - (y ? 0 : 18)}px)`; if (!y) setTimeout(() => { if (i >= Kz.n) e.remove(); }, 260); });
    const dari = Kz.atas + Kz.n * (TK + SELA), ruang = Kz.bawah - dari + (Kz.n ? 0 : 8), b = larikKunci;
    larikKunci = ruang >= Kz.lh * 3 ? 3 : ruang >= Kz.lh * 1.05 ? 1 : 0;
    Kz.y = larikKunci ? dari + (ruang - Kz.lh * larikKunci) / 2 : Kz.bawah - Kz.lh;
    lir.style.transform = `translateY(${Kz.y + (larikKunci === 3 ? Kz.lh : 0)}px)`;
    geserLirik(larik(posisi()), true); tutupJam();
    $('[data-a="tambah"]').setAttribute("aria-disabled", Kz.n >= maksNotif()); $('[data-a="hapus"]').setAttribute("aria-disabled", !Kz.n);
    if (!diamSaja && b !== larikKunci && adegan() === "kunci" && !tangan) tampil(diam());
  }
  let li = -1;
  function geserLirik(i, paksa) {
    if (i === li && !paksa) return; li = i;
    lp.forEach((p, k) => { const d = k - i; if (Math.abs(d) > 2 && p.style.opacity === "0") return; p.style.opacity = larikKunci && d === 0 ? 1 : larikKunci === 3 && Math.abs(d) === 1 ? .68 : 0; p.style.transform = `translateY(${clamp(d, -2, 2) * Kz.lh}px)`; });
  }

  // Actions
  const A = {
    balas() { St.pesan = "balas"; buka({ t: "kartu", key: "balas" }); fokusKartu(); },
    dibaca() { St.pesan = ""; tangan = false; hasil("cek", t("Dibaca", "Read")); kabar(t("Pesan Rani ditandai dibaca.", "Rani's message is marked as read.")); tombolAdegan(); },
    ulangpesan() { St.pesan = "pesan"; buka({ t: "kartu", key: "pesan" }); tombolAdegan(); },
    "kartu-rute"() { if (now.key === "rute" && now.t === "kartu") return tutup(); const b = St.rute; St.rute = 1; tombolAdegan(); if (b) buka({ t: "kartu", key: "rute" }); else tampil(diam()); },
    akhiri() { St.rute = 0; tangan = false; hasil("cek", t("Rute selesai", "Route ended")); kabar(t("Rute diakhiri.", "Route ended.")); tombolAdegan(); },
    tolak() { St.agen = 0; hasil("silang", t("Ditolak", "Denied")); kabar(t("npm run build ditolak.", "npm run build denied.")); tombolAdegan(); },
    izinkan() { St.agen = 0; hasil("cek", t("Diizinkan", "Allowed")); kabar(t("npm run build diizinkan.", "npm run build allowed.")); tombolAdegan(); },
    ulangagen() { St.agen = 1; buka({ t: "kartu", key: "agen" }); tombolAdegan(); },
    "buka-kontrol"() { buka({ t: "tab", i: 3 }); }, "buka-timer"() { buka({ t: "tab", i: 4 }); }, "buka-musik"() { buka({ t: "tab", i: 1 }); },
    kirim: mulaiKirim, batal: batalKirim,
    putar() { M.henti = M.main; putar(!M.main); }, maju() { ganti(1); }, mundur() { posisi() > 26 || M.i ? (M.i ? ganti(-1) : loncat(23.8)) : ganti(-1); },
    fokus25() { W.mulai("f25", 25); keHal(4); }, tjeda: W.jeda, tambah1: W.tambah, thenti() { W.henti(); arah(ukuran(now), false); },
    "menu-timer"() { buka({ t: "tab", i: 4 }); }, "menu-bahan"() { tangan = false; St.bahan = 1; tampil(diam()); keAdegan("bahan"); }, "menu-sembunyi"() { tangan = false; tampil({ t: "mata" }); sembunyi(true); pil.focus({ preventScroll: true }); kabar(t("Island disembunyikan.", "The island is hidden.")); },
    senter() { C.senter = !C.senter; ubin(); }, dering() { C.dering = (C.dering + 1) % 3; ubin(); kabar(t(DR[C.dering][1], DR[C.dering][2])); }, tahan: tahanLayar,
    kunci() { tangan = false; keAdegan("kunci"); tampil(diam()); },
    tambah() { const m = maksNotif(); if (Kz.n >= m) return; Kz.n = Math.min(m, Kz.n + (m > 5 ? 2 : 1)); susunKunci(); kabar(larikKunci ? t("Notifikasi ditambah, liriknya bergeser.", "Notification added, the lyric moved.") : t("Fullscreen, liriknya pindah ke island.", "The screen is full, the lyric moved to the island.")); },
    hapus() { if (!Kz.n) return; Kz.n = 0; susunKunci(); kabar(t("Notifikasi dihapus.", "Notifications cleared.")); }
  };
  JAWAB.forEach((j, i) => { A["jawab" + i] = () => { St.pesan = ""; hasil("cek", t("Terkirim", "Sent")); kabar(t("Terkirim ke Rani: " + j[0], "Sent to Rani: " + j[1])); tombolAdegan(); }; });
  ["f25", "f50", "sw", "5", "10", "15"].forEach(j => { A["w-" + j] = () => { W.mulai(j, j === "sw" ? 0 : +j.replace("f", "")); arah(ukuran(now), false); }; });
  const fokusKartu = () => { if (kartu && papan) { const b = $("button", kartu.el); if (b) b.focus({ preventScroll: true }); } };
  let papan = false, usir = 0;
  D.addEventListener("keydown", () => { papan = true; }, true);
  D.addEventListener("pointerdown", () => { papan = false; }, true);

  hp.addEventListener("click", e => {
    if (performance.now() < usir) { e.preventDefault(); e.stopPropagation(); return; }
    const b = e.target.closest("[data-a]"), s = e.target.closest("[data-tab]");
    if (s) return keHal(+s.dataset.tab);
    if (b) {
      if (b.getAttribute("aria-disabled") === "true") return;
      const k = b.dataset.a, dalam = isl.contains(b), l = k.match(/^kelaptop(\d)$/);
      if (dalam) tangan = true;
      if (l) return keLaptop(+l[1], b);
      A[k](); if (dalam && papan && !inn.contains(D.activeElement) && !D.activeElement.closest(".hp-pil")) pil.focus({ preventScroll: true });
      return;
    }
    if (e.target.closest(".hp-pil")) return ketuk();
    if (besar(now) && !isl.contains(e.target) && !e.target.closest(".hp-ctl")) tutup();
  }, true);
  function ketuk() {
    St.tap = 1;
    if (isl.classList.contains("hp-sembunyi")) { muncul(); petunjuk(false); kabar(t("Island tampil lagi.", "The island is back.")); return tampil(diam()); }
    petunjuk(false);
    if (besar(now)) return tutup();
    buka(terbuka());
    if (papan) setTimeout(() => { const b = now.t === "tab" ? tbs[aktif].b : kartu && $("button", kartu.el); if (b) b.focus({ preventScroll: true }); }, 30);
  }
  D.addEventListener("keydown", e => {
    if (e.key === "Escape" && besar(now)) { e.preventDefault(); return tutup(); }
    if (now.t !== "tab" || !e.target.closest || !e.target.closest(".hp-pil,.hp-tabs")) return;
    const i = { ArrowRight: Math.min(UJUNG, aktif + 1), ArrowLeft: Math.max(0, aktif - 1), Home: 0, End: UJUNG }[e.key];
    if (i === undefined) return;
    e.preventDefault(); tangan = true; keHal(i); tbs[i].b.focus({ preventScroll: true });
  });
  hp.addEventListener("input", e => {
    if (e.target.matches("[data-vol]")) { C.vol = +e.target.value; ubin(); tangan = true; }
    if (e.target.matches("[data-geser]")) { tangan = true; loncat(+e.target.value); }
  });
  hp.addEventListener("change", e => {
    if (e.target.name === "hp-bhs") return pakaiBahasa(e.target.value === "en");
    if (e.target.name !== "hp-bahan" && e.target.name !== "hp-tema") return;
    isl.dataset[e.target.name.slice(3)] = e.target.value; St.bahan = 1;
    $("#hp-pekat").textContent = isl.dataset.tema === "terang" ? t("Putih", "White") : t("Hitam", "Black");
    if (!tangan) tampil(diam()); lukis();
  });

  // Fingers
  let g = null, tahan = 0;
  const batalTahan = () => { clearTimeout(tahan); tahan = 0; };
  isl.addEventListener("contextmenu", e => { e.preventDefault(); if (!g && !besar(now)) buka({ t: "kartu", key: "menu" }); });
  isl.addEventListener("pointerdown", e => {
    if (e.button || g || e.target.closest("input")) return;
    if (isl.classList.contains("hp-sembunyi")) return;
    g = { id: e.pointerId, x: e.clientX, y: e.clientY, vx: 0, vy: 0, lx: e.clientX, ly: e.clientY, lt: e.timeStamp, s: "", pil: !!e.target.closest(".hp-pil"), gulung: e.target.closest(".hp-hal,.hp-kartu") };
    if (g.pil) tahan = setTimeout(() => { tahan = 0; if (g && !g.s) { g.s = "tahan"; usir = performance.now() + 600; St.tap = 1; buka({ t: "kartu", key: "menu" }); } }, 430);
  });
  V.addEventListener("pointermove", e => {
    if (!g || e.pointerId !== g.id) return;
    const dx = e.clientX - g.x, dy = e.clientY - g.y, dt = Math.max(1, e.timeStamp - g.lt);
    g.vx = lerp(g.vx, (e.clientX - g.lx) / dt * 1000, .5); g.vy = lerp(g.vy, (e.clientY - g.ly) / dt * 1000, .5); g.lx = e.clientX; g.ly = e.clientY; g.lt = e.timeStamp;
    if (!g.s && Math.hypot(dx, dy) > 8) {
      batalTahan();
      const x = Math.abs(dx) > Math.abs(dy), b = besar(now);
      if (x && now.t === "tab") { g.s = "hal"; g.p0 = G.x.v; g.x = e.clientX; }
      else if (!x && !b && dy > 0) { g.s = "buka"; mulaiSeret(diam(), terbuka()); }
      else if (!x && b && dy < 0 && !(g.gulung && g.gulung.scrollHeight > g.gulung.clientHeight + 2)) { g.s = "tutup"; const v = now; const r = tujuTutup(); mulaiSeret(r, v); }
      else g.s = "diam";
      if (g.s !== "diam") try { isl.setPointerCapture(g.id); } catch (_) { }
      g.y = g.s === "hal" ? g.y : e.clientY;
    }
    if (g.s === "buka") seret(1 - Math.exp(-Math.max(0, e.clientY - g.y) / 140));
    if (g.s === "tutup") seret(Math.exp(-Math.max(0, g.y - e.clientY) / 140));
    if (g.s === "hal") {
      tangan = true;
      let p = g.p0 - (e.clientX - g.x) / pw;
      if (p < 0) p *= .25; if (p > UJUNG) p = UJUNG + (p - UJUNG) * .25;
      G.x.v = G.x.to = p; G.x.s = 0;
      const a = clamp(Math.floor(p), 0, UJUNG), z = Math.min(UJUNG, a + 1);
      G.b.v = G.b.to = lerp(ukuran({ t: "tab", i: a }).b, ukuran({ t: "tab", i: z }).b, clamp(p - a, 0, 1)); G.b.s = 0;
      hal.forEach((h, i) => { h.inert = false; }); lukis();
    }
  }, { passive: true });
  function lepas(e) {
    if (!g || e.pointerId !== g.id) return;
    const k = g; g = null; batalTahan();
    if (k.s && k.s !== "tahan") usir = performance.now() + 80;
    if (k.s === "buka") { const p = sr.p; akhirSeret(); if (e.type === "pointerup" && (p > .35 || k.vy > 600)) buka(sr.ke.v, Math.max(0, k.vy)); else tampil(diam(), Math.min(0, k.vy)); }
    if (k.s === "tutup") { const p = sr.p; akhirSeret(); if (e.type === "pointerup" && (p < .65 || k.vy < -600)) tutup(Math.min(0, k.vy)); else tampil(sr.ke.v); }
    if (k.s === "hal") {
      const d = G.x.v - k.p0; let i = Math.round(k.p0);
      if (e.type === "pointerup" && (Math.abs(d) > .3 || Math.abs(k.vx) > 500)) i = clamp(i + Math.sign(Math.abs(k.vx) > 500 ? -k.vx : d), 0, UJUNG);
      keHal(i, -k.vx / pw);
    }
  }
  V.addEventListener("pointerup", lepas); V.addEventListener("pointercancel", lepas);

  // Panel follows the finger between two states
  const sr = { p: 0, ke: null, dari: null };
  const tujuTutup = () => { const s = { ...St }; if (now.t === "kartu" && now.key === "agen") St.agen = 0; if (now.t === "kartu" && now.key !== "rute") St.pesan = ""; if (adegan() === "bahan") St.bahan = 0; const r = diam(); Object.assign(St, s); return r; };
  function mulaiSeret(a, b) {
    siapkan(a); siapkan(b); if (b.t === "tab") { lw = tbs.map(e => e.s.offsetWidth); aktif = b.i; G.x.v = G.x.to = b.i; }
    sr.dari = { v: a, g: ukuran(a), e: a.t === "mata" ? mata : ring.el }; sr.ke = { v: b, g: ukuran(b), e: b.t === "tab" ? tab : kartu.el };
    if (b.t === "tab") barB = sr.ke.g.b;
    if (now.t === "mata" && b.t !== "mata") petunjuk(false);
  }
  function seret(p) {
    sr.p = p;
    for (const k of ["n", "w", "b", "r"]) { G[k].v = G[k].to = lerp(sr.dari.g[k], sr.ke.g[k], p); G[k].s = 0; }
    const s = (e, o, k) => { e.style.cssText = `transition:none;visibility:visible;opacity:${o};transform:scale(${k || 1})`; };
    s(sr.dari.e, clamp(1 - p / .3, 0, 1)); s(sr.ke.e, clamp((p - .25) / .4, 0, 1), G.w.v / sr.ke.g.w); if (sr.dari.v.baris) s(baris, clamp(1 - p / .35, 0, 1));
    lukis();
  }
  function akhirSeret() { [sr.dari.e, sr.ke.e, baris].forEach(e => { void e.offsetWidth; e.style.cssText = ""; }); }

  // Language, links, late files
  let apkKB = 700;
  const tulisTeks = () => $$("[data-en]").forEach(e => { if (e._id === undefined) e._id = e.textContent; e.textContent = (en ? e.dataset.en : e._id).replace("700 KB", apkKB + " KB"); });
  function bahasa() {
    R.lang = en ? "en" : "id";
    tulisTeks();
    $$("[data-en-label]").forEach(e => { if (e._lb === undefined) e._lb = e.getAttribute("aria-label"); e.setAttribute("aria-label", en ? e.dataset.enLabel : e._lb); });
    $$("[data-en-alt]").forEach(e => { if (e._al === undefined) e._al = e.alt; e.alt = en ? e.dataset.enAlt : e._al; });
    $$(".hp-mo time").forEach((e, i) => { e.textContent = jamTeks(JAM[i + 1]); });
    $("#hp-pekat").textContent = isl.dataset.tema === "terang" ? t("Putih", "White") : t("Hitam", "Black");
    D.title = t("Tepi: dynamic island untuk Android dan Windows", "Tepi: a dynamic island for Android and Windows");
    D.querySelector('meta[name="description"]').content = t("Dynamic island di sekitar kamera depan, untuk HP, tablet, dan layar lipat Android, dan di tepi atas layar Windows. Gratis dan open source.", "A dynamic island around the front camera of Android phones, tablets, and foldables, and at the top edge of Windows. Free and open source.");
    const c = D.querySelector('link[rel="canonical"]'); if (c) c.href = "https://odlaver.github.io/tepi/" + (en ? "?lang=en" : "");
    $$(".js-win").forEach(a => { a.setAttribute("href", "?desktop" + (en ? "&lang=en" : "")); });
    const b = $("#hp-bahasa"); b.textContent = t("English", "Bahasa Indonesia"); b.lang = t("en", "id");
    $(`[name="hp-bhs"][value="${R.lang}"]`).checked = true;
    $("#hp-tanggal").textContent = tanggal();
    if (ring) { ring.el.remove(); ring = null; } if (kartu) { kartu.el.remove(); kartu = null; }
    kk.innerHTML = ""; bangunHal();
  }
  const pakaiBahasa = y => { en = y; S.lang = t("id", "en"); try { localStorage.setItem("tepi.desk", JSON.stringify(S)); } catch (e) { } bahasa(); now = diam(); tata(); tombolAdegan(); };
  $("#hp-bahasa").addEventListener("click", () => pakaiBahasa(!en));

  if (!IOS) fetch("https://api.github.com/repos/odlaver/tepi-android/releases?per_page=100", { headers: { Accept: "application/vnd.github+json" } }).then(r => r.ok ? r.json() : []).then(l => {
    const r = l.find(x => !x.draft && !x.prerelease), a = r && r.assets.find(x => /\.apk$/i.test(x.name) && !/full/i.test(x.name));
    if (!a) return;
    $$(".js-apk").forEach(e => { e.href = a.browser_download_url; }); $$(".js-apk-ver").forEach(e => { e.textContent = r.tag_name.replace(/^v/i, ""); });
    if (a.size) { apkKB = Math.round(a.size / 5e4) * 50; tulisTeks(); }
  }).catch(() => { });

  // Worker keeps missing files silent
  const adaBerkas = n => new Promise(ok => {
    try {
      const w = new Worker(URL.createObjectURL(new Blob(["onmessage=function(e){fetch(e.data,{method:'HEAD'}).then(function(r){postMessage(r.ok)},function(){postMessage(false)})}"])));
      w.onmessage = e => { ok(e.data); w.terminate(); }; w.onerror = () => ok(false); w.postMessage(new URL("assets/img/" + n, location.href).href);
    } catch (e) { ok(false); }
  });
  const intip = new IntersectionObserver(es => {
    if (!es.some(e => e.isIntersecting)) return;
    intip.disconnect();
    adaBerkas("film-android-263-9x16.mp4").then(y => { if (!y) return; const v = $("#hp-film video"); v.poster = "assets/img/film-android-263-9x16.webp"; v.src = "assets/img/film-android-263-9x16.mp4"; $("#hp-film").hidden = false; });
    adaBerkas("a-perangkat.webp").then(y => { if (!y) return; $("#hp-alat img").src = "assets/img/a-perangkat.webp"; $("#hp-alat").hidden = false; });
  }, { rootMargin: "200% 0px" });

  // Start
  bahasa(); jalanRute(0); idx = 0; tata(); intip.observe(lembar); tombolAdegan(); segar();
  V.addEventListener("scroll", () => { if (!tg) tg = requestAnimationFrame(gulir); }, { passive: true });
  const muatLatar = l => l.forEach(k => walls[k].classList.add("ada"));
  V.addEventListener("load", () => setTimeout(muatLatar, 300, [1]));
  V.addEventListener("scroll", () => muatLatar([1, 3, 4, 5]), { once: true, passive: true });
  let ru = 0;
  V.addEventListener("resize", () => { clearTimeout(ru); ru = setTimeout(() => { if (R.clientWidth !== vw || !alir && Math.abs(panggung.clientHeight - H) > 1) tata(); }, 120); });
  D.addEventListener("visibilitychange", () => { if (D.hidden) { clearTimeout(jt); clearTimeout(ked); isl.classList.remove("hp-bunyi"); } else { segar(); kedip(); if (C.layar) { C.layar = false; tahanLayar(); } } });
  hp.addEventListener("focusin", e => { const m = e.target.closest(".hp-mo"); if (m && papan && !alir) { const i = mo.indexOf(m); if (i !== idx || luar) V.scrollTo(0, hari.offsetTop + i * step); } });
  // #kopi opens the support tab
  const keKopi = () => { if (location.hash === "#kopi") buka({ t: "tab", i: UJUNG }); };
  setTimeout(keKopi, 700); V.addEventListener("hashchange", keKopi);
  if (D.fonts && D.fonts.ready) D.fonts.ready.then(() => tata());
})();
