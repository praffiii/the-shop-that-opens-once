'use strict';
/* Fishing part, Si Gigi Batu: the deep-sea mythic. Neon's approved drawing
   (docs/superpowers/specs/2026-12-05-si-gigi-batu-art/) as Neon extended it for the animated mock
   (docs/superpowers/specs/2026-12-05-si-gigi-batu-animated-art/art.js, approved as mock v6): the same palette and
   shapes, now taking the values his motion passes through. Every beat is drawn on the fishing scene's 320 x 180 grid,
   in scene pixels. Writes under fish/ in game/Assets/Resources/Art, each a row of equal frames cropped to the frames'
   common box, with { w, h, frames, x, y } (x, y: the box's top-left in the scene, y negative above the frame):
   - gigi_head: the tall 3/4 head, one frame per [shut, gill] in `steps`, `corner` (the line's end in his jaw) per frame;
   - gigi_dorsal: the torn fin's shaded body, whole: the scene sinks it under its live waterline;
   - gigi_gaze: the full-frame eye, 4 rows taller each way for its bob: the pupil's steps (`pupil`), then the
     membrane's 14;
   - gigi_lobe: the crescent tail lobe, out of the sea, one frame per `angles` (radians about its pivot `pivot`),
     `hook`: where Father's hook hangs off it;
   - gigi_tooth: the card's icon, one tooth.
   What moves with time (his shadow under the sea, the waterlines, the collar and the wake of foam, spray, drips,
   the eye's runnels) is the scene's own, ported from the mock into FishingScene.Gigi.cs. */
(() => {
  const { canvas, png, json } = BAKE;
  const W = 320, H = 180, TOP_PAD = 64, EYE_PAD = 4;
  const C = (r, g, b) => 0x1000000 | r << 16 | g << 8 | b; // a colour; 0 is clear

  const INK = C(42, 27, 34), PUPIL = C(27, 16, 22), EYE_RIM = C(56, 40, 74);
  const SKIN_DEEP = C(66, 74, 118), SKIN_DARK = C(88, 98, 148), SKIN_MID = C(118, 130, 182), SKIN_LIGHT = C(156, 168, 214), SKIN_HI = C(202, 212, 240);
  const BELLY_SHADE = C(148, 156, 194), BELLY_MID = C(190, 196, 224), BELLY_LIGHT = C(226, 230, 244);
  const LAMP_WARM = C(232, 206, 160), LAMP_HI = C(255, 242, 192);
  const GUM_HI = C(242, 160, 180), GUM_MID = C(208, 112, 140), GUM_DARK = C(154, 68, 98), THROAT_MID = C(104, 46, 80), THROAT_DEEP = C(66, 30, 58);
  const TOOTH_HI = C(255, 250, 240), TOOTH_MID = C(234, 224, 202), TOOTH_SHADE = C(182, 174, 166), TOOTH_DEEP = C(128, 120, 134);
  const MEM_LIGHT = C(234, 238, 248), MEM_MID = C(186, 194, 224);
  const BRASS_HI = C(255, 240, 179), BRASS_MID = C(247, 207, 106), BRASS_DARK = C(168, 115, 47);
  const FOAM_HI = C(236, 242, 255), FOAM_MID = C(176, 192, 232), FOAM_SHADE = C(114, 130, 186);
  const SEA_MID = C(64, 74, 130), SEA_DARK = C(46, 55, 106), SUB_DARK = C(36, 44, 88);
  const SEA_CALM_2 = C(58, 68, 126), SEA_CALM_3 = C(49, 58, 112), SUB_CORE = C(28, 35, 74), SUB_EDGE = C(39, 48, 95);
  const SUB_ABYSS = C(13, 17, 42), SUB_DEEP = C(20, 25, 56);
  const EYE_DEPTH = C(40, 28, 54), EYE_GLOSS = C(70, 64, 104), MEM_SHADOW = C(152, 160, 200), MEM_RIM = C(216, 188, 208);

  const pyRound = v => { const f = Math.floor(v), d = v - f; return d > .5 ? f + 1 : d < .5 ? f : f % 2 === 0 ? f : f + 1; };
  const roundf = v => v >= 0 ? Math.floor(v + .5) : -Math.floor(-v + .5);
  const floorDiv = (a, b) => Math.floor(a / b);
  const clamp = (v, a = 0, b = 1) => Math.max(a, Math.min(b, v));
  const lerp = (a, b, k) => a + (b - a) * k;
  const layer = (h = H) => new Uint32Array(W * h);

  function fillPolygon(pts, h = H, yOff = 0) {
    const m = new Uint8Array(W * h), n = pts.length;
    const hline = (x0, y, x1) => {
      if (y < 0 || y >= h) return;
      if (x0 < 0) x0 = 0; else if (x0 >= W) return;
      if (x1 < 0) return; else if (x1 >= W) x1 = W - 1;
      for (let x = x0; x <= x1; x++) m[y * W + x] = 1;
    };
    if (!n) return m;
    const spts = yOff ? pts.map(([x, y]) => [x, y + yOff]) : pts;
    const edge = (x0, y0, x1, y1) => ({ xmin: Math.min(x0, x1), xmax: Math.max(x0, x1), ymin: Math.min(y0, y1), ymax: Math.max(y0, y1), x0, y0, dx: y0 === y1 ? 0 : Math.fround((x1 - x0) / (y1 - y0)) });
    const e = [];
    for (let i = 0; i < n - 1; i++) {
      const [x0, y0] = spts[i], [x1, y1] = spts[i + 1];
      if (y0 === y1 && i !== 0 && y0 === spts[i - 1][1]) {
        const last = e[e.length - 1];
        if (x1 > x0 && x0 > spts[i - 1][0]) { last.xmax = x1; continue; }
        if (x1 < x0 && x0 < spts[i - 1][0]) { last.xmin = x1; continue; }
      }
      e.push(edge(x0, y0, x1, y1));
    }
    if (spts[n - 1][0] !== spts[0][0] || spts[n - 1][1] !== spts[0][1]) e.push(edge(spts[n - 1][0], spts[n - 1][1], spts[0][0], spts[0][1]));
    let ymin = h - 1, ymax = 0;
    const table = [];
    for (const d of e) {
      ymin = Math.min(ymin, d.ymin); ymax = Math.max(ymax, d.ymax);
      if (d.ymin === d.ymax) { hline(d.xmin, d.ymin, d.xmax); continue; }
      table.push(d);
    }
    ymin = Math.max(ymin, 0); ymax = Math.min(ymax, h);
    const X = (d, y) => Math.fround((y - d.y0) * d.dx + d.x0);
    for (let y = ymin; y <= ymax; y++) {
      const xx = [];
      for (let i = 0; i < table.length; i++) {
        const cur = table[i];
        if (y < cur.ymin || y > cur.ymax) continue;
        xx.push(X(cur, y));
        if (y === cur.ymax && y < ymax) xx.push(xx[xx.length - 1]);
        else if ((y === cur.ymin || y === cur.ymax) && cur.dx !== 0) {
          for (let k = 0; k < i; k++) {
            const o = table[k];
            if ((y !== o.ymin && y !== o.ymax) || o.dx === 0) continue;
            const j = xx.length - 1;
            if (roundf(xx[j]) !== roundf(X(o, y))) continue;
            const off = y === cur.ymax ? -1 : 1, a = X(cur, y + off);
            if (y + off >= o.ymin && y + off <= o.ymax) {
              const b = X(o, y + off);
              if (xx[j] > Math.fround(a + 1) && xx[j] > Math.fround(b + 1)) xx[j] = roundf(Math.max(a, b)) + 1;
              else if (xx[j] < Math.fround(a - 1) && xx[j] < Math.fround(b - 1)) xx[j] = roundf(Math.min(a, b)) - 1;
              break;
            }
          }
        }
      }
      xx.sort((a, b) => a - b);
      for (let i = 1; i < xx.length; i += 2) {
        const f = xx[i - 1], g = xx[i];
        hline(f >= 0 ? Math.floor(f + .5) : -Math.floor(-f + .5), y, g >= 0 ? Math.ceil(g - .5) : -Math.ceil(-g - .5));
      }
    }
    return m;
  }
  const rev = a => a.slice().reverse();

  function catmullRom(pts, steps = 12) {
    const out = [], n = pts.length;
    for (let i = 0; i < n - 1; i++) {
      const p0 = pts[Math.max(0, i - 1)], p1 = pts[i], p2 = pts[i + 1], p3 = pts[Math.min(n - 1, i + 2)];
      for (let s = 0; s < steps; s++) {
        const t = s / steps, t2 = t * t, t3 = t2 * t;
        out.push([
          0.5 * ((2 * p1[0]) + (-p0[0] + p2[0]) * t + (2 * p0[0] - 5 * p1[0] + 4 * p2[0] - p3[0]) * t2 + (-p0[0] + 3 * p1[0] - 3 * p2[0] + p3[0]) * t3),
          0.5 * ((2 * p1[1]) + (-p0[1] + p2[1]) * t + (2 * p0[1] - 5 * p1[1] + 4 * p2[1] - p3[1]) * t2 + (-p0[1] + 3 * p1[1] - 3 * p2[1] + p3[1]) * t3),
        ]);
      }
    }
    out.push(pts[n - 1]);
    return out;
  }
  function curveLengths(c) {
    const cum = [0];
    for (let i = 1; i < c.length; i++) cum.push(cum[i - 1] + Math.hypot(c[i][0] - c[i - 1][0], c[i][1] - c[i - 1][1]));
    return cum;
  }
  function sampleArclen(c, cum, sDist) {
    const s = Math.max(0, Math.min(cum[cum.length - 1], sDist));
    let lo = 0, hi = cum.length - 1;
    while (lo + 1 < hi) { const mid = floorDiv(lo + hi, 2); if (cum[mid] <= s) lo = mid; else hi = mid; }
    const f = (s - cum[lo]) / Math.max(1e-6, cum[hi] - cum[lo]);
    const a = c[Math.max(0, lo - 2)], b = c[Math.min(c.length - 1, hi + 2)], tx = b[0] - a[0], ty = b[1] - a[1], L = Math.hypot(tx, ty) || 1;
    return [c[lo][0] * (1 - f) + c[hi][0] * f, c[lo][1] * (1 - f) + c[hi][1] * f, tx / L, ty / L];
  }
  function curveNormal(c, i, to) {
    const a = c[Math.max(0, i - 2)], b = c[Math.min(c.length - 1, i + 2)], tx = b[0] - a[0], ty = b[1] - a[1], L = Math.hypot(tx, ty) || 1;
    let nx = -ty / L, ny = tx / L;
    if ((to[0] - c[i][0]) * nx + (to[1] - c[i][1]) * ny < 0) { nx = -nx; ny = -ny; }
    return [nx, ny];
  }
  function offsetToward(c, dist, to, sign = 1) {
    const n = Math.max(1, c.length - 1);
    return c.map(([x, y], i) => { const [nx, ny] = curveNormal(c, i, to), d = dist(i / n) * sign; return [x + nx * d, y + ny * d]; });
  }

  // polar arc interpolation around pivot P: keeps jaw length rigid instead of squashing across the chord
  function arcPoint(pOpen, pShut, pivot, k) {
    const dx0 = pOpen[0] - pivot[0], dy0 = pOpen[1] - pivot[1];
    const dx1 = pShut[0] - pivot[0], dy1 = pShut[1] - pivot[1];
    const r0 = Math.hypot(dx0, dy0), r1 = Math.hypot(dx1, dy1);
    if (r0 < 1e-4 && r1 < 1e-4) return [pivot[0], pivot[1]];
    let a0 = Math.atan2(dy0, dx0), a1 = Math.atan2(dy1, dx1);
    let da = a1 - a0;
    while (da < 0) da += Math.PI * 2;
    if (da > Math.PI) da -= Math.PI * 2; // shortest arc (clockwise upward is ~+1.23 rad)
    const r = lerp(r0, r1, k), a = a0 + da * k;
    return [pivot[0] + r * Math.cos(a), pivot[1] + r * Math.sin(a)];
  }
  function rotPt([x, y], [px, py], ang) {
    const ca = Math.cos(ang), sa = Math.sin(ang), dx = x - px, dy = y - py;
    return [px + dx * ca - dy * sa, py + dx * sa + dy * ca];
  }

  function paper(h = H, yOff = 0) {
    const px = layer(h);
    const idx = (x, y) => (y + yOff) * W + x;
    const inB = (x, y) => x >= 0 && x < W && y + yOff >= 0 && y + yOff < h;
    const get = (x, y) => inB(x, y) ? px[idx(x, y)] : 0;
    const set = (x, y, c) => { if (inB(x, y)) px[idx(x, y)] = c; };
    const put = (x, y, c) => { const xi = pyRound(x), yi = pyRound(y); if (inB(xi, yi)) px[idx(xi, yi)] = c; };
    const mk = poly => fillPolygon(poly.map(([x, y]) => [pyRound(x), pyRound(y)]), h, yOff);
    function line(x0, y0, x1, y1, c, clip = null, thick = 1) {
      x0 = pyRound(x0); y0 = pyRound(y0); x1 = pyRound(x1); y1 = pyRound(y1);
      const dx = Math.abs(x1 - x0), dy = -Math.abs(y1 - y0), sx = x0 < x1 ? 1 : -1, sy = y0 < y1 ? 1 : -1;
      let err = dx + dy;
      for (;;) {
        for (let t = 0; t < thick; t++) {
          const yi = y0 + t;
          if (inB(x0, yi) && (!clip || clip[idx(x0, yi)])) px[idx(x0, yi)] = c;
        }
        if (x0 === x1 && y0 === y1) break;
        const e2 = 2 * err;
        if (e2 >= dy) { err += dy; x0 += sx; }
        if (e2 <= dx) { err += dx; y0 += sy; }
      }
    }
    const curve = (pts, c, clip = null) => { for (let i = 0; i < pts.length - 1; i++) line(pts[i][0], pts[i][1], pts[i + 1][0], pts[i + 1][1], c, clip); };
    function despeckle(m, colours, passes = 2) {
      for (let p = 0; p < passes; p++) {
        const snap = [];
        for (let y = 1; y < h - 1; y++) for (let x = 1; x < W - 1; x++) {
          const i = y * W + x;
          if (!m[i] || !colours.has(px[i])) continue;
          const count = new Map();
          for (let dx = -1; dx <= 1; dx++) for (let dy = -1; dy <= 1; dy++) if (dx || dy) { const c = px[(y + dy) * W + x + dx]; count.set(c, (count.get(c) || 0) + 1); }
          for (const [c, k] of count) if (k >= 5 && c !== px[i] && colours.has(c)) snap.push([i, c]);
        }
        for (const [i, c] of snap) px[i] = c;
      }
    }
    function airOutline(m, wl, xMin = 0, xMax = W) {
      const ink = [];
      for (let y = -yOff; y < h - yOff; y++) for (let x = xMin; x < xMax; x++) {
        if (m[idx(x, y)] || y >= wl(x)) continue;
        for (const [dx, dy] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) {
          const nx = x + dx, ny = y + dy;
          if (inB(nx, ny) && m[idx(nx, ny)] && ny < wl(nx)) { ink.push([x, y]); break; }
        }
      }
      for (const [x, y] of ink) set(x, y, INK);
    }
    function tooth(bx, by, dirX, dirY, length, halfW, hi, mid, shade, { root = null, chipped = false, curve = 0, full = null, allowedRoot = null, clip = null } = {}) {
      if (length < 1.2 || halfW < 0.4) return;
      const L = Math.hypot(dirX, dirY) || 1, ux = dirX / L, uy = dirY / L;
      let nx = -uy, ny = ux;
      if (nx > 0) { nx = -nx; ny = -ny; }
      const tipX = bx + ux * length - nx * curve, tipY = by + uy * length - ny * curve;
      const pl = [bx + nx * halfW, by + ny * halfW], pr = [bx - nx * halfW, by - ny * halfW];
      const pml = [bx + ux * (length * 0.42) + nx * (halfW * 0.64 - curve * 0.25), by + uy * (length * 0.42) + ny * (halfW * 0.64 - curve * 0.25)];
      const pmr = [bx + ux * (length * 0.42) - nx * (halfW * 0.56 + curve * 0.25), by + uy * (length * 0.42) - ny * (halfW * 0.56 + curve * 0.25)];
      const poly = chipped
        ? [pl, pml, [tipX + nx * 0.85, tipY + ny * 0.85], [tipX - ux * 2.3 - nx * 0.2, tipY - uy * 2.3 - ny * 0.2], pmr, pr]
        : [pl, pml, [tipX, tipY], pmr, pr];
      const mp = mk(poly), ys = poly.map(p => p[1]), xs = poly.map(p => p[0]);
      const y0 = Math.max(-yOff, Math.trunc(Math.min(...ys)) - 2), y1 = Math.min(h - yOff, Math.trunc(Math.max(...ys)) + 3);
      const x0 = Math.max(0, Math.trunc(Math.min(...xs)) - 2), x1 = Math.min(W, Math.trunc(Math.max(...xs)) + 3);
      if (root !== null) for (let y = y0; y < y1; y++) for (let x = x0; x < x1; x++) {
        const i = idx(x, y);
        if (mp[i] || (x - bx) * ux + (y - by) * uy >= 2 || !px[i]) continue;
        if (allowedRoot && !allowedRoot[i]) continue;
        if ([[1, 0], [-1, 0], [0, 1], [0, -1]].some(([dx, dy]) => inB(x + dx, y + dy) && mp[idx(x + dx, y + dy)])) px[i] = root;
      }
      for (let y = y0; y < y1; y++) for (let x = x0; x < x1; x++) {
        const i = idx(x, y);
        if (!mp[i] || (clip && !clip[i])) continue;
        const vx = x - bx, vy = y - by, along = vx * ux + vy * uy, across = vx * nx + vy * ny;
        const hw = Math.max(0.75, halfW * (1 - along / Math.max(1, length)));
        px[i] = along < 1 ? shade : across > hw * 0.22 ? hi : across < -hw * 0.26 ? shade : mid;
        if (full) full[i] = 1;
      }
    }
    return { px, idx, inB, get, set, put, mask: mk, line, curve, despeckle, airOutline, tooth };
  }

  /* ---- The jaws rise: open (shut=0), braced wider (shut<0), closing (0..1), closed (shut=1).
     gill: 0..1 continuous slit flare.
     tall: true draws into a W x (H + TOP_PAD) buffer covering y = -TOP_PAD..179 with his true arched back & shoulder.
     tall: false keeps exact 320 x 180 legacy output for Lama mode. ---- */
  function rise(shut = 0, gill = 0, tall = true) {
    const yOff = tall ? TOP_PAD : 0, bh = H + yOff;
    const { px, idx, inB, set, put, mask, line, despeckle, tooth } = paper(bh, yOff);
    const closed = shut >= 0.995;
    const PIVOT = [256, 75], FAR_PIVOT = [225, 70];

    // 2. the breaching silhouette
    const dorsalCtrl = tall
      ? [[168, 16], [182, 8], [206, 0], [236, -12], [272, -23], [308, -30], [344, -33]]
      : [[168, 16], [182, 8], [206, 0], [238, -8], [330, -10]];
    const dorsal = catmullRom(dorsalCtrl, 14);
    const snoutUnder = catmullRom([[168, 16], [171, 22], [179, 27], [187, 32]], 10);
    const upperLip = catmullRom([[187, 32], [206, 37], [225, 48], [242, 61], [256, 75]], 14);

    const LP_O = [[256, 75], [245, 90], [230, 100], [213, 103]];
    const LP_S = [[256, 75], [242, 61], [225, 48], [206, 37]];
    const CH_O = [[213, 103], [212, 108], [214, 114], [217, 121], [221, 130], [221, 140], [219, 150]];
    const CH_S = [[206, 37], [203, 44], [207, 52], [213, 62], [219, 78], [221, 104], [219, 150]];

    const lowerLipCtrl = tall
      ? LP_O.map((p, i) => i === 0 ? p : arcPoint(p, LP_S[i], PIVOT, shut))
      : LP_O.map((p, i) => [lerp(p[0], LP_S[i][0], shut), lerp(p[1], LP_S[i][1], shut)]);
    const lowerLip = catmullRom(lowerLipCtrl, 14);

    const chinCtrl = CH_O.map((p, i) => {
      if (!tall) return [lerp(p[0], CH_S[i][0], shut), lerp(p[1], CH_S[i][1], shut)];
      if (i === 0) return lowerLipCtrl[3];
      const lin = [lerp(p[0], CH_S[i][0], shut), lerp(p[1], CH_S[i][1], shut)];
      const arc = arcPoint(p, CH_S[i], PIVOT, shut);
      // upper chin swings rigidly with the mandible; lower throat skin stretches smoothly
      const w = i === 1 ? 0.85 : i === 2 ? 0.55 : i === 3 ? 0.25 : 0;
      return [lerp(lin[0], arc[0], w), lerp(lin[1], arc[1], w)];
    });
    const chin = catmullRom(chinCtrl, 10);

    const bodyM = mask([...dorsal, [344, 154], [219, 154], ...rev(chin), ...rev(lowerLip), ...rev(upperLip), ...rev(snoutUnder)]);
    const pecPoly = catmullRom([[292, 114], [308, 125], [322, 138], [324, 154], [288, 154]], 6);
    const pecM = mask(pecPoly);

    // 3/4 open mouth cavity
    const farUpper = catmullRom([[187, 32], [189, 38], [200, 46], [213, 58], [225, 70]], 12);
    const FL_O = [[225, 70], [219, 82], [213, 94], [213, 103]];
    const FL_S = [[225, 70], [213, 58], [200, 46], [189, 38]];
    const farLowerPts = FL_O.map((p, i) => {
      if (!tall) return [lerp(p[0], FL_S[i][0], shut), lerp(p[1], FL_S[i][1], shut)];
      if (i === 0) return p;
      const ap = arcPoint(p, FL_S[i], FAR_PIVOT, shut);
      if (i === 3 && !closed) {
        const meet = lowerLipCtrl[3];
        const bk = clamp((shut - 0.45) / 0.35);
        return [lerp(meet[0], ap[0], bk), lerp(meet[1], ap[1], bk)];
      }
      return ap;
    });
    if (!tall && !closed) farLowerPts[3] = lowerLip[lowerLip.length - 1];
    const farLower = catmullRom(farLowerPts, 12);

    const none = new Uint8Array(W * bh);
    const gapeM = closed ? none : mask([...upperLip, ...lowerLip, ...rev(farLower), ...rev(farUpper)]);
    const hingeM = shut > 0.55 ? none : mask(catmullRom([[218, 63], [225, 70], [221, 79], [224, 71], [220, 64]], 4));
    const full = new Uint8Array(W * bh);
    for (let i = 0; i < W * bh; i++) full[i] = bodyM[i] || gapeM[i] || pecM[i] || hingeM[i];
    const B = (x, y) => inB(x, y) && bodyM[idx(x, y)];
    const G = (x, y) => inB(x, y) && gapeM[idx(x, y)];

    const leftEdge = new Map(), dorsalY = new Map();
    for (let y = -yOff; y < H; y++) for (let x = 160; x < W; x++) if (B(x, y)) { leftEdge.set(y, x); break; }
    for (let x = 165; x < W; x++) for (let y = -yOff; y < H; y++) if (B(x, y)) { dorsalY.set(x, y); break; }

    // Precompute lower-lip Y per X so the pale chin countershading tracks the rising mandible cleanly
    const lipYByX = new Float32Array(W).fill(999);
    for (let i = 0; i < lowerLip.length - 1; i++) {
      const [x0, y0] = lowerLip[i], [x1, y1] = lowerLip[i + 1];
      const xa = Math.max(0, Math.floor(Math.min(x0, x1))), xb = Math.min(W - 1, Math.ceil(Math.max(x0, x1)));
      for (let x = xa; x <= xb; x++) {
        const f = Math.abs(x1 - x0) < 1e-4 ? 0.5 : clamp((x - x0) / (x1 - x0));
        const yy = lerp(y0, y1, f);
        if (yy < lipYByX[x]) lipYByX[x] = yy;
      }
    }

    // 3. curved sculptural bands: countershaded belly lit by the lamp, stone-blue back & arched shoulder
    const jawTip = lowerLipCtrl[3];
    for (let y = -yOff; y < H; y++) for (let x = 0; x < W; x++) {
      if (!B(x, y)) continue;
      let bellyX = 247 + 7.5 * Math.sin((y - 75) * 0.085), belly = false, c;
      if (!tall) {
        if (y < 78) belly = false;
        else if (y < 106) belly = x < 254 - 4 * (1 - (y - 78) / 28);
        else { bellyX += Math.max(0, y - 106) * 1.15; belly = x < bellyX; }
      } else {
        // Track the mandible's underside smoothly above y=78 when closing/closed, while matching open Neon frame at shut=0
        const chinCutX = 250 - Math.max(0, 78 - y) * 0.42;
        if (y < 78) {
          belly = shut > 0.02 && y >= lipYByX[x] - 0.5 && x < chinCutX;
          bellyX = chinCutX;
        } else if (y < 106) {
          bellyX = 254 - 4 * (1 - (y - 78) / 28);
          belly = x < bellyX;
        } else {
          bellyX += Math.max(0, y - 106) * 1.15;
          belly = x < bellyX;
        }
      }
      if (belly) {
        // Lamp illuminates the front rim of the chin/throat (tracking chin upward gently as jaw shuts)
        const lampY = lerp(103, 72, clamp(shut) * 0.72);
        const lamp = Math.hypot((x - 204) * 1.05, (y - lampY) * 0.85);
        const rim = x - (leftEdge.has(y) ? leftEdge.get(y) : x);
        if (lamp < 36 && y < 134 && rim < 4) c = rim < 2 && lamp < 28 ? LAMP_HI : LAMP_WARM;
        else if (lamp < 36 && y < 134 && rim < 9) c = BELLY_LIGHT;
        else {
          const fromEdge = bellyX - x;
          c = fromEdge > 16 ? BELLY_LIGHT : fromEdge > 6 ? BELLY_MID : BELLY_SHADE;
        }
        // Subtle shadow directly under the closed upper lip / chin seam
        if (tall && y < 78 && y - lipYByX[x] < 2.2) c = rim < 4 ? LAMP_WARM : BELLY_SHADE;
      } else {
        const dTop = dorsalY.has(x) ? dorsalY.get(x) : 0;
        const top = y - dTop;
        const ridge = 14 + Math.max(0, x - 172) * 0.34 + 0.0022 * Math.max(0, x - 190) ** 2, off = y - ridge;
        const backWrap = Math.max(0, (x - 244) * 0.65 - Math.max(0, y) * 0.32);
        const flank = Math.max(0, (x - 266) * 0.38 + Math.max(0, y - 82) * 0.25);
        let v = Math.abs(off) * 0.42 + backWrap * 0.95 + flank * 0.55;
        v -= 10.5 * Math.max(0, Math.min(1, (262 - x) / 34)) * Math.max(0, Math.min(1, (74 - Math.max(0, y)) / 28));
        if (tall && y < 10) {
          // Sculptural curved nape & shoulder shading above y=0, smoothly blended across y=-10..+10
          const shoulderWrap = Math.max(0, (x - 258) * 0.44);
          const vUpper = Math.max(0, top - 3) * 0.62 + shoulderWrap;
          const blend = clamp((10 - y) / 20);
          v = lerp(v, vUpper, blend);
        }
        c = v < 5.5 ? SKIN_LIGHT : v < 18 ? SKIN_MID : v < 33 ? SKIN_DARK : SKIN_DEEP;
        if (top <= 2 && x < 236) c = top <= 1 && x < 218 ? SKIN_HI : SKIN_LIGHT;
        else if (top <= 5 && x < 216) c = SKIN_LIGHT;
        else if (tall && x >= 236) {
          // Moonlight catch along the massive curved dorsal crest above the frame
          if (top <= 1 && x < 284) c = SKIN_HI;
          else if (top <= 3 && x < 316) c = SKIN_LIGHT;
          else if (top <= 6 && x < 292 && c !== SKIN_LIGHT) c = SKIN_MID;
        }
        if (x >= 252 && x <= 272 && y >= 72 && y <= 98) {
          const crease = (y - 75) - (x - 255) * 0.85;
          if (crease >= -2.5 && crease <= 3.5) c = crease < 0.8 ? SKIN_DEEP : SKIN_DARK;
        }
      }
      set(x, y, c);
    }
    despeckle(bodyM, new Set([SKIN_DEEP, SKIN_DARK, SKIN_MID, SKIN_LIGHT, BELLY_SHADE, BELLY_MID, BELLY_LIGHT]));

    for (let y = 112; y < 154; y++) for (let x = 286; x < W; x++) if (inB(x, y) && pecM[idx(x, y)]) {
      const e = (y - 114) - (x - 292) * 0.88;
      set(x, y, e < -3 ? SKIN_LIGHT : e < 7 ? SKIN_MID : e < 18 ? SKIN_DARK : SKIN_DEEP);
    }
    for (const [lx, ly] of snoutUnder) {
      const xi = pyRound(lx), yi = pyRound(ly);
      if (B(xi, yi)) { put(xi, yi, LAMP_WARM); if (B(xi, yi - 1)) put(xi, yi - 1, SKIN_LIGHT); }
    }

    // 4. the mouth's inside: vaulted palate, deep plum gullet, tongue
    for (let y = 60; y < 82; y++) for (let x = 214; x < 228; x++) if (inB(x, y) && hingeM[idx(x, y)] && !B(x, y)) set(x, y, SKIN_DEEP);
    for (let y = 28; y < 112; y++) for (let x = 180; x < 260; x++) {
      if (!G(x, y)) continue;
      const dx = (x - 236) / 19, dy = (y - 70) / 15, u = dx * 0.86 + dy * 0.51, v = -dx * 0.51 + dy * 0.86, d = Math.hypot(u, v * 1.08);
      set(x, y, d < 0.96 ? THROAT_DEEP : d < 1.65 ? THROAT_MID : y < 52 ? GUM_DARK : THROAT_MID);
    }
    if (!closed) {
      const tongueM = mask(catmullRom([[216, 100], [224, 88], [236, 82], [247, 81], [242, 93], [229, 101], [218, 103]], 8));
      const tTop = new Map(), T = (x, y) => inB(x, y) && tongueM[idx(x, y)] && G(x, y);
      for (let x = 214; x < 250; x++) for (let y = 78; y < 108; y++) if (T(x, y)) { tTop.set(x, y); break; }
      for (let y = 78; y < 108; y++) for (let x = 214; x < 250; x++) if (T(x, y)) set(x, y, y - (tTop.has(x) ? tTop.get(x) : y) <= 2 && x < 241 ? GUM_DARK : THROAT_MID);
    }

    // 5. far gums and far teeth (tuck cleanly as jaw closes, no pop at 0.45)
    const MOUTH = [233, 71];
    if (!closed) {
      const farUpIn = mask([...farUpper, ...rev(offsetToward(farUpper, t => 2.6 - 0.9 * t, MOUTH, 1))]);
      for (let y = 30; y < 74; y++) for (let x = 182; x < 228; x++) if (inB(x, y) && farUpIn[idx(x, y)] && G(x, y)) set(x, y, y < 38 ? GUM_MID : GUM_DARK);
      const farLowIn = mask([...farLower, ...rev(offsetToward(farLower, t => 2 + 0.6 * t, MOUTH, 1))]);
      for (let y = 36; y < 108; y++) for (let x = 186; x < 228; x++) if (inB(x, y) && farLowIn[idx(x, y)] && G(x, y)) set(x, y, GUM_DARK);
      const farScale = tall ? clamp(1 - (shut - 0.15) / 0.45) : (shut < 0.45 ? 1 : 0);
      if (farScale > 0.15) {
        const fuCum = curveLengths(farUpper), fuLen = fuCum[fuCum.length - 1];
        for (const [frac, length, hw, dx, dy] of [[0.44, 7.8, 2.3, -0.06, 1], [0.63, 6.8, 2.1, 0, 1], [0.80, 5.4, 1.7, 0.08, 1]]) {
          const [bx, by] = sampleArclen(farUpper, fuCum, frac * fuLen);
          tooth(bx + 1.4, by + 0.6, dx, dy, length * farScale, hw, TOOTH_MID, TOOTH_SHADE, TOOTH_DEEP, { root: THROAT_DEEP, full: shut > 0.05 ? null : full, allowedRoot: gapeM, clip: shut > 0.05 ? gapeM : null });
        }
        const flCum = curveLengths(farLower), flLen = flCum[flCum.length - 1];
        for (const [frac, length, hw, dx, dy] of [[0.35, 4.6, 1.5, 0.08, -1], [0.57, 5.6, 1.7, 0, -1], [0.77, 6.0, 1.8, -0.05, -1]]) {
          const [bx, by] = sampleArclen(farLower, flCum, frac * flLen);
          tooth(bx + 1.6, by - 0.4, dx, dy, length * farScale, hw, TOOTH_MID, TOOTH_SHADE, TOOTH_DEEP, { root: THROAT_DEEP, full: shut > 0.05 ? null : full, allowedRoot: gapeM, clip: shut > 0.05 ? gapeM : null });
        }
      }
    }

    // 6. near gums & skinned lower jaw (smooth transition, no pop at shut=0.6)
    const gumScale = tall ? clamp(1 - (shut - 0.62) / 0.36) : (closed ? 0 : 1);
    const uFold = mask([...offsetToward(upperLip, t => 1.9 * (1 - 0.3 * t), MOUTH, -1), ...rev(upperLip)]);
    const uGum = mask([...upperLip, ...rev(offsetToward(upperLip, t => 4.8 * gumScale * (1 - 0.48 * t), MOUTH, 1))]);
    const uTop = mask([...upperLip, ...rev(offsetToward(upperLip, t => 1.5 * gumScale * (1 - 0.30 * t), MOUTH, 1))]);
    const uMid = mask([...upperLip, ...rev(offsetToward(upperLip, t => 3.3 * gumScale * (1 - 0.42 * t), MOUTH, 1))]);
    for (let y = 28; y < 82; y++) for (let x = 182; x < 262; x++) {
      if (!inB(x, y)) continue;
      const i = idx(x, y);
      if (uFold[i] && B(x, y)) set(x, y, SKIN_DEEP);
      if (uGum[i] && (G(x, y) || B(x, y)) && gumScale > 0.05) set(x, y, uTop[i] ? (x > 224 ? GUM_DARK : GUM_MID) : uMid[i] && x >= 190 && x < 236 ? GUM_HI : x < 244 ? GUM_MID : GUM_DARK);
    }
    for (let i = 0; i < upperLip.length - 1; i++) line(upperLip[i][0], upperLip[i][1], upperLip[i + 1][0], upperLip[i + 1][1], SKIN_DEEP);

    // Lower jaw roll always offsets INTO the lower jaw body (down-left away from upper lip), widening cleanly as jaw closes
    const lRollW = lerp(1.8, 3.0, clamp(shut));
    const lRollRef = [220, 12]; // above/outside upper jaw -> sign=1 pushes down-left into chin body consistently!
    const lRoll = tall
      ? mask([...lowerLip, ...rev(offsetToward(lowerLip, () => lRollW, lRollRef, -1))])
      : mask([...offsetToward(lowerLip, () => shut > 0.6 ? 3 : 1.8, MOUTH, shut > 0.6 ? 1 : -1), ...rev(lowerLip)]);
    const lGum = closed ? none : mask([...lowerLip, ...rev(offsetToward(lowerLip, t => (2.8 + 0.8 * t) * gumScale, MOUTH, 1))]);
    for (let y = 30; y < 116; y++) for (let x = 182; x < 262; x++) {
      if (!inB(x, y)) continue;
      const i = idx(x, y);
      if (lRoll[i] && B(x, y)) set(x, y, x < 222 ? LAMP_WARM : x < 238 ? BELLY_LIGHT : x < 248 ? BELLY_MID : BELLY_SHADE);
      if (lGum[i] && G(x, y) && gumScale > 0.05) set(x, y, x < 244 ? GUM_MID : GUM_DARK);
    }
    if (!closed && (!tall || shut < 0.65)) {
      for (let i = 0; i < lowerLip.length - 1; i++) {
        const [x0, y0] = lowerLip[i], [x1, y1] = lowerLip[i + 1];
        line(x0, y0, x1, y1, x0 < 224 ? GUM_DARK : x0 < 246 ? BELLY_SHADE : SKIN_DARK);
      }
    }
    for (let dy = -2; dy < 3; dy++) for (let dx = -4; dx < 1; dx++) if (G(254 + dx, 75 + dy)) set(254 + dx, 75 + dy, dx > -2 ? THROAT_DEEP : THROAT_MID);

    // 7. stone teeth: draw LOWER near teeth FIRST (tucking cleanly inside gapeM as jaw closes), then UPPER fangs on top!
    const jawTurn = shut * 1.18;
    const turn = (dx, dy) => [dx * Math.cos(jawTurn) - dy * Math.sin(jawTurn), dx * Math.sin(jawTurn) + dy * Math.cos(jawTurn)];
    const lCum = curveLengths(lowerLip), lLen = lCum[lCum.length - 1];
    const lowerToothScale = tall ? clamp(1 - (shut - 0.38) / 0.46) : (closed ? 0 : 1);
    if (lowerToothScale > 0.12 && !closed) {
      [[8.5, 4.0, 1.4, -0.48, -0.88, 0.0], [15.2, 5.2, 1.7, -0.43, -0.90, 0.1], [22.2, 6.4, 1.9, -0.38, -0.92, 0.2], [29.4, 7.4, 2.1, -0.33, -0.94, 0.2],
        [36.8, 8.2, 2.3, -0.27, -0.96, 0.2], [44.2, 8.4, 2.4, -0.20, -0.98, 0.1], [51.0, 7.4, 2.1, -0.12, -0.99, 0.0]]
        .forEach(([s, length, hw, dx, dy, curve], idxT) => {
          const sScaled = s * (lLen / 54.0);
          let [bx, by, tx, ty] = sampleArclen(lowerLip, lCum, sScaled);
          let nx = -ty, ny = tx;
          if ((MOUTH[0] - bx) * nx + (MOUTH[1] - by) * ny < 0) { nx = -nx; ny = -ny; }
          const [rdx, rdy] = turn(dx, dy);
          // gently align closing lower teeth toward the palate so tips never spike sideways
          const bdx = tall ? lerp(rdx, nx, clamp(shut) * 0.35) : rdx;
          const bdy = tall ? lerp(rdy, ny, clamp(shut) * 0.35) : rdy;
          const inset = 1.9 * clamp(1 - shut * 0.35);
          tooth(bx + nx * inset, by + ny * inset, bdx, bdy, length * lowerToothScale, hw * lerp(1, 0.85, clamp(shut)),
            idxT >= 4 ? LAMP_HI : TOOTH_HI, idxT >= 5 ? LAMP_WARM : TOOTH_MID, TOOTH_SHADE,
            { root: shut > 0.5 ? null : GUM_DARK, curve, full: shut > 0.05 ? null : full, allowedRoot: gapeM, clip: shut > 0.05 ? gapeM : null });
        });
    }

    // Near upper fangs drawn LAST so they cleanly overhang the closing & closed mandible
    const uCum = curveLengths(upperLip), uLen = uCum[uCum.length - 1];
    [[7.2, 11.6, 3.7, -0.22, 0.97, false, 0.3], [16.6, 11.2, 3.5, -0.28, 0.96, true, 0.4], [25.6, 10.2, 3.3, -0.35, 0.94, false, 0.4], [34.2, 9.2, 3.0, -0.42, 0.91, false, 0.4],
      [42.4, 8.0, 2.7, -0.48, 0.88, false, 0.3], [50.0, 6.8, 2.4, -0.54, 0.84, false, 0.2], [57.0, 5.6, 2.0, -0.59, 0.81, false, 0.1], [63.2, 4.5, 1.6, -0.63, 0.78, false, 0.0]]
      .forEach(([s, length, hw, dx, dy, chipped, curve], idxT) => {
        let [bx, by, tx, ty] = sampleArclen(upperLip, uCum, s), nx = -ty, ny = tx;
        if ((MOUTH[0] - bx) * nx + (MOUTH[1] - by) * ny < 0) { nx = -nx; ny = -ny; }
        const inset = 3 * (1 - 0.52 * (s / uLen));
        tooth(bx + nx * inset, by + ny * inset, dx, dy, length, hw, idxT === 0 ? LAMP_HI : TOOTH_HI, TOOTH_MID, TOOTH_SHADE,
          { root: closed ? SKIN_DEEP : GUM_DARK, chipped, curve, full, allowedRoot: closed ? bodyM : gapeM });
      });

    // 8. deep-set eye under heavy angled brow
    const ecx = 223, ecy = 30;
    for (let dx = -8; dx < 10; dx++) {
      const slope = pyRound(-dx * 0.24 - 1.2 * Math.cos(dx / 9 * Math.PI * 0.5));
      put(ecx + dx, ecy - 4 + slope, dx >= -3 && dx <= 4 ? SKIN_HI : SKIN_LIGHT);
      put(ecx + dx, ecy - 3 + slope, dx < 4 ? SKIN_LIGHT : SKIN_MID);
      put(ecx + dx, ecy - 2 + slope, SKIN_DARK);
      put(ecx + dx, ecy - 1 + slope, SKIN_DEEP);
    }
    for (let dy = -2; dy < 4; dy++) for (let dx = -4; dx < 5; dx++) {
      const u = (dx * 0.94 + dy * 0.34) / 4.2, v = (-dx * 0.34 + dy * 0.94) / 2.7, d2 = u * u + v * v;
      if (d2 > 1.32 || dy < -1.6 - dx * 0.22) continue;
      if (d2 > 0.90) put(ecx + dx, ecy + dy, INK);
      else { const mem = 0.32 * dx + 1.45; put(ecx + dx, ecy + dy, dy >= mem ? (dy < mem + 0.9 ? MEM_MID : MEM_LIGHT) : d2 > 0.65 ? EYE_RIM : PUPIL); }
    }
    put(ecx - 2, ecy, LAMP_HI);
    for (let dx = -4; dx < 5; dx++) put(ecx + dx, ecy + 4 - pyRound(dx * 0.15), SKIN_DARK);

    // 9. nostril, five curved gill slits (continuous 0..1 flare), old healed scars (including upper nape scar)
    line(181, 20, 187, 22, INK); line(182, 19, 187, 21, SKIN_DEEP); line(182, 22, 186, 23, SKIN_LIGHT);
    for (let g = 0; g < 5; g++) {
      const gx0 = 272 + g * 8, gy0 = 81 + g * 5, glen = 24 - Math.abs(g - 2) * 2;
      for (let k = 0; k < glen; k++) {
        const t = k / Math.max(1, glen - 1), xi = pyRound(gx0 - Math.sin(t * Math.PI) * 3.8 - t * 4.5), yi = pyRound(gy0 + k * 0.95);
        if (B(xi, yi)) {
          const open = gill * Math.sin(t * Math.PI);
          const lift = open > 0.65 ? 2 : open > 0.3 ? 1 : 0;
          put(xi - 1 - lift, yi, open > 0.6 && g < 3 ? SKIN_HI : g < 3 ? SKIN_LIGHT : SKIN_MID);
          if (lift >= 2) put(xi - 2, yi, SKIN_LIGHT);
          put(xi, yi, t > 0.14 && t < 0.86 ? INK : SKIN_DEEP);
          if (open > 0.48) put(xi - 1, yi, t > 0.22 && t < 0.78 ? THROAT_DEEP : SKIN_DEEP);
          if (t > 0.1 && t < 0.9) put(xi + 1, yi, open > 0.22 ? INK : SKIN_DEEP);
          if (open > 0.22 && t > 0.12 && t < 0.88) put(xi + 2, yi, SKIN_DEEP);
        }
      }
    }
    const scars = [
      [[246, 36], [258, 42], [271, 47], [282, 50]],
      [[252, 43], [262, 48], [272, 52]],
      [[234, 118], [243, 123], [253, 127]],
    ];
    if (tall) scars.push([[252, -9], [268, -4], [286, 0], [302, 2]], [[276, -16], [292, -12], [308, -9]]);
    for (const sc of scars)
      for (const [sx, sy] of catmullRom(sc, 24)) {
        const xi = pyRound(sx), yi = pyRound(sy);
        if (B(xi, yi)) { put(xi, yi, yi < 60 ? SKIN_LIGHT : BELLY_LIGHT); put(xi, yi + 1, yi < 60 ? SKIN_DARK : BELLY_SHADE); }
      }

    // 10. 1 px ink outline round the entire silhouette (including tall arched back!)
    for (let y = -yOff; y < 150; y++) for (let x = 0; x < W; x++)
      if (!full[idx(x, y)] && [[1, 0], [-1, 0], [0, 1], [0, -1]].some(([dx, dy]) => inB(x + dx, y + dy) && full[idx(x + dx, y + dy)])) set(x, y, INK);
    for (let i = 0; i < pecPoly.length - 1; i++) {
      const [x0, y0] = pecPoly[i], [x1, y1] = pecPoly[i + 1];
      if (y0 < 148 && x0 < 318) line(x0, y0, x1, y1, SKIN_DEEP);
    }

    for (const [rx, ry, rlen] of [[242, 46, 5], [262, 62, 6], [274, 114, 7], [250, 114, 7]])
      for (let k = 0; k < rlen; k++) if (B(rx, ry + k)) put(rx, ry + k, k < 2 ? SKIN_HI : SKIN_LIGHT);
    return px;
  }

  /* ---- Wave collar round him, apart from the head so the head can move in it.
     Returns { px, topY } (or just px if raw) so compositor can clip the head cleanly behind the live waterline! ---- */
  function collar(f = 0, boil = 0) {
    const { px, set, put, mask } = paper();
    const subM = mask([[214, 146], [320, 144], [320, 178], [262, 178], [255, 162], [222, 161], [214, 152]]);
    for (let y = 145; y < H; y++) for (let x = 212; x < W; x++) {
      if (!subM[y * W + x] || (y >= 164 && x < 258)) continue;
      set(x, y, y % 4 === 0 && (floorDiv(x, 5) + y) % 3 === 0 ? SEA_MID : y % 2 === 0 && x < 248 ? SEA_DARK : SUB_DEEP);
    }
    const heave = (x, y, k) => [x, y + 1.5 * Math.sin(f * 2.6 + k * 1.7) - boil * (9 + 4.5 * Math.sin(k * 2.1 + f * 5.2))];
    const waveM = mask([...catmullRom([[204, 150], [210, 143], [218, 137], [228, 136], [240, 137], [256, 133], [274, 141], [292, 135], [310, 142], [320, 138]].map(([x, y], k) => heave(x, y, k)), 8),
      ...catmullRom([[320, 156], [294, 158], [264, 156], [238, 158], [214, 154], [200, 151]], 8)]);
    const wTop = new Map();
    for (let x = 198; x < W; x++) for (let y = 92; y < 162; y++) if (waveM[y * W + x]) { wTop.set(x, y); break; }
    for (let y = 92; y < 162; y++) for (let x = 198; x < W; x++) {
      if (!waveM[y * W + x]) continue;
      const d = y - (wTop.has(x) ? wTop.get(x) : y), nearLamp = x < 226 && d < 4, billow = Math.trunc(2.4 * Math.sin(x * 0.22 - f * 3.3));
      set(x, y, d < 2 ? (nearLamp ? LAMP_HI : FOAM_HI) : d < 5 + Math.max(0, billow) ? (nearLamp && d === 2 ? LAMP_WARM : FOAM_MID) : d < 10 + billow ? FOAM_SHADE
        : y % 2 === 0 && (x + y * 5 + Math.floor(f * 6)) % 9 < 4 ? FOAM_SHADE : y % 3 === 0 && (x + y * 3 - Math.floor(f * 4)) % 11 < 3 ? FOAM_MID : SEA_MID);
    }
    const j = Math.floor(f * 5);
    foamPockets(put, [[217, 139, 5], [229, 138, 6], [255, 138, 7], [275, 146, 6], [293, 141, 7], [311, 147, 5]].map(([x, y, w], k) => [x + ((j + k) % 3) - 1, y - Math.round(boil * 7), w]));
    for (const [sx, sy, vx, vy, count, warm] of [[214, 122, -1.6, -2.5, 7, true], [219, 120, -0.8, -2.8, 6, true], [209, 134, -1.9, -1.5, 5, true], [288, 134, 1.2, -2.4, 5, false]]) {
      for (let i = 0; i < count; i++) {
        const t = (i * 0.9 + f * 2.2) % (count * 0.9), dx = sx + vx * t, dy = sy - boil * 4 + vy * t + 0.24 * t * t;
        put(dx, dy, warm ? (i < 3 ? LAMP_HI : LAMP_WARM) : i < 3 ? FOAM_HI : FOAM_MID);
        if (i < 2) put(dx + 1, dy, warm ? LAMP_WARM : FOAM_MID);
      }
    }
    foamRings(put, [[208, 156, 14], [242, 160, 20], [286, 161, 18], [272, 167, 16], [304, 171, 14]].map(([x, y, w]) => [x + Math.round(Math.sin(f * 1.3 + y) * 2), y, w]), (rx, ry, w) => ry >= 164 && rx - floorDiv(w, 2) < 258);
    return px;
  }

  function foamPockets(put, pockets) {
    for (const [fx, fy, fw] of pockets) for (let dx = floorDiv(-fw, 2); dx < floorDiv(fw, 2) + 1; dx++) {
      put(fx + dx, fy, Math.abs(dx) < floorDiv(fw, 3) ? FOAM_HI : FOAM_MID);
      if (Math.abs(dx) < floorDiv(fw, 2)) put(fx + dx, fy + 1, FOAM_MID);
    }
  }
  function foamRings(put, rings, skip) {
    for (const [rx, ry, w] of rings) {
      if (skip(rx, ry, w)) continue;
      for (let dx = floorDiv(-w, 2); dx < floorDiv(w, 2) + 1; dx++)
        if (Math.abs(dx) > floorDiv(w, 2) - 2 || dx % 3 !== 0) put(rx + dx, ry, Math.abs(dx) < floorDiv(w, 3) ? FOAM_MID : FOAM_SHADE);
    }
  }
  const inHudBar = (x, y) => y >= 165 && x >= 66 && x <= 253;

  /* ---- Legacy fin(f, sink) kept intact for Lama mode ---- */
  function fin(f = 0, sink = 0) {
    const dn = ([x, y]) => [x, y + sink];
    const { px, put, mask, curve, despeckle, airOutline } = paper();
    const finPoly = [
      ...catmullRom([[250, 134], [257, 121], [266, 106], [276, 92], [287, 81], [292, 80]].map(dn), 14),
      ...catmullRom([[292, 80], [294, 87], [295, 96]].map(dn), 8),
      ...[[295, 96], [288, 100], [280, 105], [288, 108], [297, 112]].map(dn),
      ...catmullRom([[297, 112], [301, 121], [309, 131]].map(dn), 8),
      [310, 136 + sink], [248, 136 + sink],
    ];
    const fm = mask(finPoly), F = (x, y) => fm[y * W + x];
    const wl = x => 132.5 - 1.6 * Math.sin((x - 248) * 0.11) - (x - 248) * 0.045;
    for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) if (y > wl(x) + 2) fm[y * W + x] = 0;
    const lead = new Map(), right = new Map();
    for (let y = 77; y < H; y++) for (let x = 246; x < 314; x++) if (F(x, y)) { if (!lead.has(y)) lead.set(y, x); right.set(y, x); }
    for (let y = 77; y < 137; y++) for (let x = 246; x < 314; x++) {
      if (!F(x, y) || y > wl(x) + 2) continue;
      const lx = lead.has(y) ? lead.get(y) : x, rx = right.has(y) ? right.get(y) : x;
      const frac = (x - lx) / Math.max(1, rx - lx), fromLead = x - lx, ht = Math.max(0, Math.min(1, (y - sink - 80) / 52));
      const shade = frac * 1.15 + ht * 0.25 - 0.16 * Math.sin(ht * Math.PI);
      let c = fromLead <= 1.2 && y - sink < 126 ? (y - sink > 113 && x < 264 ? LAMP_WARM : SKIN_HI) : fromLead <= 4.5 && shade < 0.44 ? SKIN_LIGHT
        : shade < 0.48 ? SKIN_LIGHT : shade < 0.78 ? SKIN_MID : shade < 1.05 ? SKIN_DARK : SKIN_DEEP;
      if (y - sink > 112 && rx - x <= 3) c = SKIN_DEEP;
      px[y * W + x] = c;
    }
    despeckle(fm, new Set([SKIN_DEEP, SKIN_DARK, SKIN_MID, SKIN_LIGHT, SKIN_HI]));
    curve([[294, 97], [287, 100], [280, 105], [287, 108], [296, 112]].map(([x, y]) => [x - 1, y + sink]), SKIN_LIGHT, fm);
    for (const sc of [catmullRom([[266, 114], [274, 110], [281, 106]].map(dn), 10), catmullRom([[272, 121], [283, 117], [293, 114]].map(dn), 10)]) {
      curve(sc, SKIN_LIGHT, fm);
      curve(sc.map(([x, y]) => [x, y + 1]), SKIN_DEEP, fm);
    }
    for (const [rx, ry0, rlen] of [[284, 86, 6], [275, 99, 7], [288, 114, 6]])
      for (let k = 0, ry = ry0 + sink; k < rlen; k++) if (ry + k >= 0 && ry + k < H && F(rx, ry + k) && ry + k < wl(rx) - 2) put(rx, ry + k, k < 2 ? SKIN_HI : SKIN_LIGHT);
    airOutline(fm, x => wl(x) - 1.5, 244, 314);
    const wm = mask([...catmullRom([[237, 134], [244, 128], [252, 125], [261, 130], [272, 129], [286, 130], [301, 127], [312, 128], [320, 126]], 8),
      ...catmullRom([[320, 140], [300, 140], [282, 138], [264, 138], [248, 137], [236, 135]], 8)]);
    const top = new Map();
    for (let x = 234; x < W; x++) for (let y = 122; y < 144; y++) if (wm[y * W + x]) { top.set(x, y); break; }
    for (let y = 122; y < 144; y++) for (let x = 234; x < W; x++) {
      if (!wm[y * W + x]) continue;
      const d = y - (top.has(x) ? top.get(x) : y);
      px[y * W + x] = d < 2 ? FOAM_HI : d < 4 + (x < 258 ? 1 : 0) ? FOAM_MID : d < 7 ? FOAM_SHADE : (x + y * 3) % 7 < 3 ? FOAM_SHADE : SEA_MID;
    }
    for (const [x0, y0, length, col] of [[244, 139, 16, FOAM_MID], [270, 141, 24, FOAM_SHADE], [294, 143, 26, FOAM_MID], [278, 125, 20, FOAM_SHADE], [300, 123, 20, FOAM_MID], [286, 148, 34, FOAM_SHADE]])
      for (let k = 0; k < length; k++) if ((k + Math.floor(2 * f)) % 6 !== 4) put(x0 + k, y0 + Math.trunc(k * 0.05), col);
    for (const [sx, sy, vx, vy, count] of [[248, 125, -1.6, -2.1, 5], [253, 122, -0.9, -2.5, 4], [242, 129, -1.8, -1.3, 4]])
      for (let i = 0; i < count; i++) { const t = i * 0.9 + (f * 0.3) % 2.7; if (sink < 30) put(sx + vx * t, sy + vy * t + 0.25 * t * t, i < 2 ? FOAM_HI : FOAM_MID); }
    for (const [rx, ry, rlen] of [[277, 89, 5], [291, 102, 4], [262, 114, 4]])
      for (let k = 0; k < rlen; k++) { const yy = ry + sink + (2 * f) % 6 + k; if (yy < wl(rx) - 1) put(rx - floorDiv(k, 3), yy, k < 2 ? FOAM_HI : FOAM_MID); }
    return px;
  }

  /* ---- Smooth 1px-precision dynamic fin for Baru mode: precomputed shaded fin + live waterline clip & collapsing wake ---- */
  let _finCache = null;
  function getFinCache() {
    if (_finCache) return _finCache;
    const { px, mask, curve, despeckle, put } = paper();
    const finPoly = [
      ...catmullRom([[250, 134], [257, 121], [266, 106], [276, 92], [287, 81], [292, 80]], 14),
      ...catmullRom([[292, 80], [294, 87], [295, 96]], 8),
      [295, 96], [288, 100], [280, 105], [288, 108], [297, 112],
      ...catmullRom([[297, 112], [301, 121], [309, 131]], 8),
      [310, 140], [248, 140],
    ];
    const fm = mask(finPoly), F = (x, y) => fm[y * W + x];
    const lead = new Map(), right = new Map();
    for (let y = 77; y < 142; y++) for (let x = 246; x < 314; x++) if (F(x, y)) { if (!lead.has(y)) lead.set(y, x); right.set(y, x); }
    for (let y = 77; y < 142; y++) for (let x = 246; x < 314; x++) {
      if (!F(x, y)) continue;
      const lx = lead.has(y) ? lead.get(y) : x, rx = right.has(y) ? right.get(y) : x;
      const frac = (x - lx) / Math.max(1, rx - lx), fromLead = x - lx, ht = clamp((y - 80) / 52);
      const shade = frac * 1.15 + ht * 0.25 - 0.16 * Math.sin(ht * Math.PI);
      let c = fromLead <= 1.2 && y < 126 ? (y > 113 && x < 264 ? LAMP_WARM : SKIN_HI) : fromLead <= 4.5 && shade < 0.44 ? SKIN_LIGHT
        : shade < 0.48 ? SKIN_LIGHT : shade < 0.78 ? SKIN_MID : shade < 1.05 ? SKIN_DARK : SKIN_DEEP;
      if (y > 112 && rx - x <= 3) c = SKIN_DEEP;
      px[y * W + x] = c;
    }
    despeckle(fm, new Set([SKIN_DEEP, SKIN_DARK, SKIN_MID, SKIN_LIGHT, SKIN_HI]));
    curve([[294, 97], [287, 100], [280, 105], [287, 108], [296, 112]].map(([x, y]) => [x - 1, y]), SKIN_LIGHT, fm);
    for (const sc of [catmullRom([[266, 114], [274, 110], [281, 106]], 10), catmullRom([[272, 121], [283, 117], [293, 114]], 10)]) {
      curve(sc, SKIN_LIGHT, fm);
      curve(sc.map(([x, y]) => [x, y + 1]), SKIN_DEEP, fm);
    }
    for (const [rx, ry, rlen] of [[284, 86, 6], [275, 99, 7], [288, 114, 6]])
      for (let k = 0; k < rlen; k++) if (F(rx, ry + k)) put(rx, ry + k, k < 2 ? SKIN_HI : SKIN_LIGHT);
    _finCache = { px, fm };
    return _finCache;
  }

  function finSmooth(t, sink = 0, wakeK = 1) {
    const { px: src, fm: sfm } = getFinCache();
    const { px, put, mask } = paper();
    const sy = Math.round(sink);
    const wl = x => 132.5 - 1.6 * Math.sin((x - 248) * 0.11 + t * 2.2) - (x - 248) * 0.045;
    const vis = new Uint8Array(W * H);
    if (sy < 58) {
      for (let y = 76; y < 140; y++) {
        const srcY = y - sy;
        if (srcY < 76 || srcY >= 142) continue;
        for (let x = 244; x < 314; x++) {
          if (!sfm[srcY * W + x] || y > wl(x) + 1.5) continue;
          px[y * W + x] = src[srcY * W + x];
          vis[y * W + x] = 1;
        }
      }
      // 1px air outline strictly above wavy waterline
      for (let y = 75; y < 138; y++) for (let x = 243; x < 315; x++) {
        if (vis[y * W + x] || y >= wl(x) - 1) continue;
        if (vis[y * W + x + 1] || vis[y * W + x - 1] || vis[(y + 1) * W + x] || vis[(y - 1) * W + x]) px[y * W + x] = INK;
      }
      // animated runnels streaming off the fin
      for (const [rx, ry, rlen] of [[277, 89, 5], [291, 102, 4], [262, 114, 4]])
        for (let k = 0; k < rlen; k++) {
          const yy = Math.round(ry + sy + ((t * 14) % 7) + k);
          if (yy >= 76 && yy < wl(rx) - 1 && vis[yy * W + rx]) put(rx - floorDiv(k, 3), yy, k < 2 ? FOAM_HI : FOAM_MID);
        }
    }
    // curling bow wave & churning wake collapse smoothly with wakeK (1 -> 0)
    if (wakeK > 0.02) {
      const flat = (1 - wakeK) * 6;
      const topPts = [[237, 134], [244, 128 + flat], [252, 125 + flat * 1.1], [261, 130 + flat * .7], [272, 129 + flat * .8], [286, 130 + flat * .6], [301, 127 + flat * .8], [312, 128 + flat * .6], [320, 126 + flat * .7]]
        .map(([x, y], k) => [x, y + Math.sin(t * 4.2 + k * 1.4) * 0.9 * wakeK]);
      const botPts = [[320, 140 - flat * .3], [300, 140 - flat * .3], [282, 138 - flat * .2], [264, 138 - flat * .2], [248, 137 - flat * .2], [236, 135]];
      const wm = mask([...catmullRom(topPts, 8), ...catmullRom(botPts, 8)]);
      const top = new Map();
      for (let x = 234; x < W; x++) for (let y = 120; y < 144; y++) if (wm[y * W + x]) { top.set(x, y); break; }
      for (let y = 120; y < 144; y++) for (let x = 234; x < W; x++) {
        if (!wm[y * W + x]) continue;
        if (wakeK < 0.7 && ((x * 3 + y * 5 + Math.floor(t * 8)) % 7) > wakeK * 9) continue;
        const d = y - (top.has(x) ? top.get(x) : y);
        px[y * W + x] = d < 2 ? (wakeK > 0.45 ? FOAM_HI : FOAM_MID) : d < 4 + (x < 258 ? 1 : 0) ? FOAM_MID : d < 7 ? FOAM_SHADE : (x + y * 3 + Math.floor(t * 8)) % 7 < 3 ? FOAM_SHADE : SEA_MID;
      }
      const fStep = Math.floor(t * 14);
      for (const [x0, y0, length, col] of [[244, 139, 16, FOAM_MID], [270, 141, 24, FOAM_SHADE], [294, 143, 26, FOAM_MID], [278, 125, 20, FOAM_SHADE], [300, 123, 20, FOAM_MID], [286, 148, 34, FOAM_SHADE]])
        for (let k = 0; k < length; k++) if ((k + fStep) % 6 !== 4 && (wakeK > 0.5 || (k + fStep) % 3 === 0)) put(x0 + k, y0 + Math.trunc(k * 0.05), wakeK > 0.45 ? col : FOAM_SHADE);
      if (sy < 32 && wakeK > 0.35) {
        for (const [sx, sy0, vx, vy, count] of [[248, 125, -1.6, -2.1, 5], [253, 122, -0.9, -2.5, 4], [242, 129, -1.8, -1.3, 4]])
          for (let i = 0; i < count; i++) {
            const age = (i * 0.9 + t * 2.6) % (count * 0.9);
            put(sx + vx * age, sy0 + vy * age + 0.25 * age * age, i < 2 ? FOAM_HI : FOAM_MID);
          }
      }
    }
    return px;
  }

  // vast shape under the fin
  function finShadow(enhanced = false) {
    const px = layer();
    const { mask } = paper();
    const body = mask(catmullRom([[212, 137], [228, 126], [258, 121], [298, 119], [326, 119], [326, 163], [292, 164], [256, 160], [226, 152], [212, 143]], 12));
    const pec = mask(catmullRom([[254, 139], [232, 150], [216, 159], [236, 163], [268, 158], [288, 146]], 10));
    const cCore = enhanced ? SUB_ABYSS : SUB_CORE, cDark = enhanced ? SUB_DEEP : SUB_DARK, cEdge = enhanced ? SUB_CORE : SEA_DARK;
    for (let y = 118; y < 166; y++) for (let x = 210; x < W; x++) {
      const i = y * W + x;
      if (inHudBar(x, y) || !(body[i] || pec[i])) continue;
      const d = Math.hypot((x - 284) / 60, (y - 139) / 21);
      px[i] = y % 5 === 0 && (x + y * 3) % 13 < 4 ? (d < 0.78 ? SEA_DARK : SEA_MID) : d < 0.58 && body[i] ? cCore : d < 0.88 ? cDark : cEdge;
    }
    return px;
  }

  // vast shape gliding under the jetty (enhanced=true reads clearly on the #252d52 calm sea!)
  function breathShadow(enhanced = false) {
    const px = layer();
    const { mask } = paper();
    const body = mask(catmullRom([[110, 146], [126, 136], [156, 128], [206, 124], [268, 122], [326, 121], [326, 177], [268, 176], [202, 170], [152, 161], [122, 154], [110, 149]], 14));
    const pecTop = mask(catmullRom([[184, 128], [202, 118], [224, 109], [246, 106], [252, 108], [242, 118], [232, 128]], 12));
    const pecBot = mask(catmullRom([[198, 160], [228, 171], [268, 179], [286, 178], [268, 164], [252, 156]], 12));
    for (let y = 104; y < H; y++) for (let x = 106; x < W; x++) {
      const i = y * W + x;
      if (!(body[i] || pecTop[i] || pecBot[i])) continue;
      const fromSpine = Math.abs(y - (147 + (x - 110) * 0.015));
      if (!enhanced) {
        px[i] = body[i] ? (fromSpine < 11.5 && x > 136 ? SUB_CORE : fromSpine < 19.5 && x > 120 ? SUB_DARK : SUB_EDGE) : y >= 115 && y <= 169 ? SUB_DARK : SUB_EDGE;
      } else {
        // High-contrast deep abyssal indigo silhouette that reads clearly against the #252d52 calm sea
        if (body[i]) {
          px[i] = fromSpine < 12.5 && x > 132 ? SUB_ABYSS : fromSpine < 21 && x > 116 ? SUB_DEEP : SUB_CORE;
        } else {
          px[i] = y >= 113 && y <= 171 ? SUB_DEEP : SUB_CORE;
        }
      }
    }
    if (enhanced) {
      // Subtle underwater refraction edge along dorsal curve & leading pectoral edge so the form reads in low light
      for (const [sx, sy, sw] of [[126, 138, 18], [164, 132, 26], [218, 127, 34], [274, 126, 36], [198, 118, 18], [218, 111, 20]])
        for (let dx = 0; dx < sw; dx++) { const x = sx + dx; if (x < W && px[sy * W + x]) px[sy * W + x] = dx % 4 === 0 ? SEA_MID : SEA_CALM_2; }
    }
    for (const [sx, sy, sw] of [[134, 138, 22], [186, 133, 30], [248, 130, 38], [164, 151, 26], [222, 148, 34], [274, 154, 30], [268, 165, 24]])
      for (let dx = 0; dx < sw; dx++) { const i = sy * W + sx + dx; if (sx + dx < W && px[i]) px[i] = sy > 138 ? SEA_CALM_3 : SEA_CALM_2; }
    return px;
  }

  /* ---- The gaze: full-frame eye close-up. Caches static brow/skin/folds/scars/socket for fast generation!
     pad > 0 adds vertical margin top & bottom so gentle breathing never smears row 0. ---- */
  const _gazeBaseCache = new Map();
  function getGazeBase(pad) {
    if (_gazeBaseCache.has(pad)) return _gazeBaseCache.get(pad);
    const bh = H + pad * 2;
    const { px, get, set, mask, curve } = paper(bh, pad);
    const ecx = 186, ecy = 98;
    const crest = x => 32 + (x - 40) * 0.15 + 10 * Math.sin((x - 95) * 0.016);
    const lip = x => 56 + (x - 90) * 0.11 + 6 * Math.sin((x - 135) * 0.022);
    for (let y = -pad; y < H + pad; y++) for (let x = 0; x < W; x++) {
      const br = crest(x), ly = lip(x), dx = x - ecx, dy = y - ecy;
      const rEye = Math.hypot((dx * 0.985 + dy * 0.17) / 56, (-dx * 0.17 + dy * 0.985) / 38);
      const wrap = Math.max(0, (x - 175) * 0.16) + 0.00075 * Math.max(0, x - 150) ** 2, slope = Math.max(0, (br - y - 10) * 0.42);
      const below = 1 / (1 + Math.exp(-(y - ly) * 0.35));
      const brow = 2 + Math.abs(y - br) * 0.58 + slope + wrap * 0.65;
      const tuck = Math.exp(-(((y - (ly + 2)) / 7.5) ** 2)) * 16 * Math.exp(-(((x - 180) / 115) ** 2));
      const bulge = Math.exp(-(((x - 108) / 108) ** 2 + ((y - 144) / 46) ** 2)) * 7.8;
      const cheek = 14.5 + wrap * 0.85 + Math.max(0, (y - 125) * 0.11) + Math.max(0, 1.48 - rEye) * 20 - bulge;
      const v = brow * (1 - below) + cheek * below + tuck;
      set(x, y, v < 5.2 ? SKIN_HI : v < 13.5 ? SKIN_LIGHT : v < 22.8 ? SKIN_MID : v < 32.5 ? SKIN_DARK : SKIN_DEEP);
    }
    const rimM = mask([[-8, 188], ...catmullRom([[-8, 146], [18, 154], [48, 166], [72, 188]], 12), [72, 188]]);
    const innerM = mask([[-8, 188], ...catmullRom([[-8, 158], [14, 164], [36, 174], [48, 188]], 12), [48, 188]]);
    for (let y = 144; y < H + pad; y++) for (let x = 0; x < 78; x++) {
      const i = (y + pad) * W + x;
      if (innerM[i]) set(x, y, x + (H - y) < 34 ? LAMP_WARM : BELLY_MID);
      else if (rimM[i]) set(x, y, get(x, y) === SKIN_MID || get(x, y) === SKIN_DARK ? BELLY_SHADE : BELLY_MID);
    }
    const fold = (pts, to, wTop, wMid, wBot, cTop, cMid, cBot) => {
      const c = catmullRom(pts, 16), taper = t => Math.sin(t * Math.PI) ** 0.65;
      const paint = (m, col) => { for (let i = 0; i < W * bh; i++) if (m[i]) px[i] = col; };
      paint(mask([...offsetToward(c, t => wTop * taper(t), to, -1), ...rev(c)]), cTop);
      paint(mask([...c, ...rev(offsetToward(c, t => (wMid + wBot) * taper(t), to, 1))]), cBot);
      paint(mask([...c, ...rev(offsetToward(c, t => wMid * taper(t), to, 1))]), cMid);
    };
    fold([[46, 36], [112, 34], [178, 39], [242, 50], [298, 65]], [186, 120], 2.2, 2.2, 2.5, SKIN_HI, SKIN_DEEP, SKIN_DARK);
    fold([[102, 58], [146, 51], [194, 52], [240, 62], [268, 76]], [186, 120], 3.0, 3.2, 3.0, SKIN_LIGHT, SKIN_DEEP, SKIN_DARK);
    curve(catmullRom([[124, 55], [168, 52], [214, 56], [250, 67]], 14), INK);
    fold([[114, 133], [156, 144], [202, 144], [242, 134], [268, 119]], [186, 80], 2.6, 2.2, 2.6, SKIN_DARK, SKIN_DEEP, SKIN_LIGHT);
    fold([[62, 148], [116, 160], [176, 165], [236, 157]], [186, 80], 2.0, 2.0, 2.2, SKIN_DARK, SKIN_DEEP, SKIN_MID);
    fold([[122, 97], [88, 102], [52, 112], [14, 125]], [120, 180], 1.8, 1.8, 2.0, SKIN_LIGHT, SKIN_DEEP, SKIN_DARK);
    fold([[246, 93], [274, 92], [304, 96]], [275, 160], 1.6, 1.8, 1.8, SKIN_MID, SKIN_DEEP, SKIN_DARK);
    fold([[244, 108], [274, 114], [306, 124]], [275, 175], 1.6, 1.8, 1.8, SKIN_MID, SKIN_DEEP, SKIN_DARK);
    fold([[14, 10], [46, 26], [78, 42], [105, 59], [124, 73]], [40, 120], 2.4, 2.2, 1.8, SKIN_HI, SKIN_DEEP, SKIN_DARK);
    const sc1 = catmullRom([[22, 14], [54, 30], [84, 46], [112, 64]], 16);
    curve(sc1.map(([x, y]) => [x, y - 1]), SKIN_HI);
    curve(sc1.map(([x, y]) => [x, y + 1]), SKIN_DEEP);
    fold([[26, 28], [56, 43], [85, 59], [108, 73]], [40, 130], 1.8, 1.6, 1.5, SKIN_LIGHT, SKIN_DEEP, SKIN_DARK);
    fold([[252, 135], [276, 145], [304, 154]], [250, 180], 1.8, 1.6, 1.4, SKIN_LIGHT, SKIN_DEEP, SKIN_DARK);

    const em = mask(catmullRom([[130, 101], [141, 79], [166, 66], [196, 64], [225, 74], [241, 93], [233, 115], [208, 129], [175, 131], [146, 121], [130, 101]], 14));
    const E = (x, y) => x >= 0 && x < W && y + pad >= 0 && y + pad < bh && em[(y + pad) * W + x];
    for (let y = 56; y < 142; y++) for (let x = 120; x < 252; x++) {
      if (E(x, y)) continue;
      let d2 = 99;
      for (let dy = -5; dy < 6; dy++) for (let dx = -5; dx < 6; dx++) if (E(x + dx, y + dy)) d2 = Math.min(d2, dx * dx + dy * dy);
      if (d2 <= 4) set(x, y, INK);
      else if (d2 <= 22) set(x, y, y < ecy - 8 ? SKIN_DEEP : y > ecy + 19 && x >= 140 && x <= 222 ? (d2 <= 10 && x < 194 ? SKIN_LIGHT : SKIN_MID) : d2 <= 10 ? SKIN_DEEP : SKIN_DARK);
    }
    const res = { px, em };
    _gazeBaseCache.set(pad, res);
    return res;
  }

  function gaze(p = 0, pupil = 0, { pad = 0, withRunnels = true } = {}) {
    const IRIS = C(64, 48, 86);
    const base = getGazeBase(pad);
    const bh = H + pad * 2;
    const px = new Uint32Array(base.px);
    const em = base.em;
    const ecx = 186, ecy = 98;
    const inB = (x, y) => x >= 0 && x < W && y + pad >= 0 && y + pad < bh;
    const E = (x, y) => inB(x, y) && em[(y + pad) * W + x];
    const get = (x, y) => inB(x, y) ? px[(y + pad) * W + x] : 0;
    const set = (x, y, c) => { if (inB(x, y)) px[(y + pad) * W + x] = c; };
    const put = (x, y, c) => { const xi = pyRound(x), yi = pyRound(y); if (inB(xi, yi)) px[(yi + pad) * W + xi] = c; };

    for (let y = 60; y < 136; y++) for (let x = 126; x < 246; x++) {
      if (!E(x, y)) continue;
      const dx = (x - ecx) / 55, dy = (y - ecy) / 34, r = Math.hypot(dx, dy);
      const pw = Math.max(0.28, 1 - 0.62 * pupil), ph = Math.max(0.75, 1 - 0.12 * pupil);
      const rp = Math.hypot(dx / pw, dy / ph);
      let c = r > 0.85 ? EYE_RIM : r > 0.68 ? EYE_DEPTH : rp > 0.68 ? IRIS : PUPIL;
      const sky = Math.hypot((dx + 0.14) / 0.72, (dy + 0.42) / 0.36);
      if (sky < 0.82 && r < 0.86 && dy < -0.10) { if (sky < 0.46 && dy < -0.32) c = EYE_GLOSS; else if (c === PUPIL || c === EYE_DEPTH || c === IRIS) c = EYE_RIM; }
      if (dy > 0.74 && dx > -0.45 && dx < 0.35 && E(x, y + 1) && !E(x, y + 2)) c = EYE_GLOSS;
      set(x, y, c);
    }
    const putEye = (x, y, c) => { const xi = pyRound(x), yi = pyRound(y); if (E(xi, yi)) set(xi, yi, c); };
    for (let ry = 98; ry < 113; ry++) for (let rx = 146; rx < 190; rx++) {
      if (!E(rx, ry)) continue;
      const d = Math.hypot((rx - 168) / 22, (ry - 102) / 9.5);
      if (d < 0.92 && (get(rx, ry) === PUPIL || get(rx, ry) === IRIS)) set(rx, ry, d < 0.62 ? C(31, 29, 54) : EYE_DEPTH);
    }
    for (let rx = 145; rx < 181; rx++) { const cy = 99 + pyRound(((rx - 164) / 18) ** 2 * 1.3); putEye(rx, cy, C(154, 152, 174)); putEye(rx, cy + 1, C(102, 100, 126)); }
    for (const x of [151, 161, 171, 179]) { const cy = 101 + pyRound(((x - 164) / 18) ** 2 * 1.3); putEye(x, cy, C(88, 86, 116)); putEye(x, cy + 1, C(64, 64, 92)); putEye(x, cy + 2, C(46, 48, 76)); }
    for (let y = 89; y < 100; y++) putEye(179, y, C(138, 134, 154));
    putEye(180, 90, C(116, 112, 134)); putEye(181, 90, C(116, 112, 134));
    for (let dy = -3; dy < 4; dy++) for (let dx = -3; dx < 4; dx++) { const d2 = dx * dx + dy * dy; if (d2 >= 3 && d2 <= 9) putEye(181 + dx, 93 + dy, d2 > 5 ? C(108, 86, 78) : C(178, 144, 96)); }
    for (const dy of [-1, 0, 1]) for (const dx of [-1, 0, 1]) putEye(181 + dx, 93 + dy, LAMP_WARM);
    putEye(181, 92, LAMP_HI); putEye(181, 93, LAMP_HI); putEye(181, 94, LAMP_HI);
    putEye(181, 103, LAMP_WARM); putEye(181, 105, C(164, 132, 90)); putEye(181, 107, C(108, 86, 76));
    for (const [x, y, c] of [[157, 93, C(232, 192, 106)], [158, 93, C(232, 192, 106)], [157, 94, C(214, 102, 74)], [158, 94, C(214, 102, 74)], [157, 95, C(80, 132, 180)],
      [156, 96, C(198, 94, 70)], [157, 96, C(80, 132, 180)], [157, 97, C(96, 130, 86)], [158, 97, C(96, 130, 86)],
      [171, 93, C(106, 194, 108)], [172, 93, C(106, 194, 108)], [171, 94, C(220, 106, 76)], [172, 94, C(220, 106, 76)], [170, 95, C(98, 186, 100)],
      [171, 95, C(186, 90, 68)], [172, 96, C(132, 78, 70)], [174, 96, C(192, 158, 110)], [176, 95, C(192, 158, 110)], [152, 85, C(216, 194, 162)]]) putEye(x, y, c);
    for (let dx = 1; dx < 5; dx++) putEye(152 + dx, 85, C(94, 90, 132));

    if (p > 0) {
      const nx = 0.46, ny = -0.888, cut = -42 + p * 82;
      for (let y = 60; y < 136; y++) for (let x = 126; x < 246; x++) {
        if (!E(x, y)) continue;
        const proj = (x - ecx) * nx + (y - ecy) * ny, tang = (x - ecx) * -ny + (y - ecy) * nx;
        const edge = cut + 6.8 * Math.cos(Math.max(-1.45, Math.min(1.45, tang / 44))) - proj;
        if (edge >= 0) set(x, y, edge < 1.5 ? EYE_RIM : edge < 4.2 ? MEM_RIM : edge < 15 ? MEM_LIGHT : edge < 30 ? MEM_MID : MEM_SHADOW);
        else if (edge > -2.2 && get(x, y) !== LAMP_HI && get(x, y) !== LAMP_WARM) set(x, y, PUPIL);
      }
    }
    if (withRunnels) {
      for (const [rx, ry, rlen] of [[78, 18, 15], [134, 16, 12], [220, 22, 14], [276, 46, 17], [56, 86, 14], [258, 126, 14]])
        for (let k = 0; k < rlen; k++) {
          const yi = ry + k;
          if (yi >= 0 && yi < H && !E(rx, yi)) { put(rx, yi, k < 4 ? SKIN_HI : SKIN_LIGHT); if (k === rlen - 1) put(rx, yi + 1, SKIN_HI); }
        }
    }
    return px;
  }

  /* ---- Split leaving layers for Baru mode: mass, pivoting crescent tail lobe, boiling wake ---- */
  function leaveMass(enhanced = true) {
    const px = layer(), { mask } = paper();
    const mass = mask(catmullRom([[206, 140], [224, 132], [256, 128], [292, 127], [326, 126], [326, 176], [274, 174], [258, 163], [224, 159], [208, 151]], 10));
    const cCore = enhanced ? SUB_ABYSS : SUB_CORE, cDark = enhanced ? SUB_DEEP : SUB_DARK;
    for (let y = 126; y < H; y++) for (let x = 204; x < W; x++) {
      if (inHudBar(x, y) || !mass[y * W + x]) continue;
      px[y * W + x] = y % 4 === 0 && (floorDiv(x, 4) + y) % 3 === 0 ? SEA_MID : y % 2 === 0 && x < 258 ? SEA_DARK : x > 262 && y > 134 && y < 166 ? cCore : cDark;
    }
    return px;
  }

  function leaveTail(sink = 0, angle = 0, f = 0, curtains = true) {
    const { px, put, mask, curve, despeckle, airOutline } = paper();
    if (sink >= 126) return px; // completely beneath the sea
    const PIV = [292, 148];
    const xform = ([x, y]) => { const [rx, ry] = rotPt([x, y], PIV, angle); return [rx, ry + sink]; };
    const tailPoly = [
      ...catmullRom([[260, 136], [265, 117], [271, 95], [279, 71], [289, 48], [300, 29], [309, 19], [314, 21]].map(xform), 14),
      ...[[314, 21], [311, 29], [307, 36], [303, 38], [308, 43]].map(xform),
      ...catmullRom([[308, 43], [301, 59], [294, 76], [291, 93], [298, 108], [313, 118], [322, 124]].map(xform), 14),
      [330, 150], [248, 150],
    ];
    const tm = mask(tailPoly), Tm = (x, y) => x >= 0 && x < W && y >= 0 && y < H && tm[y * W + x];
    const wl = x => 131.5 + 2.2 * Math.sin((x - 258) * 0.14 + f * 1.8);
    for (let y = 0; y < H; y++) for (let x = 236; x < W; x++) if (y > wl(x) + 2) tm[y * W + x] = 0;
    const left = new Map(), right = new Map();
    for (let y = 6; y < 140; y++) for (let x = 236; x < W; x++) if (Tm(x, y)) { if (!left.has(y)) left.set(y, x); right.set(y, x); }
    for (let y = 6; y < 138; y++) for (let x = 236; x < W; x++) {
      if (!Tm(x, y) || y > wl(x) + 2) continue;
      const lx = left.has(y) ? left.get(y) : x, rx = right.has(y) ? right.get(y) : x, frac = (x - lx) / Math.max(1, rx - lx), fromLeft = x - lx;
      let c = fromLeft <= 1.3 && y < 126 ? (y > 98 + sink && x < 276 ? LAMP_WARM : SKIN_HI) : fromLeft <= 4.5 && frac < 0.36 ? SKIN_LIGHT
        : frac < 0.56 ? SKIN_MID : frac < 0.78 ? SKIN_DARK : SKIN_DEEP;
      if (y > 116 && fromLeft < 6 && y < wl(x)) c = fromLeft < 3 ? BELLY_MID : BELLY_SHADE;
      if (y > 106 + sink && x > 296) c = x < 310 ? SKIN_DARK : SKIN_DEEP;
      px[y * W + x] = c;
    }
    despeckle(tm, new Set([SKIN_DEEP, SKIN_DARK, SKIN_MID, SKIN_LIGHT, SKIN_HI]));
    const keel = catmullRom([[269, 131], [275, 113], [282, 93], [288, 76]].map(xform), 14);
    curve(keel, SKIN_LIGHT, tm);
    curve(keel.map(([x, y]) => [x + 1, y]), SKIN_DEEP, tm);
    const scar = catmullRom([[277, 82], [285, 78], [293, 75]].map(xform), 10);
    curve(scar, SKIN_LIGHT, tm);
    curve(scar.map(([x, y]) => [x, y + 1]), SKIN_DEEP, tm);
    airOutline(tm, x => wl(x) - 1.5, 234, W);

    // Glistening water curtains shedding off the lifted crescent lobe
    if (curtains && sink < 96) {
      for (const [sx0, sy0, vx, vy, count] of [[312, 24, 0.9, 2.3, 6], [307, 44, 0.6, 2.6, 7], [294, 82, 0.3, 2.8, 6], [280, 62, -0.8, 2.4, 5]]) {
        const [sx, sy] = xform([sx0, sy0]);
        for (let i = 0; i < count; i++) {
          const dt = (i * 0.85 + f * 2.4) % (count * 0.85), x = sx + vx * dt, y = sy + vy * dt + 0.25 * dt * dt;
          if (y < wl(x) && y >= 0) put(x, y, i < 3 ? FOAM_HI : FOAM_MID);
        }
      }
    }
    return px;
  }

  function leaveWake(f = 0, swell = 0) {
    const { px, put, mask } = paper();
    const lift = (x, y, k) => [x, y + Math.sin(f * 2.8 + k * 1.5) * 1.1 - swell * (6.5 + 3 * Math.sin(k * 2.2 + f * 5))];
    const wm = mask([...catmullRom([[206, 146], [214, 139], [226, 134], [242, 133], [256, 128], [270, 127], [286, 130], [304, 126], [320, 127]].map(([x, y], k) => lift(x, y, k)), 8),
      ...catmullRom([[320, 155], [298, 156], [274, 155], [248, 157], [226, 154], [210, 151], [204, 148]], 8)]);
    const top = new Map();
    for (let x = 202; x < W; x++) for (let y = 104; y < 159; y++) if (wm[y * W + x]) { top.set(x, y); break; }
    for (let y = 104; y < 159; y++) for (let x = 202; x < W; x++) {
      if (!wm[y * W + x] || inHudBar(x, y)) continue;
      const d = y - (top.has(x) ? top.get(x) : y), nearLamp = x < 228 && d < 4, boil = Math.trunc(2.5 * Math.sin(x * 0.28 + y * 0.14 - f * 3.4));
      px[y * W + x] = d < 2 ? (nearLamp ? LAMP_HI : FOAM_HI) : d < 5 + Math.max(0, boil) ? (nearLamp && d === 2 ? LAMP_WARM : FOAM_MID) : d < 10 + boil ? FOAM_SHADE
        : y % 2 === 0 && (x + y * 5 + Math.floor(f * 6)) % 8 < 3 ? FOAM_SHADE : y % 3 === 0 && (x + y * 3 - Math.floor(f * 4)) % 10 < 3 ? FOAM_MID : SEA_MID;
    }
    const j = Math.floor(f * 5);
    foamPockets(put, [[222, 139, 8], [238, 136, 10], [252, 140, 9], [232, 146, 11], [249, 148, 10], [264, 132, 9], [284, 134, 9], [304, 131, 8], [274, 144, 10], [296, 146, 9]].map(([x, y, w], k) => [x + ((j + k) % 3) - 1, y - Math.round(swell * 4), w]));
    foamRings(put, [[214, 155, 16], [246, 159, 22], [284, 159, 22], [274, 166, 18], [304, 169, 16]].map(([x, y, w]) => [x + Math.round(Math.sin(f * 1.4 + y) * 2), y, w]), (rx, ry, w) => inHudBar(rx - floorDiv(w, 2), ry));
    for (const [sx, sy, vx, vy, count, warm] of [[259, 126, -1.6, -2.2, 6, false], [264, 122, -0.9, -2.6, 5, false], [226, 134, -1.2, -1.8, 4, true]]) {
      for (let i = 0; i < count; i++) {
        const dt = (i * 0.85 + f * 2) % (count * 0.85), y = sy - swell * 4 + vy * dt + 0.25 * dt * dt;
        put(sx + vx * dt, y, warm ? (i < 2 ? LAMP_HI : LAMP_WARM) : i < 3 ? FOAM_HI : FOAM_MID);
      }
    }
    return px;
  }

  /* ---- Legacy leave(sink, f, withHook) kept intact for Lama mode & freeHook extraction ---- */
  function leave(sink = 0, f = 0, withHook = true) {
    const { px, put, mask, curve, despeckle, airOutline } = paper();
    const mass = mask(catmullRom([[206, 140], [224, 132], [256, 128], [292, 127], [326, 126], [326, 176], [274, 174], [258, 163], [224, 159], [208, 151]], 10));
    for (let y = 126; y < H; y++) for (let x = 204; x < W; x++) {
      if (inHudBar(x, y) || !mass[y * W + x]) continue;
      px[y * W + x] = y % 4 === 0 && (floorDiv(x, 4) + y) % 3 === 0 ? SEA_MID : y % 2 === 0 && x < 258 ? SEA_DARK : x > 266 && y > 136 && y < 164 ? SUB_CORE : SUB_DARK;
    }
    const down = ([x, y]) => [x, y + sink];
    const tailPoly = [
      ...catmullRom([[260, 136], [265, 117], [271, 95], [279, 71], [289, 48], [300, 29], [309, 19], [314, 21]].map(down), 14),
      ...[[314, 21], [311, 29], [307, 36], [303, 38], [308, 43]].map(down),
      ...catmullRom([[308, 43], [301, 59], [294, 76], [291, 93], [298, 108], [313, 118], [322, 124]].map(down), 14),
      [322, 140], [258, 140],
    ];
    const tm = mask(tailPoly), Tm = (x, y) => tm[y * W + x];
    const wl = x => 131.5 + 2.2 * Math.sin((x - 258) * 0.14);
    const left = new Map(), right = new Map();
    for (let y = 17; y < 140; y++) for (let x = 256; x < W; x++) if (Tm(x, y)) { if (!left.has(y)) left.set(y, x); right.set(y, x); }
    for (let y = 17; y < 138; y++) for (let x = 256; x < W; x++) {
      if (!Tm(x, y) || y > wl(x) + 3) continue;
      const lx = left.has(y) ? left.get(y) : x, rx = right.has(y) ? right.get(y) : x, frac = (x - lx) / Math.max(1, rx - lx), fromLeft = x - lx;
      let c = fromLeft <= 1.3 && y < 126 ? (y > 98 + sink && x < 274 ? LAMP_WARM : SKIN_HI) : fromLeft <= 4.5 && frac < 0.36 ? SKIN_LIGHT
        : frac < 0.56 ? SKIN_MID : frac < 0.78 ? SKIN_DARK : SKIN_DEEP;
      if (y > 116 && fromLeft < 6 && y < wl(x)) c = fromLeft < 3 ? BELLY_MID : BELLY_SHADE;
      if (y > 106 + sink && x > 296) c = x < 310 ? SKIN_DARK : SKIN_DEEP;
      px[y * W + x] = c;
    }
    despeckle(tm, new Set([SKIN_DEEP, SKIN_DARK, SKIN_MID, SKIN_LIGHT, SKIN_HI]));
    const keel = catmullRom([[269, 131], [275, 113], [282, 93], [288, 76]].map(down), 14);
    curve(keel, SKIN_LIGHT, tm);
    curve(keel.map(([x, y]) => [x + 1, y]), SKIN_DEEP, tm);
    const scar = catmullRom([[277, 82], [285, 78], [293, 75]].map(down), 10);
    curve(scar, SKIN_LIGHT, tm);
    curve(scar.map(([x, y]) => [x, y + 1]), SKIN_DEEP, tm);
    airOutline(tm, x => wl(x) - 1.5, 254, W);

    const wm = mask([...catmullRom([[206, 146], [214, 139], [226, 134], [242, 133], [256, 128], [270, 127], [286, 130], [304, 126], [320, 127]], 8),
      ...catmullRom([[320, 155], [298, 156], [274, 155], [248, 157], [226, 154], [210, 151], [204, 148]], 8)]);
    const top = new Map();
    for (let x = 202; x < W; x++) for (let y = 122; y < 159; y++) if (wm[y * W + x]) { top.set(x, y); break; }
    for (let y = 122; y < 159; y++) for (let x = 202; x < W; x++) {
      if (!wm[y * W + x] || inHudBar(x, y)) continue;
      const d = y - (top.has(x) ? top.get(x) : y), nearLamp = x < 228 && d < 4, boil = Math.trunc(2.5 * Math.sin(x * 0.28 + y * 0.14 - f * 3.4));
      px[y * W + x] = d < 2 ? (nearLamp ? LAMP_HI : FOAM_HI) : d < 5 + Math.max(0, boil) ? (nearLamp && d === 2 ? LAMP_WARM : FOAM_MID) : d < 10 + boil ? FOAM_SHADE
        : y % 2 === 0 && (x + y * 5) % 8 < 3 ? FOAM_SHADE : y % 3 === 0 && (x + y * 3) % 10 < 3 ? FOAM_MID : SEA_MID;
    }
    foamPockets(put, [[222, 139, 8], [238, 136, 10], [252, 140, 9], [232, 146, 11], [249, 148, 10], [264, 132, 9], [284, 134, 9], [304, 131, 8], [274, 144, 10], [296, 146, 9]].map(([x, y, w], k) => [x + ((Math.floor(f * 5) + k) % 3) - 1, y, w]));
    foamRings(put, [[214, 155, 16], [246, 159, 22], [284, 159, 22], [274, 166, 18], [304, 169, 16]], (rx, ry, w) => inHudBar(rx - floorDiv(w, 2), ry));
    for (const [sx, sy, vx, vy, count, warm] of [[312, 24, 0.9, 2.3, 6, false], [307, 44, 0.6, 2.6, 7, false], [294, 82, 0.3, 2.8, 6, false], [280, 62, -0.8, 2.4, 5, false],
      [259, 126, -1.6, -2.2, 6, false], [264, 122, -0.9, -2.6, 5, false], [226, 134, -1.2, -1.8, 4, true]]) {
      const lobe = sy < 120;
      for (let i = 0; i < count; i++) {
        const dt = (i * 0.85 + f * 2) % (count * 0.85), y = sy + (lobe ? sink : 0) + vy * dt + 0.25 * dt * dt;
        if (lobe && y > wl(sx + vx * dt)) continue;
        put(sx + vx * dt, y, warm ? (i < 2 ? LAMP_HI : LAMP_WARM) : i < 3 ? FOAM_HI : FOAM_MID);
      }
    }
    if (!withHook) return px;
    const hx = 231, hy = 117, hook = new Set(), key = (x, y) => x + ',' + y;
    for (const [pts, c] of [[[[hx + 1, hy + 1], [hx + 1, hy + 2], [hx + 1, hy + 3], [hx, hy + 5], [hx - 1, hy + 5]], BRASS_DARK],
      [[[hx, hy + 2], [hx, hy + 3], [hx, hy + 4], [hx - 1, hy + 4], [hx - 2, hy + 4], [hx - 3, hy + 3], [hx - 2, hy + 2]], BRASS_MID],
      [[[hx, hy], [hx, hy + 1], [hx - 1, hy + 4], [hx - 2, hy + 3], [hx - 3, hy + 2]], BRASS_HI]]) for (const [x, y] of pts) { put(x, y, c); hook.add(key(x, y)); }
    const open = new Set([key(hx, hy - 1), key(hx - 1, hy - 1), key(hx - 1, hy + 1), key(hx - 1, hy + 2), key(hx - 1, hy + 3)]);
    for (const k of [...hook]) {
      const [x, y] = k.split(',').map(Number);
      for (const [dx, dy] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) { const n = key(x + dx, y + dy); if (!hook.has(n) && !open.has(n)) put(x + dx, y + dy, INK); }
    }
    put(hx - 2, hy + 2, LAMP_HI); put(hx - 1, hy + 8, FOAM_HI); put(hx - 1, hy + 12, FOAM_MID);
    return px;
  }

  /* ---- Dynamic organic underwater fish silhouette density field (0..255) for Baru v3.
     Evaluated from a curved swimming spine with tapered snout, muscular torso, swept pectoral fins,
     slender peduncle, and crescent tail fin — zero straight edges, soft depth falloff toward edges. ---- */
  function fishShadowField({ headX = 214, headY = 148, len = 104, scaleY = 1, ph = 0, waveAmp = 2.2, pitch = 0, arch = -1.8, t = 0 } = {}) {
    const field = new Uint8Array(W * H);
    const padX = 10, padY = Math.ceil(28 * scaleY + Math.abs(waveAmp) + Math.abs(pitch * len) + 6);
    const x0 = Math.max(0, Math.floor(headX - padX));
    const x1 = Math.min(W - 1, Math.ceil(headX + len + padX));
    const y0 = Math.max(108, Math.floor(headY - padY));
    const y1 = Math.min(H - 1, Math.ceil(headY + padY));
    if (x0 > x1 || y0 > y1) return { field, x0: 0, x1: -1, y0: 0, y1: -1 };

    // Precompute spine Y(s) across x0..x1
    const spineY = new Float32Array(W);
    for (let x = x0; x <= x1; x++) {
      const s = (x - headX) / len;
      const sc = clamp(s, 0, 1);
      const sway = waveAmp * (0.14 * Math.sin(-ph) + Math.pow(sc, 1.35) * Math.sin(sc * 4.8 - ph));
      spineY[x] = headY + pitch * s * len + arch * Math.sin(sc * Math.PI) + sway;
    }

    // Swept pectoral fin helper (stocky deep-sea leviathan fins anchored cleanly to the curved spine)
    const sxRoot = headX + len * 0.27;
    const syRoot = spineY[clamp(Math.round(sxRoot), x0, x1)];
    function finDensity(x, y, side) {
      // side: -1 = upper (far/foreshortened), +1 = lower (near)
      const reachX = len * (side < 0 ? 0.18 : 0.21);
      const reachY = (side < 0 ? -15.5 : 18.5) * scaleY;
      const rootY = syRoot + side * 7.2 * scaleY;
      const dx = x - sxRoot, dy = y - rootY;
      if (dx < -7 || dx > reachX + 11) return 0;
      if (side < 0 && (dy > 5 || dy < reachY - 7)) return 0;
      if (side > 0 && (dy < -5 || dy > reachY + 7)) return 0;
      const u = clamp(dy / reachY, 0, 1.08);
      if (u > 1) return 0;
      const cx = sxRoot + reachX * Math.pow(u, 0.84) + 2.8 * Math.sin(u * Math.PI);
      const chordHalf = (side < 0 ? 8.8 : 10.4) * (len / 104) * Math.pow(1 - u, 0.58) * (0.58 + 0.42 * Math.sin(Math.min(1, u * 1.45) * Math.PI * 0.5));
      if (chordHalf < 0.8) return 0;
      const dist = Math.abs(x - cx) / chordHalf;
      if (dist >= 1) return 0;
      const edge = Math.pow(1 - dist, 0.70);
      const tipFade = Math.pow(1 - u * 0.72, 0.85);
      return edge * tipFade * (side < 0 ? 0.68 : 0.80);
    }

    for (let x = x0; x <= x1; x++) {
      const s = (x - headX) / len;
      const cy = spineY[x];
      const inBody = s > 0 && s < 1;

      // Massive deep-sea predator torso & crescent caudal fin half-width profile along s
      let hwTop = 0, hwBot = 0, notchTop = 0, notchBot = 0, longFade = 1;
      if (inBody) {
        if (s < 0.30) {
          // Tapered rounded-pointed snout widening smoothly to massive muscular shoulders
          const u = s / 0.30;
          const base = 15.2 * Math.pow(Math.sin(u * Math.PI * 0.5), 0.74);
          hwTop = base * 0.90 * scaleY;
          hwBot = base * 1.06 * scaleY;
          longFade = 0.70 + 0.30 * clamp(s / 0.13);
        } else if (s < 0.78) {
          // Heavy torso tapering smoothly into strong caudal peduncle
          const u = (s - 0.30) / 0.48;
          const base = 3.2 + 12.0 * Math.pow(0.5 + 0.5 * Math.cos(u * Math.PI), 1.15);
          const dorsalBump = 1.2 * Math.exp(-(((s - 0.42) / 0.11) ** 2));
          hwTop = (base * 0.90 + dorsalBump) * scaleY;
          hwBot = base * 1.06 * scaleY;
          longFade = lerp(1.0, 0.80, clamp((s - 0.56) / 0.22));
        } else {
          // Swept crescent caudal tail fin with organic forked trailing notch
          const v = (s - 0.78) / 0.22;
          const vTop = clamp(v / 1.0, 0, 1);
          const vBot = clamp(v / 0.94, 0, 1);
          hwTop = lerp(3.0, 13.0, Math.pow(vTop, 0.66)) * scaleY;
          hwBot = (v <= 0.94 ? lerp(3.2, 11.4, Math.pow(vBot, 0.68)) : 0) * scaleY;
          if (v > 0.38) {
            const nv = (v - 0.38) / 0.62;
            notchTop = Math.pow(nv, 0.85) * 10.6 * scaleY;
            notchBot = Math.pow(clamp((v - 0.38) / 0.56, 0, 1), 0.85) * 9.4 * scaleY;
          }
          longFade = lerp(0.80, 0.58, v);
        }
      }

      for (let y = y0; y <= y1; y++) {
        let dens = 0;
        if (inBody) {
          const dy = y - cy;
          const hw = dy < 0 ? hwTop : hwBot;
          const ady = Math.abs(dy);
          const notch = dy < 0 ? notchTop : notchBot;
          if (hw > 0.5 && ady < hw) {
            if (notch <= 0) {
              // Smooth radial depth falloff: plump dark core, soft edges
              const norm = ady / hw;
              dens = Math.pow(1 - norm * norm, 0.68) * longFade;
            } else if (ady > notch) {
              // Inside upper or lower crescent tail lobe
              const lobeSpan = Math.max(1.2, hw - notch);
              const mid = (hw + notch) * 0.5;
              const lnorm = Math.abs(ady - mid) / (lobeSpan * 0.5);
              if (lnorm < 1) dens = Math.pow(1 - lnorm * lnorm, 0.65) * longFade;
            }
          }
        }
        // Blend swept pectoral fins seamlessly with torso
        const fpTop = finDensity(x, y, -1);
        const fpBot = finDensity(x, y, 1);
        if (fpTop > dens) dens = fpTop;
        if (fpBot > dens) dens = fpBot;

        if (dens > 0.015) {
          // Subtle water-surface ripple modulation on the silhouette density so edges break up organically
          const rip = 0.045 * Math.sin(x * 0.21 + y * 0.33 - t * 2.5) + 0.03 * Math.cos(x * 0.14 - y * 0.42 + t * 1.9);
          const out = clamp(dens + rip * (1 - dens * 0.6));
          field[y * W + x] = Math.round(out * 255);
        }
      }
    }
    return { field, x0, x1, y0, y1 };
  }

  /* ---- Organic submerged body shadow under the leaving crescent tail (replaces opaque leaveMass in Baru v3) ---- */
  function leaveShadowField({ driftX = 0, ph = 0, t = 0 } = {}) {
    return fishShadowField({
      headX: 218 + driftX,
      headY: 151,
      len: 108,
      scaleY: 0.94,
      ph,
      waveAmp: 3.0,
      pitch: 0.05,
      arch: 1.5,
      t,
    });
  }

  // the card's icon: one of his stone teeth, drawn with draw_tooth's blade and palette
  function toothIcon() {
    const { px, tooth } = paper();
    tooth(8, 14.5, 0, -1, 12, 5.5, TOOTH_HI, TOOTH_MID, TOOTH_SHADE, { root: null, chipped: true, curve: 0.6 });
    const out = layer();
    for (let y = 0; y < 16; y++) for (let x = 0; x < 16; x++) {
      const i = y * W + x;
      if (px[i]) { out[i] = px[i]; continue; }
      if ([[1, 0], [-1, 0], [0, 1], [0, -1]].some(([dx, dy]) => x + dx >= 0 && y + dy >= 0 && px[(y + dy) * W + x + dx])) out[i] = INK;
    }
    return out;
  }

  // frames side by side, cropped to their common box; each frame is W wide and as tall as its buffer, row 0 at scene
  // y = -top; (x, y) is the box's top-left in the scene; extra is written as it is, points in scene coordinates
  function strip(path, frames, { top = 0, keep = false, extra = {} } = {}) {
    const fh = frames[0].length / W;
    let x0 = W, y0 = fh, x1 = -1, y1 = -1;
    if (keep) { x0 = 0; y0 = 0; x1 = W - 1; y1 = fh - 1; }
    else for (const f of frames) for (let y = 0; y < fh; y++) for (let x = 0; x < W; x++) if (f[y * W + x]) { x0 = Math.min(x0, x); y0 = Math.min(y0, y); x1 = Math.max(x1, x); y1 = Math.max(y1, y); }
    const w = x1 - x0 + 1, h = y1 - y0 + 1, [c, g] = canvas(w * frames.length, h), im = g.createImageData(w * frames.length, h), d = new Uint32Array(im.data.buffer);
    frames.forEach((f, k) => { for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const v = f[(y0 + y) * W + x0 + x]; if (v) d[y * w * frames.length + k * w + x] = 0xff000000 | (v & 0xff) << 16 | (v >> 8 & 0xff) << 8 | v >> 16 & 0xff; } });
    g.putImageData(im, 0, 0);
    png(`fish/${path}.png`, c);
    json(`fish/${path}.json`, { w, h, frames: frames.length, x: x0, y: y0 - top, ...extra });
  }

  // the head's jaw and gill steps, as the mock picks them (nearest step to the eased value)
  const SHUT_STEPS = [-0.08, 0, 0.04, 0.14, 0.28, 0.45, 0.64, 0.82, 0.94, 1], GILL_STEPS = [0, 0.35, 0.7, 1];
  const PUPIL_STEPS = [-0.06, 0, 0.12, 0.28, 0.48, 0.68, 0.85, 1], MEM_STEPS = 14;
  // the lobe's angles over its sweep (-0.11 to 0.28 rad), its tip ~129 px out: under a pixel's step at the tip
  const LOBE_PIVOT = [292, 148], LOBE_SINK = -6, LOBE_ANGLES = Array.from({ length: 51 }, (_, k) => +(-0.11 + k * 0.39 / 50).toFixed(4));
  // the jaw corner (where the line ends) in the scene, before the head is moved; Father's hook hangs from `at`
  const CORNER = [255, 76], HOOK_AT = [231, 117];

  const prev = PARTS.fishing;
  PARTS.fishing = () => {
    prev();
    const steps = [];
    for (const s of SHUT_STEPS) for (const g of (s === 0 || s === 0.04 || s === 1) ? GILL_STEPS : [0]) steps.push([s, g]);
    strip('gigi_head', steps.map(([s, g]) => rise(s, g, true)), { top: TOP_PAD, extra: { steps, corner: CORNER } });
    strip('gigi_dorsal', [getFinCache().px]);
    const gazes = [...PUPIL_STEPS.map(q => gaze(0, q, { pad: EYE_PAD, withRunnels: false })),
      ...Array.from({ length: MEM_STEPS }, (_, k) => gaze((k + 1) / MEM_STEPS, 1, { pad: EYE_PAD, withRunnels: false }))];
    strip('gigi_gaze', gazes, { top: EYE_PAD, keep: true, extra: { pupil: PUPIL_STEPS, membrane: MEM_STEPS } });
    const lobes = LOBE_ANGLES.map(a => leaveTail(LOBE_SINK, a, 0, false));
    strip('gigi_lobe', lobes, { extra: { angles: LOBE_ANGLES, sink: LOBE_SINK, pivot: LOBE_PIVOT } });
    // Father's brass hook, free: the leaving frame with it less the one without, hung from `at` on the slack line
    const [withHook, without] = [leave(0, 0, true), leave(0, 0, false)], hook = layer();
    for (let i = 0; i < W * H; i++) if (withHook[i] !== without[i]) hook[i] = withHook[i];
    strip('gigi_hook', [hook], { extra: { at: HOOK_AT } });
    const t = toothIcon(), [c, g] = canvas(16, 16), im = g.createImageData(16, 16), d = new Uint32Array(im.data.buffer);
    for (let y = 0; y < 16; y++) for (let x = 0; x < 16; x++) { const v = t[y * W + x]; if (v) d[y * 16 + x] = 0xff000000 | (v & 0xff) << 16 | (v >> 8 & 0xff) << 8 | v >> 16 & 0xff; }
    g.putImageData(im, 0, 0);
    png('fish/gigi_tooth.png', c);
  };
})();
