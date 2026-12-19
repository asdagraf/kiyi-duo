'use strict';
/*
 * Ashes of Order v0.1 — "Son İkmal"
 * Yalnızca oyun mantığı. Çizim, girdi ve DOM yok.
 *
 * Sözleşme:
 *   start([seed])        -> yeni oyun durumu
 *   step(state, action)  -> durumu yerinde günceller, state döndürür
 *     {type:'move', x, y, target} | {type:'tick', dt} | {type:'fire'} | {type:'pause'}
 *     target: 'squad' (varsayılan) | 'ambulance'
 */

var CONFIG = {
  // Harita
  MAP_WIDTH: 1200,
  MAP_HEIGHT: 800,

  // Askerler
  SOLDIER_COUNT: 4,
  SOLDIER_HP: 100,
  SOLDIER_SPEED: 60,          // px/sn
  SOLDIER_RADIUS: 7,
  FORMATION_GAP: 20,          // 2x2 formasyonda askerler arası mesafe
  AMMO: 14,                   // ortak mermi
  FIRE_RANGE: 170,            // px
  FIRE_INTERVAL: 1.0,         // asker başına atışlar arası sn
  HIT_CHANCE: 0.7,            // atış isabet olasılığı (ıska da mermi harcar)
  NOISE_RADIUS: 380,          // atış sesinin zombileri uyardığı yarıçap

  // Zombiler
  ZOMBIE_RADIUS: 8,
  FAST_SPEED: 82,             // px/sn (askerlerden hızlı)
  SLOW_SPEED: 34,
  WANDER_SPEED: 14,           // boşta gezinme hızı
  FAST_HP: 1,                 // isabet sayısı
  SLOW_HP: 2,
  FAST_RATIO: 0.35,           // hızlı zombi olasılığı (kalanı yavaş)
  ZOMBIE_DAMAGE: 10,
  ZOMBIE_ATTACK_INTERVAL: 1.0, // sn
  ZOMBIE_REACH: 17,           // saldırı mesafesi (merkezden merkeze)
  ZOMBIE_SIGHT: 160,          // askeri görüp kovalamaya başladığı mesafe
  ZOMBIE_LOSE_SIGHT: 300,     // kovalamayı bıraktığı mesafe
  ZOMBIE_START_COUNT: 10,
  CRATE_GUARDS: 2,           // başlangıç zombilerinden her sandığın yakınına konanlar
  ZOMBIE_CAP: 30,             // haritadaki en fazla zombi
  ZOMBIE_START_SAFE_DIST: 330, // başlangıç zombilerinin karavana en yakın mesafesi
  SPAWN_INTERVAL: 4,          // sn
  SPAWN_MIN: 1,
  SPAWN_MAX: 5,
  SPAWN_SAFE_DIST: 200,
  HUNTER_RETARGET: 3,         // kenardan gelenler birliğin yerini kaç sn'de bir yeniler       // kenarda doğan zombinin askerlere/karavana en yakın mesafesi

  // Sandıklar ve karavan
  CRATE_RADIUS: 45,           // toplama mesafesi
  CRATE_TIME: 2,              // toplam gereken sn
  CRATES_TO_WIN: 2,
  CRATE_POSITIONS: [[640, 130], [1070, 450], [560, 700]],
  CARAVAN_X: 110,
  CARAVAN_Y: 400,
  CARAVAN_RADIUS: 80,         // dönüş bölgesi

  // Mobil hastane (ambulans)
  AMBULANCE_X: 115,           // başlangıç: karavanın yanında
  AMBULANCE_Y: 475,
  AMBULANCE_SPEED: 78,        // askerlerden biraz hızlı
  HEAL_RANGE: 70,             // tüm yaşayan askerler bu mesafede olmalı
  HEAL_TIME: 3,               // kesintisiz sn
  HEAL_AMOUNT: 40,            // yaşayan her askere (en fazla SOLDIER_HP'ye kadar)
  MED_STOCK: 1,               // başlangıç tıbbi stok

  // Geri bildirim efektleri (sn)
  SHOT_FX_LIFE: 0.12,
  NOISE_FX_LIFE: 0.7,
  HIT_FX_LIFE: 0.35
};

var Rules = (function () {
  var C = CONFIG;

  function rand(s) { // mulberry32, durum içinde tohumlu
    var t = (s.seed = (s.seed + 0x6D2B79F5) | 0);
    t = Math.imul(t ^ (t >>> 15), t | 1);
    t ^= t + Math.imul(t ^ (t >>> 7), t | 61);
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  }
  function randInt(s, a, b) { return a + Math.floor(rand(s) * (b - a + 1)); }
  function dist(ax, ay, bx, by) { var dx = bx - ax, dy = by - ay; return Math.sqrt(dx * dx + dy * dy); }
  function clamp(v, a, b) { return v < a ? a : v > b ? b : v; }

  // (x,y)'yi hedefe doğru en fazla 'maxStep' kadar taşır; vardıysa true.
  function moveToward(o, tx, ty, maxStep) {
    var dx = tx - o.x, dy = ty - o.y, d = Math.sqrt(dx * dx + dy * dy);
    if (d <= maxStep || d === 0) { o.x = tx; o.y = ty; return true; }
    o.x += dx / d * maxStep; o.y += dy / d * maxStep;
    return false;
  }

  function fx(s, kind, props) {
    var e = { kind: kind, age: 0, life: props.life };
    for (var k in props) e[k] = props[k];
    s.fx.push(e);
  }

  function formationOffset(i) {
    var g = C.FORMATION_GAP;
    return { x: ((i % 2) - 0.5) * g, y: (Math.floor(i / 2) - 0.5) * g };
  }

  function aliveSoldiers(s) { return s.soldiers.filter(function (u) { return u.hp > 0; }); }

  function makeZombie(s, x, y) {
    var fast = rand(s) < C.FAST_RATIO;
    var z = {
      id: s.nextId++, kind: fast ? 'fast' : 'slow', x: x, y: y,
      hp: fast ? C.FAST_HP : C.SLOW_HP, maxHp: fast ? C.FAST_HP : C.SLOW_HP,
      state: 'idle', targetId: null, tx: x, ty: y,
      wanderTimer: rand(s) * 3, attackCd: 0, hitFlash: 0
    };
    s.zombies.push(z);
    return z;
  }

  function start(seed) {
    var s = {
      seed: (seed == null ? (Date.now() ^ 0x5bd1e995) : seed) | 0,
      time: 0, started: false, paused: false, over: null, // over: null | 'win' | 'lose'
      fireEnabled: true, ammo: C.AMMO, shotsFired: 0, kills: 0,
      soldiers: [], zombies: [], crates: [], fx: [],
      caravan: { x: C.CARAVAN_X, y: C.CARAVAN_Y, r: C.CARAVAN_RADIUS },
      cratesCollected: 0, spawnTimer: C.SPAWN_INTERVAL, moveTarget: null, nextId: 1,
      medStock: C.MED_STOCK,
      ambulance: { x: C.AMBULANCE_X, y: C.AMBULANCE_Y, tx: C.AMBULANCE_X, ty: C.AMBULANCE_Y,
        facing: 0, healTimer: 0, healing: false }
    };
    var hx = C.CARAVAN_X + 45, hy = C.CARAVAN_Y;
    for (var i = 0; i < C.SOLDIER_COUNT; i++) {
      var o = formationOffset(i);
      s.soldiers.push({
        id: s.nextId++, x: hx + o.x, y: hy + o.y, tx: hx + o.x, ty: hy + o.y,
        hp: C.SOLDIER_HP, maxHp: C.SOLDIER_HP, cooldown: 0, facing: 0, hitFlash: 0
      });
    }
    for (var c = 0; c < C.CRATE_POSITIONS.length; c++) {
      var p = C.CRATE_POSITIONS[c];
      s.crates.push({ id: s.nextId++, x: p[0], y: p[1], progress: 0, taken: false });
    }
    var m = 30, placed = 0, tries = 0;
    for (var g = 0; g < s.crates.length && placed < C.ZOMBIE_START_COUNT; g++) {
      for (var gi = 0; gi < C.CRATE_GUARDS && placed < C.ZOMBIE_START_COUNT; gi++) {
        var ang = rand(s) * Math.PI * 2, rr = 60 + rand(s) * 70;
        makeZombie(s, clamp(s.crates[g].x + Math.cos(ang) * rr, m, C.MAP_WIDTH - m),
          clamp(s.crates[g].y + Math.sin(ang) * rr, m, C.MAP_HEIGHT - m));
        placed++;
      }
    }
    while (placed < C.ZOMBIE_START_COUNT && tries < 1000) {
      tries++;
      var x = m + rand(s) * (C.MAP_WIDTH - 2 * m), y = m + rand(s) * (C.MAP_HEIGHT - 2 * m);
      if (dist(x, y, C.CARAVAN_X, C.CARAVAN_Y) < C.ZOMBIE_START_SAFE_DIST) continue;
      makeZombie(s, x, y);
      placed++;
    }
    return s;
  }

  function doMove(s, x, y, target) {
    if (s.over || typeof x !== 'number' || typeof y !== 'number' || x !== x || y !== y) return;
    if (target === 'ambulance') {
      var am = s.ambulance, mm = 20;
      am.tx = clamp(x, mm, C.MAP_WIDTH - mm); am.ty = clamp(y, mm, C.MAP_HEIGHT - mm);
      s.moveTarget = { x: am.tx, y: am.ty, target: 'ambulance' };
      s.started = true;
      return;
    }
    var r = C.SOLDIER_RADIUS;
    x = clamp(x, r + C.FORMATION_GAP / 2, C.MAP_WIDTH - r - C.FORMATION_GAP / 2);
    y = clamp(y, r + C.FORMATION_GAP / 2, C.MAP_HEIGHT - r - C.FORMATION_GAP / 2);
    var alive = aliveSoldiers(s);
    for (var i = 0; i < alive.length; i++) {
      var o = formationOffset(i);
      alive[i].tx = x + o.x; alive[i].ty = y + o.y;
    }
    s.moveTarget = { x: x, y: y, target: 'squad' };
    s.started = true;
  }

  // Ses: yarıçaptaki kovalamayan zombiler ses kaynağına yönelir.
  function makeNoise(s, x, y) {
    for (var i = 0; i < s.zombies.length; i++) {
      var z = s.zombies[i];
      if (z.hp <= 0 || z.state === 'chase') continue;
      if (dist(z.x, z.y, x, y) <= C.NOISE_RADIUS) { z.state = 'investigate'; z.tx = x; z.ty = y; }
    }
    fx(s, 'noise', { x: x, y: y, r: C.NOISE_RADIUS, life: C.NOISE_FX_LIFE });
  }

  function updateSoldiers(s, dt) {
    for (var i = 0; i < s.soldiers.length; i++) {
      var u = s.soldiers[i];
      if (u.hp <= 0) continue;
      if (u.hitFlash > 0) u.hitFlash = Math.max(0, u.hitFlash - dt);
      if (u.x !== u.tx || u.y !== u.ty) {
        if (!s.fireEnabled || u.cooldown <= 0) u.facing = Math.atan2(u.ty - u.y, u.tx - u.x);
        moveToward(u, u.tx, u.ty, C.SOLDIER_SPEED * dt);
      }
    }
  }

  function updateCrates(s, dt) {
    var alive = aliveSoldiers(s);
    for (var i = 0; i < s.crates.length; i++) {
      var c = s.crates[i];
      if (c.taken) continue;
      var near = alive.some(function (u) { return dist(u.x, u.y, c.x, c.y) <= C.CRATE_RADIUS; });
      if (!near) continue; // uzaklaşınca ilerleme korunur
      c.progress = Math.min(C.CRATE_TIME, c.progress + dt);
      if (c.progress >= C.CRATE_TIME) {
        c.taken = true; s.cratesCollected++;
        fx(s, 'pickup', { x: c.x, y: c.y, life: 0.8 });
      }
    }
  }

  function updateFire(s, dt) {
    for (var i = 0; i < s.soldiers.length; i++) {
      var u = s.soldiers[i];
      if (u.hp <= 0) continue;
      u.cooldown = Math.max(0, u.cooldown - dt);
      if (!s.fireEnabled || s.ammo <= 0 || u.cooldown > 0) continue;
      var best = null, bestD = C.FIRE_RANGE;
      for (var j = 0; j < s.zombies.length; j++) {
        var z = s.zombies[j];
        if (z.hp <= 0) continue;
        var d = dist(u.x, u.y, z.x, z.y);
        if (d <= bestD) { best = z; bestD = d; }
      }
      if (!best) continue;
      s.ammo--; s.shotsFired++;
      u.cooldown = C.FIRE_INTERVAL;
      u.facing = Math.atan2(best.y - u.y, best.x - u.x);
      var hit = rand(s) < C.HIT_CHANCE;
      var ang = hit ? 0 : (rand(s) - 0.5) * 0.5, ax = best.x - u.x, ay = best.y - u.y;
      fx(s, 'shot', { x: u.x, y: u.y, hit: hit, life: C.SHOT_FX_LIFE,
        x2: u.x + ax * Math.cos(ang) - ay * Math.sin(ang), y2: u.y + ax * Math.sin(ang) + ay * Math.cos(ang) });
      if (hit) { best.hp--; best.hitFlash = 0.15; }
      if (best.hp <= 0) { s.kills++; fx(s, 'death', { x: best.x, y: best.y, kind2: best.kind, life: 2.5 }); }
      makeNoise(s, u.x, u.y);
    }
    s.zombies = s.zombies.filter(function (z) { return z.hp > 0; });
  }

  function updateZombies(s, dt) {
    var alive = aliveSoldiers(s);
    var byId = {};
    alive.forEach(function (u) { byId[u.id] = u; });

    for (var i = 0; i < s.zombies.length; i++) {
      var z = s.zombies[i];
      if (z.hitFlash > 0) z.hitFlash = Math.max(0, z.hitFlash - dt);
      z.attackCd = Math.max(0, z.attackCd - dt);
      var speed = z.kind === 'fast' ? C.FAST_SPEED : C.SLOW_SPEED;

      // Görüş: en yakın canlı asker
      var near = null, nearD = Infinity;
      for (var k = 0; k < alive.length; k++) {
        var d = dist(z.x, z.y, alive[k].x, alive[k].y);
        if (d < nearD) { near = alive[k]; nearD = d; }
      }
      if (near && nearD <= C.ZOMBIE_SIGHT) { z.state = 'chase'; z.targetId = near.id; }

      if (z.state === 'chase') {
        var t = byId[z.targetId];
        if (!t || t.hp <= 0) { t = null; }
        else if (dist(z.x, z.y, t.x, t.y) > C.ZOMBIE_LOSE_SIGHT) { z.state = 'investigate'; z.tx = t.x; z.ty = t.y; t = null; }
        if (t) {
          var dt2 = dist(z.x, z.y, t.x, t.y);
          if (dt2 > C.ZOMBIE_REACH) {
            var dx = t.x - z.x, dy = t.y - z.y, step = Math.min(speed * dt, dt2 - C.ZOMBIE_REACH + 0.5);
            z.x += dx / dt2 * step; z.y += dy / dt2 * step;
          } else if (z.attackCd <= 0) {
            t.hp = Math.max(0, t.hp - C.ZOMBIE_DAMAGE); t.hitFlash = 0.2;
            z.attackCd = C.ZOMBIE_ATTACK_INTERVAL;
            fx(s, 'hit', { x: t.x, y: t.y, life: C.HIT_FX_LIFE });
          }
        } else if (z.state === 'chase') {
          z.state = 'idle'; z.wanderTimer = 0;
        }
      } else if (z.state === 'investigate') {
        if (z.hunter && alive.length && (z.retarget -= dt) <= 0) {
          z.retarget = C.HUNTER_RETARGET; z.tx = 0; z.ty = 0;
          alive.forEach(function (u) { z.tx += u.x / alive.length; z.ty += u.y / alive.length; });
        }
        if (moveToward(z, z.tx, z.ty, speed * dt)) { if (z.hunter) { z.retarget = 0; continue; } z.state = 'idle'; z.wanderTimer = 1 + rand(s) * 2; }
      } else { // idle: yavaşça gezinir
        z.wanderTimer -= dt;
        if (z.wanderTimer <= 0) {
          z.tx = clamp(z.x + (rand(s) - 0.5) * 240, 20, C.MAP_WIDTH - 20);
          z.ty = clamp(z.y + (rand(s) - 0.5) * 240, 20, C.MAP_HEIGHT - 20);
          z.wanderTimer = 3 + rand(s) * 4;
        }
        moveToward(z, z.tx, z.ty, C.WANDER_SPEED * dt);
      }
    }

    // Basit ayrışma: üst üste binmeyi önle
    var minD = C.ZOMBIE_RADIUS * 2;
    for (var a = 0; a < s.zombies.length; a++) {
      for (var b = a + 1; b < s.zombies.length; b++) {
        var za = s.zombies[a], zb = s.zombies[b];
        var ddx = zb.x - za.x, ddy = zb.y - za.y, dd = Math.sqrt(ddx * ddx + ddy * ddy);
        if (dd > 0 && dd < minD) {
          var push = (minD - dd) / 2;
          za.x -= ddx / dd * push; za.y -= ddy / dd * push;
          zb.x += ddx / dd * push; zb.y += ddy / dd * push;
        }
      }
    }
    for (var q = 0; q < s.zombies.length; q++) {
      var zz = s.zombies[q];
      zz.x = clamp(zz.x, 0, C.MAP_WIDTH); zz.y = clamp(zz.y, 0, C.MAP_HEIGHT);
    }
  }

  function spawnAtEdge(s) {
    var alive = aliveSoldiers(s);
    for (var tries = 0; tries < 12; tries++) {
      var edge = randInt(s, 0, 3), x, y;
      if (edge === 0) { x = rand(s) * C.MAP_WIDTH; y = 0; }
      else if (edge === 1) { x = C.MAP_WIDTH; y = rand(s) * C.MAP_HEIGHT; }
      else if (edge === 2) { x = rand(s) * C.MAP_WIDTH; y = C.MAP_HEIGHT; }
      else { x = 0; y = rand(s) * C.MAP_HEIGHT; }
      if (dist(x, y, C.CARAVAN_X, C.CARAVAN_Y) < C.SPAWN_SAFE_DIST) continue;
      if (alive.some(function (u) { return dist(x, y, u.x, u.y) < C.SPAWN_SAFE_DIST; })) continue;
      var z = makeZombie(s, x, y);
      // Birliğin kokusunu alır: doğduğu anda birliğin bulunduğu yere yönelir
      var cx = 0, cy = 0;
      alive.forEach(function (u) { cx += u.x; cy += u.y; });
      if (alive.length) { z.state = 'investigate'; z.tx = cx / alive.length; z.ty = cy / alive.length; }
      z.hunter = true; z.retarget = C.HUNTER_RETARGET;
      return true;
    }
    return false;
  }

  function updateSpawns(s, dt) {
    s.spawnTimer -= dt;
    while (s.spawnTimer <= 0) {
      s.spawnTimer += C.SPAWN_INTERVAL;
      var n = randInt(s, C.SPAWN_MIN, C.SPAWN_MAX);
      for (var i = 0; i < n && s.zombies.length < C.ZOMBIE_CAP; i++) spawnAtEdge(s);
    }
  }

  function updateFx(s, dt) {
    for (var i = 0; i < s.fx.length; i++) s.fx[i].age += dt;
    s.fx = s.fx.filter(function (e) { return e.age < e.life; });
  }

  function checkEnd(s) {
    var alive = aliveSoldiers(s);
    if (alive.length === 0) { s.over = 'lose'; s.paused = false; return; }
    if (s.cratesCollected >= C.CRATES_TO_WIN &&
        alive.every(function (u) { return dist(u.x, u.y, s.caravan.x, s.caravan.y) <= s.caravan.r; })) {
      s.over = 'win'; s.paused = false;
    }
  }

  function updateAmbulance(s, dt) {
    var am = s.ambulance;
    if (am.x !== am.tx || am.y !== am.ty) {
      am.facing = Math.atan2(am.ty - am.y, am.tx - am.x);
      moveToward(am, am.tx, am.ty, C.AMBULANCE_SPEED * dt);
    }
  }

  // Tedavi: yaralı yaşayan asker varken tüm yaşayan manga menzilde
  // kesintisiz HEAL_TIME kalırsa 1 stok harcanır. Koşul bozulursa sayaç sıfırlanır.
  function updateHeal(s, dt) {
    var am = s.ambulance, alive = aliveSoldiers(s);
    var wounded = alive.some(function (u) { return u.hp < u.maxHp; });
    var inRange = alive.length > 0 && alive.every(function (u) {
      return dist(u.x, u.y, am.x, am.y) <= C.HEAL_RANGE;
    });
    am.healing = s.medStock > 0 && wounded && inRange;
    if (!am.healing) { am.healTimer = 0; return; }
    am.healTimer += dt;
    if (am.healTimer < C.HEAL_TIME) return;
    s.medStock--;
    am.healTimer = 0; am.healing = false;
    alive.forEach(function (u) {
      var before = u.hp;
      u.hp = Math.min(u.maxHp, u.hp + C.HEAL_AMOUNT);
      fx(s, 'healed', { x: u.x, y: u.y, amount: u.hp - before, life: 1.2 });
    });
    fx(s, 'heal', { x: am.x, y: am.y, r: C.HEAL_RANGE, life: 0.9 });
  }

  function doTick(s, dt) {
    if (!s.started || s.paused || s.over) return;
    dt = +dt;
    if (!(dt > 0)) return;
    dt = Math.min(dt, 0.1);
    s.time += dt;
    updateFx(s, dt);
    updateSoldiers(s, dt);
    updateAmbulance(s, dt);
    updateCrates(s, dt);
    updateFire(s, dt);
    updateZombies(s, dt);
    updateHeal(s, dt);
    updateSpawns(s, dt);
    checkEnd(s);
  }

  function step(s, action) {
    if (!s || !action) return s;
    switch (action.type) {
      case 'move': doMove(s, action.x, action.y, action.target); break;
      case 'tick': doTick(s, action.dt); break;
      case 'fire': if (!s.over) s.fireEnabled = !s.fireEnabled; break;
      case 'pause': if (s.started && !s.over) s.paused = !s.paused; break;
    }
    return s;
  }

  return { start: start, step: step };
})();

var start = Rules.start;
var step = Rules.step;

if (typeof module !== 'undefined' && module.exports) {
  module.exports = { CONFIG: CONFIG, start: start, step: step };
}
