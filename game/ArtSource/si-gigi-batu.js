'use strict';
/* Fishing part, Si Gigi Batu: the deep-sea mythic, ported from Neon's approved drawing
   (docs/superpowers/specs/2026-12-05-si-gigi-batu-art/neon_draw_2.py and neon_beats.py, diffed against layer-*.png there).
   Every beat is drawn on the fishing scene's 320 x 180 grid, in scene pixels. Writes under fish/ in
   game/Assets/Resources/Art, each layer a row of equal frames cropped to the frames' common box, with
   { w, h, frames, x, y } (x, y: the box's top-left in the scene):
   - gigi_fin: the torn fin and its wake, 3 frames (the wake and spray moving);
   - gigi_shadow: the vast shape under the sea, 2 frames: under the fin, then under the jetty;
   - gigi_rise: the 3/4 head and jaws, 2 frames, open and closed; `corner` is where the line and the brass hook sit;
   - gigi_eye: the full-frame eye, 5 frames, the membrane rolling up;
   - gigi_tail: the tail lobe sweeping up out of the wake, 4 frames, the last as Neon drew it; `hook` is the free
     brass hook, where the slack line ends;
   - gigi_tooth: the card's icon, one tooth.
   The line, the float and what stands in front of him (the jetty, the lamp) are the scene's own: Neon took those
   from his base captures, so they are not here. PIL's filled polygon is reproduced exactly (Pillow 12.2's
   polygon_generic), so the masks match his pixel for pixel. */
(() => {
  const { canvas, png, json } = BAKE;
  const W = 320, H = 180;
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
  const EYE_DEPTH = C(40, 28, 54), EYE_GLOSS = C(70, 64, 104), MEM_SHADOW = C(152, 160, 200), MEM_RIM = C(216, 188, 208);

  // Python's round (half to even) and the C library's roundf (half away from zero)
  const pyRound = v => { const f = Math.floor(v), d = v - f; return d > .5 ? f + 1 : d < .5 ? f : f % 2 === 0 ? f : f + 1; };
  const roundf = v => v >= 0 ? Math.floor(v + .5) : -Math.floor(-v + .5);
  const floorDiv = (a, b) => Math.floor(a / b);
  const layer = () => new Uint32Array(W * H);

  // PIL's ImageDraw.polygon(fill=1) on a "1" image: its edge list, its scanline with the corner fix, float32 math
  // (the scanline x is one fused multiply-add, as clang builds it)
  function fillPolygon(pts) {
    const m = new Uint8Array(W * H), n = pts.length;
    const hline = (x0, y, x1) => {
      if (y < 0 || y >= H) return;
      if (x0 < 0) x0 = 0; else if (x0 >= W) return;
      if (x1 < 0) return; else if (x1 >= W) x1 = W - 1;
      for (let x = x0; x <= x1; x++) m[y * W + x] = 1;
    };
    if (!n) return m;
    const edge = (x0, y0, x1, y1) => ({ xmin: Math.min(x0, x1), xmax: Math.max(x0, x1), ymin: Math.min(y0, y1), ymax: Math.max(y0, y1), x0, y0, dx: y0 === y1 ? 0 : Math.fround((x1 - x0) / (y1 - y0)) });
    const e = [];
    for (let i = 0; i < n - 1; i++) {
      const [x0, y0] = pts[i], [x1, y1] = pts[i + 1];
      if (y0 === y1 && i !== 0 && y0 === pts[i - 1][1]) {
        const last = e[e.length - 1];
        if (x1 > x0 && x0 > pts[i - 1][0]) { last.xmax = x1; continue; }
        if (x1 < x0 && x0 < pts[i - 1][0]) { last.xmin = x1; continue; }
      }
      e.push(edge(x0, y0, x1, y1));
    }
    if (pts[n - 1][0] !== pts[0][0] || pts[n - 1][1] !== pts[0][1]) e.push(edge(pts[n - 1][0], pts[n - 1][1], pts[0][0], pts[0][1]));
    let ymin = H - 1, ymax = 0;
    const table = [];
    for (const d of e) {
      ymin = Math.min(ymin, d.ymin); ymax = Math.max(ymax, d.ymax);
      if (d.ymin === d.ymax) { hline(d.xmin, d.ymin, d.xmax); continue; }
      table.push(d);
    }
    ymin = Math.max(ymin, 0); ymax = Math.min(ymax, H);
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
  const mask = poly => fillPolygon(poly.map(([x, y]) => [pyRound(x), pyRound(y)]));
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
  // the point and unit tangent at arc length s along the curve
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

  // a canvas of colours with Neon's put (rounded, clipped) and his Bresenham line
  function paper() {
    const px = layer();
    const get = (x, y) => px[y * W + x];
    const set = (x, y, c) => { px[y * W + x] = c; };
    const put = (x, y, c) => { const xi = pyRound(x), yi = pyRound(y); if (xi >= 0 && xi < W && yi >= 0 && yi < H) px[yi * W + xi] = c; };
    function line(x0, y0, x1, y1, c, clip = null, thick = 1) {
      x0 = pyRound(x0); y0 = pyRound(y0); x1 = pyRound(x1); y1 = pyRound(y1);
      const dx = Math.abs(x1 - x0), dy = -Math.abs(y1 - y0), sx = x0 < x1 ? 1 : -1, sy = y0 < y1 ? 1 : -1;
      let err = dx + dy;
      for (;;) {
        for (let t = 0; t < thick; t++) { const yi = y0 + t; if (x0 >= 0 && x0 < W && yi >= 0 && yi < H && (!clip || clip[yi * W + x0])) px[yi * W + x0] = c; }
        if (x0 === x1 && y0 === y1) break;
        const e2 = 2 * err;
        if (e2 >= dy) { err += dy; x0 += sx; }
        if (e2 <= dx) { err += dx; y0 += sy; }
      }
    }
    // draw_continuous_curve: the curve's points joined, clipped to a mask
    const curve = (pts, c, clip = null) => { for (let i = 0; i < pts.length - 1; i++) line(pts[i][0], pts[i][1], pts[i + 1][0], pts[i + 1][1], c, clip); };
    // smooth lone pixels inside flat colour bands: a pixel takes the colour five of its eight neighbours share
    function despeckle(m, colours, passes = 2) {
      for (let p = 0; p < passes; p++) {
        const snap = [];
        for (let y = 1; y < H - 1; y++) for (let x = 1; x < W - 1; x++) {
          if (!m[y * W + x] || !colours.has(get(x, y))) continue;
          const count = new Map();
          for (let dx = -1; dx <= 1; dx++) for (let dy = -1; dy <= 1; dy++) if (dx || dy) { const c = get(x + dx, y + dy); count.set(c, (count.get(c) || 0) + 1); }
          for (const [c, k] of count) if (k >= 5 && c !== get(x, y) && colours.has(c)) snap.push([x, y, c]);
        }
        for (const [x, y, c] of snap) set(x, y, c);
      }
    }
    // ink on the outer silhouette, only where it stands in the air above the waterline
    function airOutline(m, wl, xMin = 0, xMax = W) {
      const ink = [];
      for (let y = 0; y < H; y++) for (let x = xMin; x < xMax; x++) {
        if (m[y * W + x] || y >= wl(x)) continue;
        for (const [dx, dy] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) {
          const nx = x + dx, ny = y + dy;
          if (nx >= 0 && nx < W && ny >= 0 && ny < H && m[ny * W + nx] && ny < wl(nx)) { ink.push([x, y]); break; }
        }
      }
      for (const [x, y] of ink) set(x, y, INK);
    }
    // one of his teeth: a broad blade along (dirX, dirY), bevelled in three tones, with an optional socket crease
    function tooth(bx, by, dirX, dirY, length, halfW, hi, mid, shade, { root = null, chipped = false, curve = 0, full = null, allowedRoot = null } = {}) {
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
      const mp = mask(poly), ys = poly.map(p => p[1]), xs = poly.map(p => p[0]);
      const y0 = Math.max(0, Math.trunc(Math.min(...ys)) - 2), y1 = Math.min(H, Math.trunc(Math.max(...ys)) + 3);
      const x0 = Math.max(0, Math.trunc(Math.min(...xs)) - 2), x1 = Math.min(W, Math.trunc(Math.max(...xs)) + 3);
      if (root !== null) for (let y = y0; y < y1; y++) for (let x = x0; x < x1; x++) {
        if (mp[y * W + x] || (x - bx) * ux + (y - by) * uy >= 2 || !get(x, y)) continue;
        if (allowedRoot && !allowedRoot[y * W + x]) continue;
        if ([[1, 0], [-1, 0], [0, 1], [0, -1]].some(([dx, dy]) => x + dx >= 0 && x + dx < W && y + dy >= 0 && y + dy < H && mp[(y + dy) * W + x + dx])) set(x, y, root);
      }
      for (let y = y0; y < y1; y++) for (let x = x0; x < x1; x++) {
        if (!mp[y * W + x]) continue;
        const vx = x - bx, vy = y - by, along = vx * ux + vy * uy, across = vx * nx + vy * ny;
        const hw = Math.max(0.75, halfW * (1 - along / Math.max(1, length)));
        set(x, y, along < 1 ? shade : across > hw * 0.22 ? hi : across < -hw * 0.26 ? shade : mid);
        if (full) full[y * W + x] = 1;
      }
    }
    return { px, get, set, put, line, curve, despeckle, airOutline, tooth };
  }

  /* ---- The jaws rise (neon_draw_2.render_rise), open as Neon drew them, or closed: the lower jaw swung shut, its lip
     along the upper lip, the upper teeth hanging over it. ---- */
  function rise(closed = false) {
    const { px, set, put, line, despeckle, tooth } = paper();
    // shut, the lower jaw's control points lie along the upper lip and the far upper arch
    const at = (open, shut) => closed ? shut : open;

    // 1. the submerged mass under the sea
    const subM = mask([[214, 146], [320, 144], [320, 178], [262, 178], [255, 162], [222, 161], [214, 152]]);
    for (let y = 145; y < H; y++) for (let x = 212; x < W; x++) {
      if (!subM[y * W + x] || (y >= 164 && x < 258)) continue;
      set(x, y, y % 4 === 0 && (floorDiv(x, 5) + y) % 3 === 0 ? SEA_MID : y % 2 === 0 && x < 248 ? SEA_DARK : SUB_DARK);
    }

    // 2. the breaching silhouette: snout overhanging the jetty, the upper jaw's arch, the lower jaw, the chin and throat
    const dorsal = catmullRom([[168, 16], [182, 8], [206, 0], [238, -8], [330, -10]], 14);
    const snoutUnder = catmullRom([[168, 16], [171, 22], [179, 27], [187, 32]], 10);
    const upperLip = catmullRom([[187, 32], [206, 37], [225, 48], [242, 61], [256, 75]], 14);
    const lowerLip = catmullRom(at([[256, 75], [245, 90], [230, 100], [213, 103]], [[256, 75], [242, 61], [225, 48], [206, 37]]), 14);
    const chin = catmullRom(at([[213, 103], [212, 108], [214, 114], [217, 121], [221, 130], [221, 140], [219, 150]], [[206, 37], [203, 44], [207, 52], [213, 62], [219, 78], [221, 104], [219, 150]]), 10);
    const bodyM = mask([...dorsal, [330, 152], [219, 150], ...rev(chin), ...rev(lowerLip), ...rev(upperLip), ...rev(snoutUnder)]);
    const pecPoly = catmullRom([[292, 114], [308, 125], [322, 138], [324, 152], [288, 150]], 6);
    const pecM = mask(pecPoly);

    // the open mouth in 3/4: the far upper and lower arches meet at the recessed far corner
    const farUpper = catmullRom([[187, 32], [189, 38], [200, 46], [213, 58], [225, 70]], 12);
    const farLower = catmullRom(at([[225, 70], [219, 82], [213, 94], [213, 103]], [[225, 70], [213, 58], [200, 46], [189, 38]]), 12);
    const none = new Uint8Array(W * H); // shut, there is no mouth to see into
    const gapeM = closed ? none : mask([...upperLip, ...lowerLip, ...rev(farLower), ...rev(farUpper)]);
    const hingeM = closed ? none : mask(catmullRom([[218, 63], [225, 70], [221, 79], [224, 71], [220, 64]], 4));
    const full = new Uint8Array(W * H);
    for (let i = 0; i < W * H; i++) full[i] = bodyM[i] || gapeM[i] || pecM[i] || hingeM[i];
    const B = (x, y) => bodyM[y * W + x], G = (x, y) => gapeM[y * W + x];

    const leftEdge = new Map(), dorsalY = new Map();
    for (let y = 0; y < H; y++) for (let x = 160; x < W; x++) if (B(x, y)) { leftEdge.set(y, x); break; }
    for (let x = 165; x < W; x++) for (let y = 0; y < H; y++) if (B(x, y)) { dorsalY.set(x, y); break; }

    // 3. curved sculptural bands: the countershaded belly lit by the lamp, the stone-blue back
    for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) {
      if (!B(x, y)) continue;
      let bellyX = 247 + 7.5 * Math.sin((y - 75) * 0.085), belly, c;
      if (y < 78) belly = false;
      else if (y < 106) belly = x < 254 - 4 * (1 - (y - 78) / 28);
      else { bellyX += Math.max(0, y - 106) * 1.15; belly = x < bellyX; }
      if (belly) {
        const lamp = Math.hypot((x - 204) * 1.05, (y - 103) * 0.92), rim = x - (leftEdge.has(y) ? leftEdge.get(y) : x);
        if (lamp < 34 && y < 134 && rim < 4) c = rim < 2 && lamp < 26 ? LAMP_HI : LAMP_WARM;
        else if (lamp < 34 && y < 134 && rim < 9) c = BELLY_LIGHT;
        else { const fromEdge = bellyX - x; c = fromEdge > 16 ? BELLY_LIGHT : fromEdge > 6 ? BELLY_MID : BELLY_SHADE; }
      } else {
        const ridge = 14 + Math.max(0, x - 172) * 0.34 + 0.0022 * Math.max(0, x - 190) ** 2, off = y - ridge;
        const backWrap = Math.max(0, (x - 244) * 0.65 - y * 0.32), flank = Math.max(0, (x - 266) * 0.38 + Math.max(0, y - 82) * 0.25);
        let v = Math.abs(off) * 0.42 + backWrap * 0.95 + flank * 0.55;
        v -= 10.5 * Math.max(0, Math.min(1, (262 - x) / 34)) * Math.max(0, Math.min(1, (74 - y) / 28));
        c = v < 5.5 ? SKIN_LIGHT : v < 18 ? SKIN_MID : v < 33 ? SKIN_DARK : SKIN_DEEP;
        const top = y - (dorsalY.has(x) ? dorsalY.get(x) : 0);
        if (top <= 2 && x < 236) c = top <= 1 && x < 218 ? SKIN_HI : SKIN_LIGHT;
        else if (top <= 5 && x < 216) c = SKIN_LIGHT;
        if (x >= 252 && x <= 272 && y >= 72 && y <= 98) { const crease = (y - 75) - (x - 255) * 0.85; if (crease >= -2.5 && crease <= 3.5) c = crease < 0.8 ? SKIN_DEEP : SKIN_DARK; }
      }
      set(x, y, c);
    }
    despeckle(bodyM, new Set([SKIN_DEEP, SKIN_DARK, SKIN_MID, SKIN_LIGHT, BELLY_SHADE, BELLY_MID, BELLY_LIGHT]));

    for (let y = 112; y < 152; y++) for (let x = 286; x < W; x++) if (pecM[y * W + x]) {
      const e = (y - 114) - (x - 292) * 0.88;
      set(x, y, e < -3 ? SKIN_LIGHT : e < 7 ? SKIN_MID : e < 18 ? SKIN_DARK : SKIN_DEEP);
    }
    // the lamp's warm rim on the wet snout's underside
    for (const [lx, ly] of snoutUnder) {
      const xi = pyRound(lx), yi = pyRound(ly);
      if (xi >= 0 && xi < W && yi >= 0 && yi < H && B(xi, yi)) { put(xi, yi, LAMP_WARM); if (yi - 1 >= 0 && B(xi, yi - 1)) put(xi, yi - 1, SKIN_LIGHT); }
    }

    // 4. the mouth's inside: a vaulted palate, the deep plum gullet, the tongue
    for (let y = 60; y < 82; y++) for (let x = 214; x < 228; x++) if (hingeM[y * W + x] && !B(x, y)) set(x, y, SKIN_DEEP);
    for (let y = 28; y < 108; y++) for (let x = 180; x < 260; x++) {
      if (!G(x, y)) continue;
      const dx = (x - 236) / 19, dy = (y - 70) / 15, u = dx * 0.86 + dy * 0.51, v = -dx * 0.51 + dy * 0.86, d = Math.hypot(u, v * 1.08);
      set(x, y, d < 0.96 ? THROAT_DEEP : d < 1.65 ? THROAT_MID : y < 52 ? GUM_DARK : THROAT_MID);
    }
    const tongueM = mask(catmullRom([[216, 100], [224, 88], [236, 82], [247, 81], [242, 93], [229, 101], [218, 103]], 8));
    const tTop = new Map(), T = (x, y) => tongueM[y * W + x] && G(x, y);
    for (let x = 214; x < 250; x++) for (let y = 78; y < 105; y++) if (T(x, y)) { tTop.set(x, y); break; }
    for (let y = 78; y < 105; y++) for (let x = 214; x < 250; x++) if (T(x, y)) set(x, y, y - (tTop.has(x) ? tTop.get(x) : y) <= 2 && x < 241 ? GUM_DARK : THROAT_MID);

    // 5. the far gums and the far teeth, staggered between the near ones
    const MOUTH = [233, 71];
    const farUpIn = mask([...farUpper, ...rev(offsetToward(farUpper, t => 2.6 - 0.9 * t, MOUTH, 1))]);
    for (let y = 30; y < 74; y++) for (let x = 182; x < 228; x++) if (farUpIn[y * W + x] && G(x, y)) set(x, y, y < 38 ? GUM_MID : GUM_DARK);
    const farLowIn = mask([...farLower, ...rev(offsetToward(farLower, t => 2 + 0.6 * t, MOUTH, 1))]);
    for (let y = 68; y < 106; y++) for (let x = 210; x < 228; x++) if (farLowIn[y * W + x] && G(x, y)) set(x, y, GUM_DARK);
    const fuCum = curveLengths(farUpper), fuLen = fuCum[fuCum.length - 1];
    if (!closed) for (const [frac, length, hw, dx, dy] of [[0.44, 7.8, 2.3, -0.06, 1], [0.63, 6.8, 2.1, 0, 1], [0.80, 5.4, 1.7, 0.08, 1]]) {
      const [bx, by] = sampleArclen(farUpper, fuCum, frac * fuLen);
      tooth(bx + 1.4, by + 0.6, dx, dy, length, hw, TOOTH_MID, TOOTH_SHADE, TOOTH_DEEP, { root: THROAT_DEEP, full, allowedRoot: gapeM });
    }
    const flCum = curveLengths(farLower), flLen = flCum[flCum.length - 1];
    if (!closed) for (const [frac, length, hw, dx, dy] of [[0.35, 4.6, 1.5, 0.08, -1], [0.57, 5.6, 1.7, 0, -1], [0.77, 6.0, 1.8, -0.05, -1]]) {
      const [bx, by] = sampleArclen(farLower, flCum, frac * flLen);
      tooth(bx + 1.6, by - 0.4, dx, dy, length, hw, TOOTH_MID, TOOTH_SHADE, TOOTH_DEEP, { root: THROAT_DEEP, full, allowedRoot: gapeM });
    }

    // 6. the near gums, shaded under the snout with a wet highlight, and the skinned lower jaw
    const uFold = mask([...offsetToward(upperLip, t => 1.9 * (1 - 0.3 * t), MOUTH, -1), ...rev(upperLip)]);
    const uGum = mask([...upperLip, ...rev(offsetToward(upperLip, t => 4.8 * (1 - 0.48 * t), MOUTH, 1))]);
    const uTop = mask([...upperLip, ...rev(offsetToward(upperLip, t => 1.5 * (1 - 0.30 * t), MOUTH, 1))]);
    const uMid = mask([...upperLip, ...rev(offsetToward(upperLip, t => 3.3 * (1 - 0.42 * t), MOUTH, 1))]);
    for (let y = 28; y < 82; y++) for (let x = 182; x < 262; x++) {
      const i = y * W + x;
      if (uFold[i] && B(x, y)) set(x, y, SKIN_DEEP);
      if (uGum[i] && (G(x, y) || B(x, y)) && !closed) set(x, y, uTop[i] ? (x > 224 ? GUM_DARK : GUM_MID) : uMid[i] && x >= 190 && x < 236 ? GUM_HI : x < 244 ? GUM_MID : GUM_DARK);
    }
    for (let i = 0; i < upperLip.length - 1; i++) line(upperLip[i][0], upperLip[i][1], upperLip[i + 1][0], upperLip[i + 1][1], SKIN_DEEP);
    // shut, the mandible's skin rolls out under the lip, toward where the mouth was
    const lRoll = mask([...offsetToward(lowerLip, () => closed ? 3 : 1.8, MOUTH, closed ? 1 : -1), ...rev(lowerLip)]);
    const lGum = closed ? none : mask([...lowerLip, ...rev(offsetToward(lowerLip, t => 2.8 + 0.8 * t, MOUTH, 1))]);
    for (let y = 0; y < 112; y++) for (let x = 182; x < 262; x++) {
      const i = y * W + x;
      if (lRoll[i] && B(x, y)) set(x, y, x < 222 ? LAMP_WARM : x < 238 ? BELLY_LIGHT : x < 248 ? BELLY_MID : BELLY_SHADE);
      if (lGum[i] && G(x, y)) set(x, y, x < 244 ? GUM_MID : GUM_DARK);
    }
    if (!closed) for (let i = 0; i < lowerLip.length - 1; i++) {
      const [x0, y0] = lowerLip[i], [x1, y1] = lowerLip[i + 1];
      line(x0, y0, x1, y1, x0 < 224 ? GUM_DARK : x0 < 246 ? BELLY_SHADE : SKIN_DARK);
    }
    for (let dy = -2; dy < 3; dy++) for (let dx = -4; dx < 1; dx++) if (G(254 + dx, 75 + dy)) set(254 + dx, 75 + dy, dx > -2 ? THROAT_DEEP : THROAT_MID);

    // 7. the stone teeth, spaced by arc length, the second one chipped; the lower row holds
    const uCum = curveLengths(upperLip), uLen = uCum[uCum.length - 1];
    [[7.2, 11.6, 3.7, -0.22, 0.97, false, 0.3], [16.6, 11.2, 3.5, -0.28, 0.96, true, 0.4], [25.6, 10.2, 3.3, -0.35, 0.94, false, 0.4], [34.2, 9.2, 3.0, -0.42, 0.91, false, 0.4],
      [42.4, 8.0, 2.7, -0.48, 0.88, false, 0.3], [50.0, 6.8, 2.4, -0.54, 0.84, false, 0.2], [57.0, 5.6, 2.0, -0.59, 0.81, false, 0.1], [63.2, 4.5, 1.6, -0.63, 0.78, false, 0.0]]
      .forEach(([s, length, hw, dx, dy, chipped, curve], idx) => {
        let [bx, by, tx, ty] = sampleArclen(upperLip, uCum, s), nx = -ty, ny = tx;
        if ((MOUTH[0] - bx) * nx + (MOUTH[1] - by) * ny < 0) { nx = -nx; ny = -ny; }
        const inset = 3 * (1 - 0.52 * (s / uLen));
        tooth(bx + nx * inset, by + ny * inset, dx, dy, length, hw, idx === 0 ? LAMP_HI : TOOTH_HI, TOOTH_MID, TOOTH_SHADE, { root: GUM_DARK, chipped, curve, full, allowedRoot: gapeM });
      });
    const lCum = curveLengths(lowerLip);
    [[8.5, 4.0, 1.4, -0.48, -0.88, 0.0], [15.2, 5.2, 1.7, -0.43, -0.90, 0.1], [22.2, 6.4, 1.9, -0.38, -0.92, 0.2], [29.4, 7.4, 2.1, -0.33, -0.94, 0.2],
      [36.8, 8.2, 2.3, -0.27, -0.96, 0.2], [44.2, 8.4, 2.4, -0.20, -0.98, 0.1], [51.0, 7.4, 2.1, -0.12, -0.99, 0.0]]
      .forEach(([s, length, hw, dx, dy, curve], idx) => {
        if (closed) return; // shut, the lower teeth are behind the lip
        let [bx, by, tx, ty] = sampleArclen(lowerLip, lCum, s), nx = -ty, ny = tx;
        if ((MOUTH[0] - bx) * nx + (MOUTH[1] - by) * ny < 0) { nx = -nx; ny = -ny; }
        tooth(bx + nx * 1.9, by + ny * 1.9, dx, dy, length, hw, idx >= 4 ? LAMP_HI : TOOTH_HI, idx >= 5 ? LAMP_WARM : TOOTH_MID, TOOTH_SHADE, { root: GUM_DARK, curve, full, allowedRoot: gapeM });
      });

    // 8. the deep-set eye under a heavy angled brow, the membrane's edge showing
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

    // 9. the nostril, five curved gill slits, old healed scars
    line(181, 20, 187, 22, INK); line(182, 19, 187, 21, SKIN_DEEP); line(182, 22, 186, 23, SKIN_LIGHT);
    for (let g = 0; g < 5; g++) {
      const gx0 = 272 + g * 8, gy0 = 81 + g * 5, glen = 24 - Math.abs(g - 2) * 2;
      for (let k = 0; k < glen; k++) {
        const t = k / Math.max(1, glen - 1), xi = pyRound(gx0 - Math.sin(t * Math.PI) * 3.8 - t * 4.5), yi = pyRound(gy0 + k * 0.95);
        if (xi >= 0 && xi < W && yi >= 0 && yi < H && B(xi, yi)) {
          put(xi - 1, yi, g < 3 ? SKIN_LIGHT : SKIN_MID);
          put(xi, yi, t > 0.14 && t < 0.86 ? INK : SKIN_DEEP);
          if (t > 0.1 && t < 0.9) put(xi + 1, yi, SKIN_DEEP);
        }
      }
    }
    for (const sc of [[[246, 36], [258, 42], [271, 47], [282, 50]], [[252, 43], [262, 48], [272, 52]], [[234, 118], [243, 123], [253, 127]]])
      for (const [sx, sy] of catmullRom(sc, 24)) {
        const xi = pyRound(sx), yi = pyRound(sy);
        if (xi >= 0 && xi < W && yi >= 0 && yi < H && B(xi, yi)) { put(xi, yi, yi < 60 ? SKIN_LIGHT : BELLY_LIGHT); put(xi, yi + 1, yi < 60 ? SKIN_DARK : BELLY_SHADE); }
      }

    // 10. the 1 px ink outline round the silhouette, the hanging fangs included
    for (let y = 0; y < 148; y++) for (let x = 0; x < W; x++)
      if (!full[y * W + x] && [[1, 0], [-1, 0], [0, 1], [0, -1]].some(([dx, dy]) => x + dx >= 0 && x + dx < W && y + dy >= 0 && y + dy < H && full[(y + dy) * W + x + dx])) set(x, y, INK);
    for (let i = 0; i < pecPoly.length - 1; i++) {
      const [x0, y0] = pecPoly[i], [x1, y1] = pecPoly[i + 1];
      if (y0 < 145 && x0 < 318) line(x0, y0, x1, y1, SKIN_DEEP);
    }

    // 11. (the line and the brass hook are the scene's, at the jaw corner)
    // 12. the crashing wave collar beside the jetty, its foam pockets, spray, runnels, foreground foam
    const waveM = mask([...catmullRom([[204, 150], [210, 143], [218, 137], [228, 136], [240, 137], [256, 133], [274, 141], [292, 135], [310, 142], [320, 138]], 8),
      ...catmullRom([[320, 156], [294, 158], [264, 156], [238, 158], [214, 154], [200, 151]], 8)]);
    const wTop = new Map();
    for (let x = 198; x < W; x++) for (let y = 114; y < 162; y++) if (waveM[y * W + x]) { wTop.set(x, y); break; }
    for (let y = 114; y < 162; y++) for (let x = 198; x < W; x++) {
      if (!waveM[y * W + x]) continue;
      const d = y - (wTop.has(x) ? wTop.get(x) : y), nearLamp = x < 226 && d < 4, billow = Math.trunc(2.2 * Math.sin(x * 0.22));
      set(x, y, d < 2 ? (nearLamp ? LAMP_HI : FOAM_HI) : d < 5 + Math.max(0, billow) ? (nearLamp && d === 2 ? LAMP_WARM : FOAM_MID) : d < 10 + billow ? FOAM_SHADE
        : y % 2 === 0 && (x + y * 5) % 9 < 4 ? FOAM_SHADE : y % 3 === 0 && (x + y * 3) % 11 < 3 ? FOAM_MID : SEA_MID);
    }
    foamPockets(put, [[217, 139, 4], [229, 138, 5], [255, 138, 6], [275, 146, 5], [293, 141, 6], [311, 147, 5]]);
    for (const [sx, sy, vx, vy, count, warm] of [[214, 122, -1.6, -2.5, 7, true], [219, 120, -0.8, -2.8, 6, true], [209, 134, -1.9, -1.5, 5, true], [170, 20, -0.6, 2.5, 6, false],
      [180, 27, -0.3, 2.7, 5, false], [212, 108, -0.3, 2.4, 5, true], [288, 134, 1.2, -2.4, 5, false]]) {
      if (closed && sy === 108) continue; // the drip off the open chin
      for (let i = 0; i < count; i++) {
        const t = i * 0.9, dx = sx + vx * t, dy = sy + vy * t + 0.24 * t * t;
        put(dx, dy, warm ? (i < 3 ? LAMP_HI : LAMP_WARM) : i < 3 ? FOAM_HI : FOAM_MID);
        if (i < 2) put(dx + 1, dy, warm ? LAMP_WARM : FOAM_MID);
      }
    }
    for (const [rx, ry, rlen] of [[242, 46, 5], [262, 62, 6], [274, 114, 7], [250, 114, 7]])
      for (let k = 0; k < rlen; k++) if (ry + k >= 0 && ry + k < H && B(rx, ry + k)) put(rx, ry + k, k < 2 ? SKIN_HI : SKIN_LIGHT);
    foamRings(put, [[208, 156, 14], [242, 160, 20], [286, 161, 18], [272, 167, 16], [304, 171, 14]], (rx, ry, w) => ry >= 164 && rx - floorDiv(w, 2) < 258);
    return px;
  }

  // a run of whitewater: a bright core, a mid rim, a second row under it
  function foamPockets(put, pockets) {
    for (const [fx, fy, fw] of pockets) for (let dx = floorDiv(-fw, 2); dx < floorDiv(fw, 2) + 1; dx++) {
      put(fx + dx, fy, Math.abs(dx) < floorDiv(fw, 3) ? FOAM_HI : FOAM_MID);
      if (Math.abs(dx) < floorDiv(fw, 2)) put(fx + dx, fy + 1, FOAM_MID);
    }
  }
  // broken horizontal foam dashes on the near water
  function foamRings(put, rings, skip) {
    for (const [rx, ry, w] of rings) {
      if (skip(rx, ry, w)) continue;
      for (let dx = floorDiv(-w, 2); dx < floorDiv(w, 2) + 1; dx++)
        if (Math.abs(dx) > floorDiv(w, 2) - 2 || dx % 3 !== 0) put(rx + dx, ry, Math.abs(dx) < floorDiv(w, 3) ? FOAM_MID : FOAM_SHADE);
    }
  }
  const inHudBar = (x, y) => y >= 165 && x >= 66 && x <= 253;

  /* ---- The torn fin (neon_beats.render_fin), its shadow apart. Frame f moves the wake's foam and the spray. ---- */
  function fin(f = 0) {
    const { px, put, curve, despeckle, airOutline } = paper();
    const finPoly = [
      ...catmullRom([[250, 134], [257, 121], [266, 106], [276, 92], [287, 81], [292, 80]], 14),
      ...catmullRom([[292, 80], [294, 87], [295, 96]], 8),
      [295, 96], [288, 100], [280, 105], [288, 108], [297, 112], // the one big V-tear
      ...catmullRom([[297, 112], [301, 121], [309, 131]], 8),
      [310, 136], [248, 136],
    ];
    const fm = mask(finPoly), F = (x, y) => fm[y * W + x];
    const wl = x => 132.5 - 1.6 * Math.sin((x - 248) * 0.11) - (x - 248) * 0.045;
    const lead = new Map(), right = new Map();
    for (let y = 77; y < 138; y++) for (let x = 246; x < 314; x++) if (F(x, y)) { if (!lead.has(y)) lead.set(y, x); right.set(y, x); }
    for (let y = 77; y < 137; y++) for (let x = 246; x < 314; x++) {
      if (!F(x, y) || y > wl(x) + 2) continue;
      const lx = lead.has(y) ? lead.get(y) : x, rx = right.has(y) ? right.get(y) : x;
      const frac = (x - lx) / Math.max(1, rx - lx), fromLead = x - lx, ht = Math.max(0, Math.min(1, (y - 80) / 52));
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
      for (let k = 0; k < rlen; k++) if (ry + k >= 0 && ry + k < H && F(rx, ry + k) && ry + k < wl(rx) - 2) put(rx, ry + k, k < 2 ? SKIN_HI : SKIN_LIGHT);
    airOutline(fm, x => wl(x) - 1.5, 244, 314);

    // the curling bow wave and the churning wake, no ink at the waterline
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
      for (let k = 0; k < length; k++) if ((k + 2 * f) % 6 !== 4) put(x0 + k, y0 + Math.trunc(k * 0.05), col);
    for (const [sx, sy, vx, vy, count] of [[248, 125, -1.6, -2.1, 5], [253, 122, -0.9, -2.5, 4], [242, 129, -1.8, -1.3, 4]])
      for (let i = 0; i < count; i++) { const t = i * 0.9 + f * 0.3; put(sx + vx * t, sy + vy * t + 0.25 * t * t, i < 2 ? FOAM_HI : FOAM_MID); }
    for (const [rx, ry, rlen] of [[277, 89, 5], [291, 102, 4], [262, 114, 4]])
      for (let k = 0; k < rlen; k++) put(rx - floorDiv(k, 3), ry + 2 * f + k, k < 2 ? FOAM_HI : FOAM_MID);
    return px;
  }

  // the vast shape under the fin (render_fin's), with the storm's wave bands over it
  function finShadow() {
    const px = layer();
    const body = mask(catmullRom([[212, 137], [228, 126], [258, 121], [298, 119], [326, 119], [326, 163], [292, 164], [256, 160], [226, 152], [212, 143]], 12));
    const pec = mask(catmullRom([[254, 139], [232, 150], [216, 159], [236, 163], [268, 158], [288, 146]], 10));
    for (let y = 118; y < 166; y++) for (let x = 210; x < W; x++) {
      const i = y * W + x;
      if (inHudBar(x, y) || !(body[i] || pec[i])) continue;
      const d = Math.hypot((x - 284) / 60, (y - 139) / 21);
      px[i] = y % 5 === 0 && (x + y * 3) % 13 < 4 ? (d < 0.78 ? SEA_DARK : SEA_MID) : d < 0.58 && body[i] ? SUB_CORE : d < 0.88 ? SUB_DARK : SEA_DARK;
    }
    return px;
  }
  // the shape gliding under the jetty in the held breath (render_breath's), the glassy sea's sheen lines over it
  function breathShadow() {
    const px = layer();
    const body = mask(catmullRom([[110, 146], [126, 136], [156, 128], [206, 124], [268, 122], [326, 121], [326, 177], [268, 176], [202, 170], [152, 161], [122, 154], [110, 149]], 14));
    const pecTop = mask(catmullRom([[184, 128], [202, 118], [224, 109], [246, 106], [252, 108], [242, 118], [232, 128]], 12));
    const pecBot = mask(catmullRom([[198, 160], [228, 171], [268, 179], [286, 178], [268, 164], [252, 156]], 12));
    for (let y = 104; y < H; y++) for (let x = 106; x < W; x++) {
      const i = y * W + x;
      if (!(body[i] || pecTop[i] || pecBot[i])) continue;
      const fromSpine = Math.abs(y - (147 + (x - 110) * 0.015));
      px[i] = body[i] ? (fromSpine < 11.5 && x > 136 ? SUB_CORE : fromSpine < 19.5 && x > 120 ? SUB_DARK : SUB_EDGE) : y >= 115 && y <= 169 ? SUB_DARK : SUB_EDGE;
    }
    for (const [sx, sy, sw] of [[134, 138, 22], [186, 133, 30], [248, 130, 38], [164, 151, 26], [222, 148, 34], [274, 154, 30], [268, 165, 24]])
      for (let dx = 0; dx < sw; dx++) { const i = sy * W + sx + dx; if (sx + dx < W && px[i]) px[i] = sy > 138 ? SEA_CALM_3 : SEA_CALM_2; }
    return px;
  }

  /* ---- The gaze (neon_beats.render_gaze): the eye fills the frame; p rolls the membrane up from the front corner. ---- */
  function gaze(p = 0) {
    const { px, get, set, put, curve } = paper();
    const ecx = 186, ecy = 98;
    const crest = x => 32 + (x - 40) * 0.15 + 10 * Math.sin((x - 95) * 0.016);
    const lip = x => 56 + (x - 90) * 0.11 + 6 * Math.sin((x - 135) * 0.022);
    // 1. the head's skin in smooth flat bands, storm-lit from the upper left, the cranium curving dark to the right
    for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) {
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
    // the lamp's warm rim on the lower-left cheek fold
    const rimM = mask([[-8, 184], ...catmullRom([[-8, 146], [18, 154], [48, 166], [72, 184]], 12), [72, 184]]);
    const innerM = mask([[-8, 184], ...catmullRom([[-8, 158], [14, 164], [36, 174], [48, 184]], 12), [48, 184]]);
    for (let y = 144; y < H; y++) for (let x = 0; x < 78; x++) {
      const i = y * W + x;
      if (innerM[i]) set(x, y, x + (H - y) < 34 ? LAMP_WARM : BELLY_MID);
      else if (rimM[i]) set(x, y, get(x, y) === SKIN_MID || get(x, y) === SKIN_DARK ? BELLY_SHADE : BELLY_MID);
    }
    // 2. the skin folds, filled ribbons: the brow furrow, the lid ledge, the under-eye pouch, the cheek, the creases
    const fold = (pts, to, wTop, wMid, wBot, cTop, cMid, cBot) => {
      const c = catmullRom(pts, 16), taper = t => Math.sin(t * Math.PI) ** 0.65;
      const paint = (m, col) => { for (let i = 0; i < W * H; i++) if (m[i]) px[i] = col; };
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
    // 3. the old battle scars: a raised pale ridge over a shadowed cleft
    fold([[14, 10], [46, 26], [78, 42], [105, 59], [124, 73]], [40, 120], 2.4, 2.2, 1.8, SKIN_HI, SKIN_DEEP, SKIN_DARK);
    const sc1 = catmullRom([[22, 14], [54, 30], [84, 46], [112, 64]], 16);
    curve(sc1.map(([x, y]) => [x, y - 1]), SKIN_HI);
    curve(sc1.map(([x, y]) => [x, y + 1]), SKIN_DEEP);
    fold([[26, 28], [56, 43], [85, 59], [108, 73]], [40, 130], 1.8, 1.6, 1.5, SKIN_LIGHT, SKIN_DEEP, SKIN_DARK);
    fold([[252, 135], [276, 145], [304, 154]], [250, 180], 1.8, 1.6, 1.4, SKIN_LIGHT, SKIN_DEEP, SKIN_DARK);

    // 4. the socket, its thick dark lid rim, and the dark glossy eye
    const em = mask(catmullRom([[130, 101], [141, 79], [166, 66], [196, 64], [225, 74], [241, 93], [233, 115], [208, 129], [175, 131], [146, 121], [130, 101]], 14));
    const E = (x, y) => em[y * W + x];
    for (let y = 56; y < 142; y++) for (let x = 120; x < 252; x++) {
      if (E(x, y)) continue;
      let d2 = 99;
      for (let dy = -5; dy < 6; dy++) for (let dx = -5; dx < 6; dx++) { const nx = x + dx, ny = y + dy; if (nx >= 0 && nx < W && ny >= 0 && ny < H && E(nx, ny)) d2 = Math.min(d2, dx * dx + dy * dy); }
      if (d2 <= 4) set(x, y, INK);
      else if (d2 <= 22) set(x, y, y < ecy - 8 ? SKIN_DEEP : y > ecy + 19 && x >= 140 && x <= 222 ? (d2 <= 10 && x < 194 ? SKIN_LIGHT : SKIN_MID) : d2 <= 10 ? SKIN_DEEP : SKIN_DARK);
    }
    for (let y = 60; y < 136; y++) for (let x = 126; x < 246; x++) {
      if (!E(x, y)) continue;
      const dx = (x - ecx) / 55, dy = (y - ecy) / 34, r = Math.hypot(dx, dy);
      let c = r > 0.85 ? EYE_RIM : r > 0.68 ? EYE_DEPTH : PUPIL;
      const sky = Math.hypot((dx + 0.14) / 0.72, (dy + 0.42) / 0.36);
      if (sky < 0.82 && r < 0.86 && dy < -0.10) { if (sky < 0.46 && dy < -0.32) c = EYE_GLOSS; else if (c === PUPIL || c === EYE_DEPTH) c = EYE_RIM; }
      if (dy > 0.74 && dx > -0.45 && dx < 0.35 && E(x, Math.min(H - 1, y + 1)) && !E(x, Math.min(H - 1, y + 2))) c = EYE_GLOSS;
      set(x, y, c);
    }
    // 5. reflected in it, small: the jetty, the lamp, and two ants, Arlo and Satria
    const putEye = (x, y, c) => { const xi = pyRound(x), yi = pyRound(y); if (xi >= 0 && xi < W && yi >= 0 && yi < H && E(xi, yi)) set(xi, yi, c); };
    for (let ry = 98; ry < 113; ry++) for (let rx = 146; rx < 190; rx++) {
      if (!E(rx, ry)) continue;
      const d = Math.hypot((rx - 168) / 22, (ry - 102) / 9.5);
      if (d < 0.92 && get(rx, ry) === PUPIL) set(rx, ry, d < 0.62 ? C(31, 29, 54) : EYE_DEPTH);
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

    // 6. the nictitating membrane rolling up obliquely from the lower front corner
    if (p > 0) {
      const nx = 0.46, ny = -0.888, cut = -42 + p * 80;
      for (let y = 60; y < 136; y++) for (let x = 126; x < 246; x++) {
        if (!E(x, y)) continue;
        const proj = (x - ecx) * nx + (y - ecy) * ny, tang = (x - ecx) * -ny + (y - ecy) * nx;
        const edge = cut + 6.8 * Math.cos(Math.max(-1.45, Math.min(1.45, tang / 44))) - proj;
        if (edge >= 0) set(x, y, edge < 1.5 ? EYE_RIM : edge < 4.2 ? MEM_RIM : edge < 15 ? MEM_LIGHT : edge < 30 ? MEM_MID : MEM_SHADOW);
        else if (edge > -2.2 && get(x, y) !== LAMP_HI && get(x, y) !== LAMP_WARM) set(x, y, PUPIL);
      }
    }
    // 7. sea water running down the risen brow and cheek
    for (const [rx, ry, rlen] of [[78, 18, 15], [134, 16, 12], [220, 22, 14], [276, 46, 17], [56, 86, 14], [258, 126, 14]])
      for (let k = 0; k < rlen; k++) {
        const yi = ry + k;
        if (yi >= 0 && yi < H && !E(rx, yi)) { put(rx, yi, k < 4 ? SKIN_HI : SKIN_LIGHT); if (k === rlen - 1) put(rx, yi + 1, SKIN_HI); }
      }
    return px;
  }

  /* ---- Leaving (neon_beats.render_leave): the boiling wake, the mass gliding deep, the crescent tail lobe.
     sink lowers the tail under the waterline: 0 is Neon's frame, the lobe highest. ---- */
  function leave(sink = 0) {
    const { px, put, curve, despeckle, airOutline } = paper();
    const mass = mask(catmullRom([[206, 140], [224, 132], [256, 128], [292, 127], [326, 126], [326, 176], [274, 174], [258, 163], [224, 159], [208, 151]], 10));
    for (let y = 126; y < H; y++) for (let x = 204; x < W; x++) {
      if (inHudBar(x, y) || !mass[y * W + x]) continue;
      px[y * W + x] = y % 4 === 0 && (floorDiv(x, 4) + y) % 3 === 0 ? SEA_MID : y % 2 === 0 && x < 258 ? SEA_DARK : x > 266 && y > 136 && y < 164 ? SUB_CORE : SUB_DARK;
    }
    const down = ([x, y]) => [x, y + sink];
    const tailPoly = [
      ...catmullRom([[260, 136], [265, 117], [271, 95], [279, 71], [289, 48], [300, 29], [309, 19], [314, 21]].map(down), 14),
      ...[[314, 21], [311, 29], [307, 36], [303, 38], [308, 43]].map(down), // the subterminal notch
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

    // the wide boiling wake where the head went down, foam churning round the tail
    const wm = mask([...catmullRom([[206, 146], [214, 139], [226, 134], [242, 133], [256, 128], [270, 127], [286, 130], [304, 126], [320, 127]], 8),
      ...catmullRom([[320, 155], [298, 156], [274, 155], [248, 157], [226, 154], [210, 151], [204, 148]], 8)]);
    const top = new Map();
    for (let x = 202; x < W; x++) for (let y = 122; y < 159; y++) if (wm[y * W + x]) { top.set(x, y); break; }
    for (let y = 122; y < 159; y++) for (let x = 202; x < W; x++) {
      if (!wm[y * W + x] || inHudBar(x, y)) continue;
      const d = y - (top.has(x) ? top.get(x) : y), nearLamp = x < 228 && d < 4, boil = Math.trunc(2.5 * Math.sin(x * 0.28 + y * 0.14));
      px[y * W + x] = d < 2 ? (nearLamp ? LAMP_HI : FOAM_HI) : d < 5 + Math.max(0, boil) ? (nearLamp && d === 2 ? LAMP_WARM : FOAM_MID) : d < 10 + boil ? FOAM_SHADE
        : y % 2 === 0 && (x + y * 5) % 8 < 3 ? FOAM_SHADE : y % 3 === 0 && (x + y * 3) % 10 < 3 ? FOAM_MID : SEA_MID;
    }
    foamPockets(put, [[222, 139, 8], [238, 136, 10], [252, 140, 9], [232, 146, 11], [249, 148, 10], [264, 132, 9], [284, 134, 9], [304, 131, 8], [274, 144, 10], [296, 146, 9]]);
    foamRings(put, [[214, 155, 16], [246, 159, 22], [284, 159, 22], [274, 166, 18], [304, 169, 16]], (rx, ry, w) => inHudBar(rx - floorDiv(w, 2), ry));
    for (const [sx, sy, vx, vy, count, warm] of [[312, 24, 0.9, 2.3, 6, false], [307, 44, 0.6, 2.6, 7, false], [294, 82, 0.3, 2.8, 6, false], [280, 62, -0.8, 2.4, 5, false],
      [259, 126, -1.6, -2.2, 6, false], [264, 122, -0.9, -2.6, 5, false], [226, 134, -1.2, -1.8, 4, true]]) {
      const lobe = sy < 120; // the curtains off the lobe sink with it
      for (let i = 0; i < count; i++) {
        const t = i * 0.85, y = sy + (lobe ? sink : 0) + vy * t + 0.25 * t * t;
        if (lobe && y > wl(sx + vx * t)) continue;
        put(sx + vx * t, y, warm ? (i < 2 ? LAMP_HI : LAMP_WARM) : i < 3 ? FOAM_HI : FOAM_MID);
      }
    }
    // Father's brass hook, free on the slack line (the line is the scene's), a glint and two drops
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

  // frames side by side, cropped to their common box; (x, y) is the box's top-left in the scene
  function strip(path, frames, extra = {}, keep = false) {
    let x0 = W, y0 = H, x1 = -1, y1 = -1;
    if (keep) { x0 = 0; y0 = 0; x1 = W - 1; y1 = H - 1; }
    else for (const f of frames) for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) if (f[y * W + x]) { x0 = Math.min(x0, x); y0 = Math.min(y0, y); x1 = Math.max(x1, x); y1 = Math.max(y1, y); }
    const w = x1 - x0 + 1, h = y1 - y0 + 1, [c, g] = canvas(w * frames.length, h), im = g.createImageData(w * frames.length, h), d = new Uint32Array(im.data.buffer);
    frames.forEach((f, k) => { for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const v = f[(y0 + y) * W + x0 + x]; if (v) d[y * w * frames.length + k * w + x] = 0xff000000 | (v & 0xff) << 16 | (v >> 8 & 0xff) << 8 | v >> 16 & 0xff; } });
    g.putImageData(im, 0, 0);
    png(`fish/${path}.png`, c);
    const local = Object.fromEntries(Object.entries(extra).map(([k, [x, y]]) => [k, [x - x0, y - y0]]));
    json(`fish/${path}.json`, { w, h, frames: frames.length, x: x0, y: y0, ...local });
  }

  const prev = PARTS.fishing;
  PARTS.fishing = () => {
    prev();
    strip('gigi_fin', [0, 1, 2].map(fin));
    strip('gigi_shadow', [finShadow(), breathShadow()]);
    strip('gigi_rise', [rise(false), rise(true)], { corner: [255, 76] });
    strip('gigi_eye', [0, .2, .41, .7, 1].map(gaze), {}, true);
    strip('gigi_tail', [100, 66, 32, 0].map(leave), { hook: [231, 117] });
    const t = toothIcon(), [c, g] = canvas(16, 16), im = g.createImageData(16, 16), d = new Uint32Array(im.data.buffer);
    for (let y = 0; y < 16; y++) for (let x = 0; x < 16; x++) { const v = t[y * W + x]; if (v) d[y * 16 + x] = 0xff000000 | (v & 0xff) << 16 | (v >> 8 & 0xff) << 8 | v >> 16 & 0xff; }
    g.putImageData(im, 0, 0);
    png('fish/gigi_tooth.png', c);
  };
})();
