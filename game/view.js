/*
 * Ashes of Order v0.1 — "Son İkmal"
 * Yalnızca Canvas çizimi, girdi ve HUD. Oyun mantığı rules.js'te (CONFIG, start, step).
 * Görünüm: 2:1 izometrik projeksiyon. Dünya (x, y) -> ekran:
 *   sx = ox + (x - y) * scale
 *   sy = oy + (x + y) / 2 * scale
 */
(function () {
  'use strict';

  var C = CONFIG;
  var HUD_H = 52;
  var PAD = 16;
  var HEADROOM = 70;   // elmasın üstünde figürler/karavan için pay (dünya birimi)
  var SLAB = 18;       // harita kenar kalınlığı (dünya birimi)
  var FIG = 1.35;      // figür boyutu çarpanı
  var GRID = 50;       // zemin ızgara aralığı

  var PAL = {
    bg: '#191b18',
    hud: '#22241f',
    hudLine: '#34372f',
    text: '#d9d3c2',
    dim: '#8e8a7c',
    ground: '#59604a',
    groundDark: '#4c533f',
    groundLight: '#666d53',
    dirt: '#6b6450',
    slabLeft: '#3b3f31',
    slabRight: '#30342a',
    rock: '#757563',
    grass: '#48503b',
    caravanTop: '#aaa08b',
    caravanLeft: '#8d8574',
    caravanRight: '#736c5e',
    caravanDark: '#3f3c35',
    crateTop: '#a7865a',
    crateLeft: '#8a6a43',
    crateRight: '#6e5434',
    crateDark: '#4d3a23',
    soldier: '#465f4b',
    soldierDark: '#2f4234',
    soldierEdge: '#b3bfa2',
    skin: '#b59c80',
    hpGood: '#8fa37a',
    hpLow: '#b0704f',
    fast: '#9a9d80',
    fastDark: '#6f7259',
    slow: '#716a5c',
    slowDark: '#4e483e',
    zombieSkin: '#8f9479',
    shot: 'rgba(236, 222, 170, ',
    noise: 'rgba(214, 204, 170, ',
    blood: 'rgba(130, 52, 40, ',
    fireOn: '#a7b98a',
    fireOff: '#c08566',
    accent: '#c9b47c',
    ambBody: '#c8c2b3',
    ambRed: '#9e4b40',
    ambGlass: '#384046',
    heal: 'rgba(196, 128, 112, ',
    select: 'rgba(238, 228, 192, '
  };

  var canvas = document.getElementById('game');
  var ctx = canvas.getContext('2d');
  var state = start();
  var view = { w: 0, h: 0, dpr: 1, scale: 1, ox: 0, oy: 0 };
  var marker = null;   // hareket hedefi göstergesi
  var selected = 'squad'; // 'squad' | 'ambulance'
  var clock = 0;
  var decor = makeDecor(1337);
  var last = performance.now();

  // ---------- Projeksiyon ----------
  function worldToScreen(x, y) {
    return { x: view.ox + (x - y) * view.scale, y: view.oy + (x + y) * 0.5 * view.scale };
  }
  function screenToWorld(sx, sy) {
    var a = (sx - view.ox) / view.scale;        // x - y
    var b = (sy - view.oy) / view.scale * 2;    // x + y
    return { x: (a + b) / 2, y: (b - a) / 2 };
  }
  var P = worldToScreen;

  // Zemin katmanı: dünya koordinatında çiz, tuval izometrik dönüştürsün.
  function setIso() {
    var d = view.dpr, s = view.scale;
    ctx.setTransform(d * s, d * s / 2, -d * s, d * s / 2, d * view.ox, d * view.oy);
  }
  function setScreen() { ctx.setTransform(view.dpr, 0, 0, view.dpr, 0, 0); }

  // Dünya açısını ekrandaki birim yöne çevir
  function isoDir(angle) {
    var dx = Math.cos(angle), dy = Math.sin(angle);
    var sx = dx - dy, sy = (dx + dy) / 2, l = Math.sqrt(sx * sx + sy * sy) || 1;
    return { x: sx / l, y: sy / l };
  }

  // ---------- Yerleşim ----------
  function resize() {
    view.dpr = window.devicePixelRatio || 1;
    view.w = window.innerWidth;
    view.h = window.innerHeight;
    canvas.width = Math.round(view.w * view.dpr);
    canvas.height = Math.round(view.h * view.dpr);
    canvas.style.width = view.w + 'px';
    canvas.style.height = view.h + 'px';
    var W = C.MAP_WIDTH, H = C.MAP_HEIGHT;
    var isoW = W + H, isoH = (W + H) / 2 + HEADROOM + SLAB;
    var availW = view.w - PAD * 2, availH = view.h - HUD_H - PAD * 2;
    view.scale = Math.max(0.05, Math.min(availW / isoW, availH / isoH));
    // Elmasın yatay merkezi (W - H) / 2'de: ekranın ortasına hizala
    view.ox = view.w / 2 - (W - H) / 2 * view.scale;
    view.oy = HUD_H + PAD + (availH - isoH * view.scale) / 2 + HEADROOM * view.scale;
  }

  // ---------- Sabit dekor (tohumlu) ----------
  function makeDecor(seed) {
    var s = seed >>> 0;
    function r() { s = (s * 1664525 + 1013904223) >>> 0; return s / 4294967296; }
    var d = { patches: [], rocks: [], tufts: [] };
    for (var i = 0; i < 26; i++) {
      d.patches.push({ x: r() * C.MAP_WIDTH, y: r() * C.MAP_HEIGHT, rx: 40 + r() * 110, ry: 25 + r() * 70,
        rot: r() * Math.PI, c: r() < 0.5 ? PAL.groundDark : (r() < 0.5 ? PAL.groundLight : PAL.dirt), a: 0.25 + r() * 0.3 });
    }
    for (var j = 0; j < 22; j++) d.rocks.push({ x: r() * C.MAP_WIDTH, y: r() * C.MAP_HEIGHT, s: 3 + r() * 7, rot: r() * Math.PI });
    for (var k = 0; k < 160; k++) d.tufts.push({ x: r() * C.MAP_WIDTH, y: r() * C.MAP_HEIGHT, s: 3 + r() * 4 });
    return d;
  }

  // ---------- Girdi ----------
  canvas.addEventListener('mousedown', function (e) {
    if (e.button !== 0) return;
    var r = canvas.getBoundingClientRect();
    var sx = e.clientX - r.left, sy = e.clientY - r.top;
    if (state.over) return;
    // Önce birim seçimi: ambulansa ya da bir askere tıklandı mı?
    var hit = hitTest(sx, sy);
    if (hit) { selected = hit; return; }
    var p = screenToWorld(sx, sy);
    if (p.x < 0 || p.y < 0 || p.x > C.MAP_WIDTH || p.y > C.MAP_HEIGHT) return;
    step(state, { type: 'move', x: p.x, y: p.y, target: selected });
    if (state.moveTarget) marker = { x: state.moveTarget.x, y: state.moveTarget.y, t: 0, target: selected };
  });
  canvas.addEventListener('contextmenu', function (e) { e.preventDefault(); });

  window.addEventListener('keydown', function (e) {
    if (e.code === 'KeyF') { step(state, { type: 'fire' }); }
    else if (e.code === 'Space') { e.preventDefault(); step(state, { type: 'pause' }); }
    else if (e.code === 'KeyR') { state = start(); marker = null; selected = 'squad'; }
    else if (e.code === 'Digit1' || e.code === 'Numpad1') { selected = 'squad'; }
    else if (e.code === 'Digit2' || e.code === 'Numpad2') { selected = 'ambulance'; }
  });
  window.addEventListener('resize', resize);

  var AMB_L = 46, AMB_W = 24, AMB_H = 22;

  function hitTest(sx, sy) {
    var k = view.scale * FIG;
    var am = state.ambulance, ap = P(am.x, am.y);
    var reach = Math.max(16, (AMB_L / 2 + 4) * view.scale * 1.2);
    if (Math.abs(sx - ap.x) < reach && sy < ap.y + reach * 0.6 && sy > ap.y - AMB_H * view.scale - reach * 0.6) return 'ambulance';
    for (var i = 0; i < state.soldiers.length; i++) {
      var u = state.soldiers[i];
      if (u.hp <= 0) continue;
      var p = P(u.x, u.y);
      if (Math.abs(sx - p.x) < Math.max(7, 8 * k) && sy < p.y + 5 * k && sy > p.y - 30 * k) return 'squad';
    }
    return null;
  }

  function squadCenter(s) {
    var n = 0, x = 0, y = 0;
    s.soldiers.forEach(function (u) { if (u.hp > 0) { n++; x += u.x; y += u.y; } });
    return n ? { x: x / n, y: y / n } : null;
  }

  // ---------- Çizim yardımcıları ----------
  function circle(x, y, r, fill, stroke, lw) {
    ctx.beginPath(); ctx.arc(x, y, r, 0, Math.PI * 2);
    if (fill) { ctx.fillStyle = fill; ctx.fill(); }
    if (stroke) { ctx.strokeStyle = stroke; ctx.lineWidth = lw || 1; ctx.stroke(); }
  }
  function ellipse(x, y, rx, ry, fill, stroke, lw) {
    ctx.beginPath(); ctx.ellipse(x, y, Math.max(0.1, rx), Math.max(0.1, ry), 0, 0, Math.PI * 2);
    if (fill) { ctx.fillStyle = fill; ctx.fill(); }
    if (stroke) { ctx.strokeStyle = stroke; ctx.lineWidth = lw || 1; ctx.stroke(); }
  }
  function poly(pts, fill, stroke, lw) {
    ctx.beginPath(); ctx.moveTo(pts[0].x, pts[0].y);
    for (var i = 1; i < pts.length; i++) ctx.lineTo(pts[i].x, pts[i].y);
    ctx.closePath();
    if (fill) { ctx.fillStyle = fill; ctx.fill(); }
    if (stroke) { ctx.strokeStyle = stroke; ctx.lineWidth = lw || 1; ctx.stroke(); }
  }
  function up(p, h) { return { x: p.x, y: p.y - h }; }
  function bar(x, y, w, h, frac, color) {
    ctx.fillStyle = 'rgba(20, 20, 16, 0.75)'; ctx.fillRect(x - 1, y - 1, w + 2, h + 2);
    ctx.fillStyle = color; ctx.fillRect(x, y, w * Math.max(0, Math.min(1, frac)), h);
  }
  function text(str, x, y, size, color, align, weight) {
    ctx.font = (weight || '500') + ' ' + size + 'px system-ui, "Segoe UI", sans-serif';
    ctx.fillStyle = color; ctx.textAlign = align || 'left'; ctx.textBaseline = 'middle';
    ctx.fillText(str, x, y);
  }
  // İzometrik zeminde ince çizgi kalınlığı (ekranda ~px piksel)
  function lw(px) { return px / view.scale; }

  // İzometrik kutu: dünya merkezli taban (w × d), ekranda h yüksekliği (dünya birimi).
  // Döndürür: yüzeylere nokta koymak için yardımcı.
  function isoBox(cx, cy, w, d, h, cTop, cLeft, cRight, edge) {
    var x0 = cx - w / 2, y0 = cy - d / 2, x1 = cx + w / 2, y1 = cy + d / 2;
    var a = P(x0, y0), b = P(x1, y0), c = P(x1, y1), e = P(x0, y1);
    var H = h * view.scale;
    poly([P(x0 + 4, y0 + 6), P(x1 + 4, y0 + 6), P(x1 + 4, y1 + 6), P(x0 + 4, y1 + 6)], 'rgba(0,0,0,0.25)');
    poly([e, c, up(c, H), up(e, H)], cLeft, edge, 1);      // +y yüzü (sol alt)
    poly([b, c, up(c, H), up(b, H)], cRight, edge, 1);     // +x yüzü (sağ alt)
    poly([up(a, H), up(b, H), up(c, H), up(e, H)], cTop, edge, 1);
    return {
      // +y yüzünde: t ∈ [0,1] x boyunca, hz ∈ [0,1] yükseklik
      left: function (t, hz) { var p = P(x0 + w * t, y1); return up(p, H * hz); },
      // +x yüzünde: t ∈ [0,1] y boyunca
      right: function (t, hz) { var p = P(x1, y0 + d * t); return up(p, H * hz); },
      topCenter: up(P(cx, cy), H),
      H: H
    };
  }

  function shade(hex, f) {
    var n = parseInt(hex.slice(1), 16);
    var r = Math.min(255, Math.round((n >> 16 & 255) * f)), g = Math.min(255, Math.round((n >> 8 & 255) * f)),
      b = Math.min(255, Math.round((n & 255) * f));
    return 'rgb(' + r + ',' + g + ',' + b + ')';
  }

  // Yönlü izometrik kutu (dünya açısıyla döndürülmüş). Yüz 0 = ön (bakış yönü), 1 = sağ, 2 = arka, 3 = sol.
  // Yalnızca izleyiciye dönük yüzler çizilir; her görünür yüz için onFace(i, ...) çağrılır.
  function orientedBox(cx, cy, len, wid, h, angle, base, edge, onFace, onTop) {
    var ca = Math.cos(angle), sa = Math.sin(angle), l = len / 2, w = wid / 2;
    function W(u, v) { return { x: cx + u * ca - v * sa, y: cy + u * sa + v * ca }; }
    var loc = [[l, -w], [l, w], [-l, w], [-l, -w]];
    var wc = loc.map(function (q) { return W(q[0], q[1]); });
    var H = h * view.scale;
    var shadow = wc.map(function (q) { return P(q.x + 4, q.y + 6); });
    poly(shadow, 'rgba(0,0,0,0.25)');
    var api = {
      face: function (i, t, hz) {
        var a = wc[i], b = wc[(i + 1) % 4];
        return up(P(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t), H * hz);
      },
      top: function (u, v) { var q = W(u * l, v * w); return up(P(q.x, q.y), H); },
      H: H
    };
    var normals = [[ca, sa], [-sa, ca], [-ca, -sa], [sa, -ca]];
    var faces = [];
    for (var i = 0; i < 4; i++) if (normals[i][0] + normals[i][1] > 0) faces.push(i);
    faces.forEach(function (i) {
      var n = normals[i], f = 0.8 + 0.12 * (n[1] - n[0]) / 1.414;
      poly([api.face(i, 0, 0), api.face(i, 1, 0), api.face(i, 1, 1), api.face(i, 0, 1)], shade(base, f), edge, 1);
      if (onFace) onFace(i, api);
    });
    poly([api.top(1, -1), api.top(1, 1), api.top(-1, 1), api.top(-1, -1)], shade(base, 1.05), edge, 1);
    if (onTop) onTop(api);
    return api;
  }

  // ---------- Zemin katmanı (izometrik dönüşümle) ----------
  function drawSlab() {
    setScreen();
    var W = C.MAP_WIDTH, H = C.MAP_HEIGHT, t = SLAB * view.scale;
    var r = P(W, 0), b = P(W, H), l = P(0, H);
    poly([l, b, { x: b.x, y: b.y + t }, { x: l.x, y: l.y + t }], PAL.slabLeft);
    poly([b, r, { x: r.x, y: r.y + t }, { x: b.x, y: b.y + t }], PAL.slabRight);
  }

  function drawGround(s, dt) {
    var W = C.MAP_WIDTH, H = C.MAP_HEIGHT;
    setIso();
    ctx.save();
    ctx.beginPath(); ctx.rect(0, 0, W, H); ctx.clip();
    ctx.fillStyle = PAL.ground; ctx.fillRect(0, 0, W, H);
    decor.patches.forEach(function (p) {
      ctx.globalAlpha = p.a; ctx.fillStyle = p.c;
      ctx.beginPath(); ctx.ellipse(p.x, p.y, p.rx, p.ry, p.rot, 0, Math.PI * 2); ctx.fill();
    });
    ctx.globalAlpha = 0.45; ctx.fillStyle = PAL.rock;
    decor.rocks.forEach(function (k) {
      ctx.beginPath(); ctx.ellipse(k.x, k.y, k.s * 1.3, k.s * 0.8, k.rot, 0, Math.PI * 2); ctx.fill();
    });
    ctx.globalAlpha = 1;

    // Hafif ızgara
    ctx.strokeStyle = 'rgba(30, 34, 24, 0.16)'; ctx.lineWidth = lw(1);
    ctx.beginPath();
    for (var gx = GRID; gx < W; gx += GRID) { ctx.moveTo(gx, 0); ctx.lineTo(gx, H); }
    for (var gy = GRID; gy < H; gy += GRID) { ctx.moveTo(0, gy); ctx.lineTo(W, gy); }
    ctx.stroke();

    // Karavan dönüş bölgesi
    var cv = s.caravan, ready = s.cratesCollected >= C.CRATES_TO_WIN && !s.over;
    ctx.setLineDash([lw(6), lw(6)]);
    circle(cv.x, cv.y, cv.r, ready ? 'rgba(201,180,124,0.12)' : 'rgba(217,211,194,0.05)',
      ready ? 'rgba(201,180,124,0.75)' : 'rgba(217,211,194,0.3)', lw(1.5));
    ctx.setLineDash([]);

    // Sandık toplama bölgeleri
    s.crates.forEach(function (c) {
      if (!c.taken) circle(c.x, c.y, C.CRATE_RADIUS, 'rgba(201,180,124,0.07)', 'rgba(201,180,124,0.3)', lw(1));
    });

    // Ölü zombi lekeleri ve düşen askerler
    s.fx.forEach(function (e) {
      if (e.kind !== 'death') return;
      var k = e.age / e.life;
      ctx.globalAlpha = Math.max(0, 0.6 * (1 - k));
      circle(e.x, e.y, 9, '#3b3328');
      circle(e.x + 4, e.y + 2, 5, 'rgba(110,50,40,0.9)');
      ctx.globalAlpha = 1;
    });
    s.soldiers.forEach(function (u) {
      if (u.hp > 0) return;
      ctx.fillStyle = PAL.soldierDark;
      ctx.beginPath(); ctx.ellipse(u.x, u.y, 11, 5, 0.6, 0, Math.PI * 2); ctx.fill();
      circle(u.x + 8, u.y + 5, 3.5, PAL.skin);
    });

    // Ambulans tedavi menzili
    var am = s.ambulance;
    ctx.setLineDash(am.healing ? [] : [lw(5), lw(5)]);
    circle(am.x, am.y, C.HEAL_RANGE, am.healing ? PAL.heal + '0.16)' : PAL.heal + '0.06)',
      s.medStock > 0 ? PAL.heal + (am.healing ? '0.85)' : '0.45)') : 'rgba(140,135,120,0.3)', lw(am.healing ? 2 : 1.3));
    ctx.setLineDash([]);
    s.fx.forEach(function (e) {
      if (e.kind !== 'heal') return;
      var k = e.age / e.life;
      circle(e.x, e.y, e.r * (0.3 + 0.9 * k), null, PAL.heal + (0.9 * (1 - k)).toFixed(3) + ')', lw(2.5));
    });

    // Seçim halkası
    if (!s.over) {
      var pulse = 0.75 + 0.25 * Math.sin(clock * 5);
      var sel = selected === 'ambulance' ? { x: am.x, y: am.y, r: 32 } : squadCenter(s);
      if (sel) {
        var sr = selected === 'ambulance' ? 32 : 26;
        circle(sel.x, sel.y, sr, PAL.select + '0.10)', PAL.select + (0.9 * pulse).toFixed(3) + ')', lw(2.2));
        circle(sel.x, sel.y, sr + 5, null, PAL.select + (0.35 * pulse).toFixed(3) + ')', lw(1));
      }
    }

    // Ateş menzili (soluk, zemine yatık)
    if (s.fireEnabled && s.ammo > 0 && !s.over) {
      ctx.setLineDash([lw(3), lw(7)]);
      s.soldiers.forEach(function (u) {
        if (u.hp > 0) circle(u.x, u.y, C.FIRE_RANGE, null, 'rgba(167,185,138,0.16)', lw(1));
      });
      ctx.setLineDash([]);
    }

    // Ses halkaları
    s.fx.forEach(function (e) {
      if (e.kind !== 'noise') return;
      var k = e.age / e.life;
      circle(e.x, e.y, e.r * (0.15 + 0.85 * k), null, PAL.noise + (0.5 * (1 - k)).toFixed(3) + ')', lw(2));
    });

    // Toplama halkası
    s.fx.forEach(function (e) {
      if (e.kind !== 'pickup') return;
      var k = e.age / e.life;
      circle(e.x, e.y, 14 + 34 * k, null, 'rgba(201,180,124,' + (0.85 * (1 - k)).toFixed(3) + ')', lw(2));
    });

    // Hareket hedefi
    if (marker) {
      marker.t += dt;
      var mk = Math.min(1, marker.t / 0.6);
      if (mk >= 1) marker = null;
      else {
        var ma = (1 - mk).toFixed(3);
        var mc = marker.target === 'ambulance' ? 'rgba(214,150,130,' : 'rgba(217,211,194,';
        circle(marker.x, marker.y, 18 - 12 * mk, null, mc + ma + ')', lw(1.5));
        circle(marker.x, marker.y, 2.5, 'rgba(217,211,194,' + ma + ')');
      }
    }
    ctx.restore();

    // Harita kenarı
    setIso();
    ctx.strokeStyle = 'rgba(0,0,0,0.35)'; ctx.lineWidth = lw(1.5);
    ctx.strokeRect(0, 0, W, H);
    setScreen();

    // Ot tutamları (ekranda dik)
    ctx.strokeStyle = PAL.grass; ctx.lineWidth = 1;
    var k2 = view.scale * FIG;
    ctx.beginPath();
    decor.tufts.forEach(function (t) {
      var p = P(t.x, t.y), h = t.s * k2;
      ctx.moveTo(p.x - h * 0.4, p.y); ctx.lineTo(p.x - h * 0.7, p.y - h);
      ctx.moveTo(p.x, p.y); ctx.lineTo(p.x, p.y - h * 1.2);
      ctx.moveTo(p.x + h * 0.4, p.y); ctx.lineTo(p.x + h * 0.7, p.y - h);
    });
    ctx.stroke();
  }

  // ---------- Nesneler (derinliğe göre sıralı, ekran uzayında) ----------
  function drawCaravan(s) {
    var cv = s.caravan, edge = 'rgba(30,28,24,0.6)';
    var box = isoBox(cv.x, cv.y, 74, 34, 30, PAL.caravanTop, PAL.caravanLeft, PAL.caravanRight, edge);
    // Pencereler ve kapı (+y yüzü)
    [[0.1, 0.28], [0.36, 0.54]].forEach(function (w) {
      poly([box.left(w[0], 0.45), box.left(w[1], 0.45), box.left(w[1], 0.8), box.left(w[0], 0.8)], PAL.caravanDark);
    });
    poly([box.left(0.7, 0.05), box.left(0.84, 0.05), box.left(0.84, 0.85), box.left(0.7, 0.85)], PAL.caravanDark);
    // Yan pencere (+x yüzü)
    poly([box.right(0.25, 0.45), box.right(0.75, 0.45), box.right(0.75, 0.8), box.right(0.25, 0.8)], PAL.caravanDark);
    // Tavan şeridi
    var k = view.scale;
    ctx.strokeStyle = 'rgba(255,250,235,0.18)'; ctx.lineWidth = 2;
    ctx.beginPath(); var r0 = box.left(0, 1), r1 = box.left(1, 1);
    ctx.moveTo(r0.x, r0.y - 1); ctx.lineTo(r1.x, r1.y - 1); ctx.stroke();
    // Tekerlekler
    var w0 = box.left(0.18, 0), w1 = box.left(0.78, 0);
    ellipse(w0.x, w0.y, 6 * k * FIG * 0.8, 6 * k * FIG * 0.8, '#2a2823');
    ellipse(w1.x, w1.y, 6 * k * FIG * 0.8, 6 * k * FIG * 0.8, '#2a2823');
    // Çeki demiri
    var hx = P(cv.x + 37, cv.y), hx2 = P(cv.x + 52, cv.y);
    ctx.strokeStyle = PAL.caravanDark; ctx.lineWidth = Math.max(2, 3 * k);
    ctx.beginPath(); ctx.moveTo(hx.x, hx.y - 4 * k); ctx.lineTo(hx2.x, hx2.y - 2 * k); ctx.stroke();
    text('KARAVAN', box.topCenter.x, box.topCenter.y - 16, 11, 'rgba(217,211,194,0.8)', 'center', '700');
  }

  function drawCrate(c) {
    ctx.globalAlpha = c.taken ? 0.35 : 1;
    var box = isoBox(c.x, c.y, 22, 22, 20, PAL.crateTop, PAL.crateLeft, PAL.crateRight, PAL.crateDark);
    // Tahta çizgileri
    ctx.strokeStyle = PAL.crateDark; ctx.lineWidth = 1.2;
    var a = box.left(0, 0.5), b = box.left(1, 0.5), c1 = box.right(0, 0.5), d1 = box.right(1, 0.5);
    ctx.beginPath(); ctx.moveTo(a.x, a.y); ctx.lineTo(b.x, b.y); ctx.moveTo(c1.x, c1.y); ctx.lineTo(d1.x, d1.y);
    var e0 = box.left(0, 0), e1 = box.left(1, 1); ctx.moveTo(e0.x, e0.y); ctx.lineTo(e1.x, e1.y);
    ctx.stroke();
    ctx.globalAlpha = 1;
    var top = box.topCenter;
    if (c.taken) {
      ctx.strokeStyle = PAL.accent; ctx.lineWidth = 2.5;
      ctx.beginPath(); ctx.moveTo(top.x - 6, top.y - 10); ctx.lineTo(top.x - 1, top.y - 5); ctx.lineTo(top.x + 7, top.y - 15); ctx.stroke();
    } else if (c.progress > 0) {
      bar(top.x - 20, top.y - 16, 40, 5, c.progress / C.CRATE_TIME, PAL.accent);
    }
  }

  function drawAmbulance(am) {
    var edge = 'rgba(30,28,24,0.55)';
    var k = view.scale;
    orientedBox(am.x, am.y, AMB_L, AMB_W, AMB_H, am.facing, PAL.ambBody, edge, function (i, b) {
      if (i === 1 || i === 3) {
        // Yan: kırmızı şerit, haç, arka/ön pencere, tekerlekler
        poly([b.face(i, 0, 0.42), b.face(i, 1, 0.42), b.face(i, 1, 0.56), b.face(i, 0, 0.56)], PAL.ambRed);
        var front = i === 1 ? 0 : 1; // yüz 1 önden arkaya, yüz 3 arkadan öne gider
        var g0 = Math.abs(front - 0.06), g1 = Math.abs(front - 0.26);
        poly([b.face(i, g0, 0.62), b.face(i, g1, 0.62), b.face(i, g1, 0.88), b.face(i, g0, 0.88)], PAL.ambGlass);
        var cc = front === 0 ? 0.6 : 0.4, cw = 0.07, ch = 0.16;
        poly([b.face(i, cc - cw / 2, 0.62), b.face(i, cc + cw / 2, 0.62), b.face(i, cc + cw / 2, 0.92), b.face(i, cc - cw / 2, 0.92)], PAL.ambRed);
        poly([b.face(i, cc - ch / 2, 0.72), b.face(i, cc + ch / 2, 0.72), b.face(i, cc + ch / 2, 0.82), b.face(i, cc - ch / 2, 0.82)], PAL.ambRed);
        [0.2, 0.8].forEach(function (t) {
          var wp = b.face(i, t, 0);
          ellipse(wp.x, wp.y, 4.6 * k * FIG, 4.6 * k * FIG, '#26241f');
          ellipse(wp.x, wp.y, 2 * k * FIG, 2 * k * FIG, '#5d594f');
        });
      } else if (i === 0) {
        // Ön: ön cam ve farlar
        poly([b.face(0, 0.12, 0.55), b.face(0, 0.88, 0.55), b.face(0, 0.88, 0.88), b.face(0, 0.12, 0.88)], PAL.ambGlass);
        [0.15, 0.85].forEach(function (t) { var hp = b.face(0, t, 0.25); circle(hp.x, hp.y, 1.8 * k * FIG, '#e3dcc2'); });
        poly([b.face(0, 0, 0.42), b.face(0, 1, 0.42), b.face(0, 1, 0.5), b.face(0, 0, 0.5)], PAL.ambRed);
      } else {
        // Arka: çift kapı çizgisi
        poly([b.face(2, 0, 0.42), b.face(2, 1, 0.42), b.face(2, 1, 0.56), b.face(2, 0, 0.56)], PAL.ambRed);
        var d0 = b.face(2, 0.5, 0.05), d1 = b.face(2, 0.5, 0.9);
        ctx.strokeStyle = 'rgba(40,38,34,0.6)'; ctx.lineWidth = 1;
        ctx.beginPath(); ctx.moveTo(d0.x, d0.y); ctx.lineTo(d1.x, d1.y); ctx.stroke();
      }
    }, function (b) {
      // Tavan: büyük kırmızı haç ve öne yakın ışık
      poly([b.top(-0.05, -0.6), b.top(-0.05, 0.6), b.top(-0.35, 0.6), b.top(-0.35, -0.6)], PAL.ambRed);
      poly([b.top(0.25, -0.18), b.top(0.25, 0.18), b.top(-0.65, 0.18), b.top(-0.65, -0.18)], PAL.ambRed);
      var on = am.healing && Math.sin(clock * 10) > 0;
      poly([b.top(0.75, -0.5), b.top(0.75, 0.5), b.top(0.6, 0.5), b.top(0.6, -0.5)], on ? '#e0705c' : '#7a3a32');
    });
  }

  // Ambulansın üstünde: stok, durum ve tedavi sayacı
  function drawAmbulanceLabel(s) {
    var am = s.ambulance, p = P(am.x, am.y);
    // Ambulansın soluna yerleştir: manga genelde arkasında (sağ üstte) durur
    var y = p.y - AMB_H * view.scale * 0.5 - 6;
    var status, color;
    if (s.medStock <= 0) { status = 'Stok yok'; color = PAL.dim; }
    else if (am.healing) { status = 'Tedavi ediliyor ' + Math.max(0, C.HEAL_TIME - am.healTimer).toFixed(1) + ' sn'; color = '#e0a48f'; }
    else { status = 'Hazır'; color = PAL.fireOn; }
    ctx.font = '700 11px system-ui, "Segoe UI", sans-serif';
    var line1 = 'AMBULANS · STOK ' + s.medStock;
    var wdt = Math.max(ctx.measureText(line1).width, ctx.measureText(status).width) + 16;
    var lx = p.x - AMB_L * 0.8 * view.scale - 8 - wdt / 2;
    ctx.fillStyle = 'rgba(24,26,22,0.78)'; ctx.fillRect(lx - wdt / 2, y - 14, wdt, am.healing ? 38 : 30);
    ctx.fillStyle = s.medStock > 0 ? PAL.ambRed : '#4a4740'; ctx.fillRect(lx - wdt / 2, y - 14, 3, am.healing ? 38 : 30);
    text(line1, lx, y - 5, 10, PAL.dim, 'center', '700');
    text(status, lx, y + 8, 11, color, 'center', '700');
    if (am.healing) bar(lx - wdt / 2 + 8, y + 18, wdt - 16, 3, am.healTimer / C.HEAL_TIME, '#c98a74');
  }

  function chestOf(x, y) { var p = P(x, y); return { x: p.x, y: p.y - 15 * view.scale * FIG }; }

  function drawSoldier(u) {
    var p = P(u.x, u.y), k = view.scale * FIG;
    ellipse(p.x, p.y, 8 * k, 4 * k, 'rgba(0,0,0,0.32)');
    // Bacaklar
    ctx.fillStyle = PAL.soldierDark;
    ctx.fillRect(p.x - 3.5 * k, p.y - 8 * k, 2.6 * k, 8 * k);
    ctx.fillRect(p.x + 0.9 * k, p.y - 8 * k, 2.6 * k, 8 * k);
    // Gövde
    poly([{ x: p.x - 5 * k, y: p.y - 8 * k }, { x: p.x + 5 * k, y: p.y - 8 * k },
      { x: p.x + 4.5 * k, y: p.y - 20 * k }, { x: p.x - 4.5 * k, y: p.y - 20 * k }], PAL.soldier, PAL.soldierDark, 1);
    // Tüfek (bakış yönünde)
    var d = isoDir(u.facing), ch = { x: p.x, y: p.y - 15 * k };
    ctx.strokeStyle = '#23251f'; ctx.lineWidth = Math.max(1.5, 2 * k);
    ctx.beginPath(); ctx.moveTo(ch.x - d.x * 3 * k, ch.y - d.y * 3 * k);
    ctx.lineTo(ch.x + d.x * 12 * k, ch.y + d.y * 12 * k); ctx.stroke();
    // Baş ve kask
    circle(p.x, p.y - 24 * k, 3.6 * k, PAL.skin);
    ctx.fillStyle = PAL.soldierDark;
    ctx.beginPath(); ctx.ellipse(p.x, p.y - 25.5 * k, 4.6 * k, 3 * k, 0, Math.PI, 0); ctx.fill();
    if (u.hitFlash > 0) {
      ctx.globalAlpha = Math.min(1, u.hitFlash / 0.2) * 0.6;
      poly([{ x: p.x - 5 * k, y: p.y }, { x: p.x + 5 * k, y: p.y }, { x: p.x + 5 * k, y: p.y - 28 * k }, { x: p.x - 5 * k, y: p.y - 28 * k }], '#b0503c');
      ctx.globalAlpha = 1;
    }
    var f = u.hp / u.maxHp;
    if (f < 1) bar(p.x - 10, p.y - 32 * k - 6, 20, 3, f, f > 0.4 ? PAL.hpGood : PAL.hpLow);
  }

  function drawZombie(z, s) {
    var p = P(z.x, z.y), k = view.scale * FIG, fast = z.kind === 'fast';
    var wdt = fast ? 4 : 5.5, hgt = fast ? 18 : 17;
    var body = fast ? PAL.fast : PAL.slow, dark = fast ? PAL.fastDark : PAL.slowDark;
    // Yöneldiği yön: kovalıyorsa hedef asker, değilse gittiği nokta
    var tx = z.tx, ty = z.ty;
    if (z.state === 'chase') {
      for (var i = 0; i < s.soldiers.length; i++) if (s.soldiers[i].id === z.targetId) { tx = s.soldiers[i].x; ty = s.soldiers[i].y; }
    }
    var d = (tx !== z.x || ty !== z.y) ? isoDir(Math.atan2(ty - z.y, tx - z.x)) : { x: 0.6, y: 0.3 };
    var lean = (fast ? 3.5 : 2) * k;
    ellipse(p.x, p.y, (wdt + 3) * k, (wdt + 3) * 0.5 * k, 'rgba(0,0,0,0.3)');
    ctx.fillStyle = dark;
    ctx.fillRect(p.x - wdt * 0.7 * k, p.y - 7 * k, 2.4 * k, 7 * k);
    ctx.fillRect(p.x + (wdt * 0.7 - 2.4) * k, p.y - 7 * k, 2.4 * k, 7 * k);
    var hx = p.x + d.x * lean, hy = p.y - hgt * k + d.y * lean * 0.5;
    poly([{ x: p.x - wdt * k, y: p.y - 7 * k }, { x: p.x + wdt * k, y: p.y - 7 * k },
      { x: hx + (wdt - 1) * k, y: hy }, { x: hx - (wdt - 1) * k, y: hy }], body, dark, 1);
    // Öne uzanan kollar
    ctx.strokeStyle = PAL.zombieSkin; ctx.lineWidth = Math.max(1.2, 1.8 * k);
    ctx.beginPath();
    ctx.moveTo(hx - 2 * k, hy + 2 * k); ctx.lineTo(hx - 2 * k + d.x * 9 * k, hy + 3 * k + d.y * 9 * k);
    ctx.moveTo(hx + 2 * k, hy + 2 * k); ctx.lineTo(hx + 2 * k + d.x * 9 * k, hy + 3 * k + d.y * 9 * k);
    ctx.stroke();
    circle(hx + d.x * 1.5 * k, hy - 3.2 * k, (fast ? 3.2 : 3.8) * k, PAL.zombieSkin, dark, 1);
    if (!fast && z.hp < z.maxHp) {
      ctx.strokeStyle = 'rgba(120,50,40,0.95)'; ctx.lineWidth = 1.5;
      ctx.beginPath(); ctx.moveTo(p.x - 3 * k, p.y - 13 * k); ctx.lineTo(p.x + 2 * k, p.y - 9 * k); ctx.stroke();
    }
    if (z.hitFlash > 0) {
      ctx.globalAlpha = Math.min(1, z.hitFlash / 0.15) * 0.8;
      circle(hx, hy + 3 * k, wdt * 1.4 * k, 'rgb(255,245,220)');
      ctx.globalAlpha = 1;
    }
    var my = hy - 3.2 * k - 10;
    if (z.state === 'chase') text('!', hx, my, 12, '#c7896a', 'center', '800');
    else if (z.state === 'investigate') text('?', hx, my, 11, 'rgba(217,211,194,0.75)', 'center', '700');
  }

  function drawObjects(s) {
    var list = [];
    list.push({ d: s.caravan.x + s.caravan.y, f: function () { drawCaravan(s); } });
    s.crates.forEach(function (c) { list.push({ d: c.x + c.y, f: function () { drawCrate(c); } }); });
    list.push({ d: s.ambulance.x + s.ambulance.y, f: function () { drawAmbulance(s.ambulance); } });
    s.soldiers.forEach(function (u) { if (u.hp > 0) list.push({ d: u.x + u.y, f: function () { drawSoldier(u); } }); });
    s.zombies.forEach(function (z) { list.push({ d: z.x + z.y, f: function () { drawZombie(z, s); } }); });
    list.sort(function (a, b) { return a.d - b.d; });
    setScreen();
    list.forEach(function (o) { o.f(); });
    drawAmbulanceLabel(s);
  }

  function drawFxOver(s) {
    setScreen();
    s.fx.forEach(function (e) {
      var k = e.age / e.life;
      if (e.kind === 'shot') {
        var a = chestOf(e.x, e.y), b = chestOf(e.x2, e.y2);
        ctx.strokeStyle = PAL.shot + (0.9 * (1 - k)).toFixed(3) + ')'; ctx.lineWidth = 1.6;
        ctx.beginPath(); ctx.moveTo(a.x, a.y); ctx.lineTo(b.x, b.y); ctx.stroke();
        circle(a.x, a.y, 5 * (1 - k) + 1, PAL.shot + (1 - k).toFixed(3) + ')');
      } else if (e.kind === 'hit') {
        var c = chestOf(e.x, e.y);
        for (var i = 0; i < 4; i++) {
          var ang = i * 1.7 + e.x * 0.01;
          circle(c.x + Math.cos(ang) * 10 * k, c.y + Math.sin(ang) * 6 * k, 2.2, PAL.blood + (0.85 * (1 - k)).toFixed(3) + ')');
        }
      } else if (e.kind === 'healed') {
        var hp2 = P(e.x, e.y);
        text('+' + e.amount, hp2.x, hp2.y - 36 * view.scale * FIG - 14 * k, 12,
          'rgba(224,170,150,' + (1 - k).toFixed(3) + ')', 'center', '800');
      } else if (e.kind === 'pickup') {
        var p = P(e.x, e.y);
        text('+1 SANDIK', p.x, p.y - 40 - 16 * k, 12, 'rgba(230,214,160,' + (1 - k).toFixed(3) + ')', 'center', '700');
      }
    });
  }

  // ---------- HUD ----------
  function fmtTime(t) {
    var m = Math.floor(t / 60), sec = Math.floor(t % 60);
    return m + ':' + (sec < 10 ? '0' : '') + sec;
  }

  function drawHud(s) {
    setScreen();
    ctx.fillStyle = PAL.hud; ctx.fillRect(0, 0, view.w, HUD_H);
    ctx.fillStyle = PAL.hudLine; ctx.fillRect(0, HUD_H - 1, view.w, 1);
    var y = HUD_H / 2, x = 18;

    text('MERMİ', x, y, 11, PAL.dim, 'left', '700'); x += 46;
    for (var i = 0; i < C.AMMO; i++) {
      ctx.fillStyle = i < s.ammo ? PAL.accent : '#3a3c34';
      ctx.fillRect(x + i * 7, y - 7, 4, 14);
    }
    x += C.AMMO * 7 + 8;
    text(s.ammo > 0 ? String(s.ammo) : 'BİTTİ', x, y, 15, s.ammo > 0 ? PAL.text : PAL.fireOff, 'left', '700');
    x += 62;

    text('SANDIK', x, y, 11, PAL.dim, 'left', '700'); x += 52;
    text(s.cratesCollected + '/' + s.crates.length, x, y, 15,
      s.cratesCollected >= C.CRATES_TO_WIN ? PAL.accent : PAL.text, 'left', '700');
    x += 34;
    text('(en az ' + C.CRATES_TO_WIN + ')', x, y, 11, PAL.dim); x += 70;

    var alive = s.soldiers.filter(function (u) { return u.hp > 0; }).length;
    text('ASKER', x, y, 11, PAL.dim, 'left', '700'); x += 46;
    text(alive + '/' + s.soldiers.length, x, y, 15, alive < s.soldiers.length ? PAL.hpLow : PAL.text, 'left', '700');
    x += 46;

    text('ATEŞ', x, y, 11, PAL.dim, 'left', '700'); x += 38;
    var fc = s.fireEnabled ? PAL.fireOn : PAL.fireOff;
    ctx.fillStyle = s.fireEnabled ? 'rgba(167,185,138,0.16)' : 'rgba(192,133,102,0.16)';
    ctx.fillRect(x - 6, y - 11, 74, 22);
    text(s.fireEnabled ? 'SERBEST' : 'TUT', x, y, 13, fc, 'left', '800');
    text('F', x + 62, y, 10, PAL.dim, 'center', '700');
    x += 88;

    text(fmtTime(s.time), x, y, 15, PAL.text, 'left', '600');
    x += 54;

    text('SEÇİLİ', x, y, 11, PAL.dim, 'left', '700'); x += 48;
    text(selected === 'ambulance' ? 'AMBULANS [2]' : 'MANGA [1]', x, y, 13, PAL.text, 'left', '800');
    x += 110;
    text('TIBBİ STOK', x, y, 11, PAL.dim, 'left', '700'); x += 74;
    text(String(s.medStock), x, y, 15, s.medStock > 0 ? '#e0a48f' : PAL.dim, 'left', '700');
    x += 28;

    if (s.cratesCollected >= C.CRATES_TO_WIN && !s.over) {
      text('KARAVANA DÖN', x, y, 13, PAL.accent, 'left', '800');
    }
    text('Sol tık: hareket / birime tıkla: seç · 1: manga · 2: ambulans · F: ateş izni · Boşluk: duraklat · R: yeniden',
      18, view.h - 14, 12, PAL.dim, 'left');
  }

  function overlay(title, lines, color) {
    var cx = view.w / 2, cy = HUD_H + (view.h - HUD_H) / 2;
    var h = 70 + lines.length * 24;
    ctx.fillStyle = 'rgba(16,17,14,0.55)';
    ctx.fillRect(0, HUD_H, view.w, view.h - HUD_H);
    ctx.fillStyle = 'rgba(30,32,27,0.92)';
    ctx.fillRect(cx - 230, cy - h / 2, 460, h);
    ctx.fillStyle = color; ctx.fillRect(cx - 230, cy - h / 2, 460, 3);
    text(title, cx, cy - h / 2 + 36, 24, color, 'center', '800');
    lines.forEach(function (l, i) {
      text(l, cx, cy - h / 2 + 72 + i * 24, 14, i === lines.length - 1 ? PAL.dim : PAL.text, 'center');
    });
  }

  function drawOverlays(s) {
    setScreen();
    if (s.over === 'win') {
      var aliveW = s.soldiers.filter(function (u) { return u.hp > 0; }).length;
      overlay('İKMAL TAMAMLANDI', [
        'Sandık ' + s.cratesCollected + '/' + s.crates.length + ' · Asker ' + aliveW + '/' + s.soldiers.length +
          ' · Süre ' + fmtTime(s.time),
        'Kalan mermi ' + s.ammo + ' · Öldürülen ' + s.kills,
        'Yeniden başlamak için R'
      ], PAL.accent);
    } else if (s.over === 'lose') {
      overlay('BİRLİK DÜŞTÜ', [
        'Sandık ' + s.cratesCollected + '/' + s.crates.length + ' · Süre ' + fmtTime(s.time) + ' · Öldürülen ' + s.kills,
        'Yeniden başlamak için R'
      ], PAL.fireOff);
    } else if (s.paused) {
      // Haritayı kapatmayan ince şerit: duraklatmada emir verilebilir
      var bx = view.w / 2, by = HUD_H + PAD + 18;
      ctx.fillStyle = 'rgba(30,32,27,0.9)'; ctx.fillRect(bx - 190, by - 17, 380, 34);
      ctx.fillStyle = PAL.text; ctx.fillRect(bx - 190, by - 17, 380, 2);
      text('DURAKLATILDI · emir verebilirsin · Boşluk: devam', bx, by + 1, 13, PAL.text, 'center', '700');
    } else if (!s.started) {
      overlay('SON İKMAL', [
        'En az ' + C.CRATES_TO_WIN + ' sandığı topla, askerleri karavana geri getir.',
        'Mermi ortak ve az: ' + C.AMMO + '. Atış sesi zombileri çeker.',
        'Ambulans (2) yaralı mangayı ' + C.HEAL_TIME + ' sn yanında tutunca bir kez iyileştirir.',
        'Başlamak için haritaya sol tıkla'
      ], PAL.accent);
    }
  }

  // ---------- Döngü ----------
  function draw(dt) {
    setScreen();
    ctx.fillStyle = PAL.bg; ctx.fillRect(0, 0, view.w, view.h);
    drawSlab();
    drawGround(state, dt);
    drawObjects(state);
    drawFxOver(state);
    drawHud(state);
    drawOverlays(state);
  }

  function frame(now) {
    var dt = Math.min(0.1, Math.max(0, (now - last) / 1000));
    last = now; clock += dt;
    step(state, { type: 'tick', dt: dt });
    draw(dt);
    requestAnimationFrame(frame);
  }

  resize();
  requestAnimationFrame(frame);

  // Hata ayıklama için (isteğe bağlı)
  window.AoO = {
    get state() { return state; },
    worldToScreen: worldToScreen,
    screenToWorld: screenToWorld
  };
})();
