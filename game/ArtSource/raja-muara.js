'use strict';
/* Fishing part, Raja Muara: the old guardian of the estuary, as mock B (docs/superpowers/specs/2026-12-05-raja-muara-mock.html)
   draws him in makeKing, and Father's brass hook. Writes under fish/ in game/Assets/Resources/Art:
   - raja_muara.png: 24 frames in a row, frame = swim (0-3) + 4 * eye (0 ahead, 1 at Satria, 2 shut) + 12 * (hook gone);
   - raja_muara.json: a frame's size, and where the brass hook sits in his lip (frame-local, top row 0);
   - hook.png: the brass hook, for its card; hook_small.png: the same in Satria's hand and in flight;
   - book/king.png: the journal's Legenda page, 8 frames in a row, frame = swim (0-3) + 4 * bob (0-1), hook gone.
   FishingScene tints the part of him under the water with the sea's colour (the mock's drawKing). */
(() => {
  const { canvas, png, json } = BAKE;
  const INK = '#2a1b22', PUPIL = '#1b1016', WHITE = '#ffffff';
  const R = (g, x, y, w, h, c) => { g.fillStyle = c; g.fillRect(x, y, w, h); };
  const hash = n => { const s = Math.sin(n * 127.1 + 311.7) * 43758.5453; return s - Math.floor(s); };
  const KC = { hi: '#9ee6c4', light: '#5cc9a3', mid: '#3aa287', dark: '#2b7a6c', deep: '#1f5552', b: '#d6e38c', B: '#a8c25c', f: '#3aa287', F: '#1f5552',
    glow: '#7fe8ff', glow2: '#d8fbff', bar0: '#f4f3f7', bar1: '#b3b3cb', scar: '#9ee6c4', iron0: '#dfe4ee', iron1: '#7a8398', brass0: '#fff0b3', brass1: '#f7cf6a', brass2: '#a8732f', iris: '#d9a443' };
  const KL = 84, KH = 17;

  // The mock's makeKing, as it stands: a grid of colours (null for clear), its mouth (the brass hook) and its eye.
  function makeKing(fr, look = 0, blink = false, brass = true) {
    const L = KL, H = KH, tailW = 17, tailH = 17, W = L + tailW + 10, Ht = Math.ceil(H * 2) + 26, ox = 6, cy = Math.floor(Ht / 2) + 2, c = KC;
    const g = Array.from({ length: Ht }, () => Array(W).fill(null));
    const set = (x, y, col) => { if (col && x >= 0 && y >= 0 && x < W && y < Ht) g[y][x] = col; };
    const get = (x, y) => (x >= 0 && y >= 0 && x < W && y < Ht) ? g[y][x] : null;
    const s = [0, 1, 0, -1][fr], bend = x => Math.round(s * Math.max(0, (x / L - .6) / .4) * 2.4);
    const prof = u => u < .3 ? .62 + .38 * Math.sqrt(u / .3) : 1 - .66 * Math.pow((u - .3) / .7, 1.5);
    const top = [], bot = [];
    for (let x = 0; x < L; x++) { const h = prof(x / (L - 1)) * H; top[x] = Math.round(cy - h); bot[x] = Math.round(cy + h * .9); }
    const at = (u, v) => { const x = Math.min(L - 1, Math.max(0, Math.round(u * (L - 1)))); return [ox + x, Math.round(top[x] + (bot[x] - top[x]) * v) + bend(x)]; };
    // a broad rounded tail with its rays
    const tb = bend(L - 1), root = (bot[L - 1] - top[L - 1]) / 2;
    for (let i = 0; i < tailW; i++) {
      const k = i / (tailW - 1), half = Math.round(root + (tailH - root) * Math.sin(Math.min(1, k * 1.25) * Math.PI / 2) - (k > .82 ? (k - .82) * 22 : 0)), dy = tb + Math.round(s * k * 2.6);
      for (let y = -half; y <= half; y++) set(ox + L - 1 + i, cy + y + dy, Math.abs(y) === half || (k > .2 && (y + 40) % 4 === 0) ? c.F : (y < 0 ? c.f : c.dark));
    }
    // the body, lit from the top left
    for (let x = 0; x < L; x++) {
      const u = x / (L - 1), back = u > .72;
      for (let y = top[x]; y <= bot[x]; y++) {
        const v = (y - top[x]) / Math.max(1, bot[x] - top[x]);
        set(ox + x, y + bend(x), v < .07 ? (u < .7 ? c.hi : c.light) : v < .3 ? (back ? c.deep : c.dark) : v < .5 ? (back ? c.dark : c.mid) : v < .66 ? (back ? c.mid : c.light) : v < .9 ? c.b : c.B);
      }
    }
    // fins: a spiny crown and a soft second dorsal, the anal fin, a big fan of a pectoral
    const fin = (x0u, x1u, h, spiny, under) => {
      const x0 = Math.round(x0u * (L - 1)), x1 = Math.round(x1u * (L - 1));
      for (let x = x0; x <= x1; x++) {
        const k = (x - x0) / Math.max(1, x1 - x0), hh = Math.max(1, Math.round(h * (spiny ? (k < .1 ? .5 + k * 5 : 1 - (k - .1) * .45) : Math.sin(Math.min(1, k * 1.1) * Math.PI * .5 + .4))));
        for (let d = 1; d <= hh; d++) set(ox + x, (under ? bot[x] + d : top[x] - d) + bend(x), d === hh || (spiny && x % 3 === 0) ? c.F : c.f);
      }
    };
    fin(.2, .6, 8, true); fin(.6, .82, 6, false); fin(.6, .8, 6, false, true); fin(.36, .42, 4, false, true);
    // scales, a few deliberate rows, not a texture over everything
    for (let x = Math.round(L * .32); x < L * .8; x += 5) for (let j = 0; j < 3; j++) {
      if (hash(x * 3 + j) < .45) continue; const [px, py] = at(x / (L - 1), .32 + j * .09); const o = j % 2 ? 2 : 0, col = j < 2 ? c.deep : c.dark;
      set(px + o, py, col); set(px + o + 1, py + 1, col); set(px + o + 2, py + 1, col); set(px + o + 3, py, col);
    }
    // the old scars, the barnacles, the lights along his flank
    for (const [u0, v0, n] of [[.5, .3, 7], [.63, .36, 5], [.24, .5, 4]]) for (let i = 0; i < n; i++) { const [px, py] = at(u0 + i / (L - 1), v0 + i * .04); set(px, py, c.scar); }
    for (const [u, v] of [[.08, .06], [.11, .1], [.14, .05], [.24, .04], [.27, .07], [.3, .03]]) { const [px, py] = at(u, v); set(px, py, c.bar0); set(px + 1, py, c.bar1); set(px, py + 1, c.bar1); set(px + 1, py + 1, INK); }
    for (let x = Math.round(L * .22); x < L * .9; x += 6) { const [px, py] = at(x / (L - 1), .58); set(px, py, (x + fr) % 12 < 6 ? c.glow : c.glow2); }
    // gill plate and pectoral fan
    const gx = Math.round(L * .2);
    for (let v = .12; v <= .86; v += .06) { const [px, py] = at(gx / (L - 1), v); set(px - (Math.abs(v - .5) > .26 ? 1 : 0), py, c.deep); }
    { const [px, py] = at((gx + 3) / (L - 1), .5); for (let r = 0; r < 7; r++) for (let i = 0; i < 11 - r; i++) set(px + i, py + r, i === 10 - r || (r % 2 === 1 && i > 1) ? c.F : c.f); }
    // a heavy jaw, the hooks of Bellwood's fishermen in his lip
    const [, my] = at(0, .64); for (let i = 0; i < 9; i++) set(ox + i, my + (i > 6 ? 1 : 0), c.deep); for (let i = 0; i < 7; i++) set(ox + i, my + 1, c.b);
    const hook = (hx, hy, c0, c1) => { set(hx, hy, c0); set(hx, hy + 1, c0); set(hx, hy + 2, c1); set(hx + 1, hy + 3, c1); set(hx + 2, hy + 2, c0); set(hx - 1, hy, '#e6ebf3'); set(hx - 2, hy - 1, '#e6ebf3'); };
    hook(ox + 2, my + 1, c.iron0, c.iron1); hook(ox + 5, my + 2, c.iron0, c.iron1); hook(ox + 8, my + 2, c.iron0, c.iron1);
    if (brass) hook(ox + 3, my - 3, c.brass0, c.brass2);
    // the old, knowing eye under a heavy brow
    {
      const [ex, ey] = at(.1, .3);
      for (let i = -3; i <= 3; i++) set(ex + i, ey - 4, c.deep);
      for (let dy = -2; dy <= 2; dy++) for (let dx = -2; dx <= 2; dx++) if (Math.abs(dx) + Math.abs(dy) < 4) set(ex + dx, ey + dy, Math.abs(dx) === 2 || Math.abs(dy) === 2 ? c.brass1 : c.iris);
      if (blink) for (let dx = -2; dx <= 2; dx++) { set(ex + dx, ey - 1, c.dark); set(ex + dx, ey, c.deep); set(ex + dx, ey + 1, c.dark); }
      else { set(ex + look, ey, PUPIL); set(ex + look + 1, ey, PUPIL); set(ex + look, ey + 1, PUPIL); set(ex + look + 1, ey + 1, PUPIL); set(ex + look - 1, ey - 1, WHITE); }
    }
    const o = g.map(r => r.slice());
    for (let y = 0; y < Ht; y++) for (let x = 0; x < W; x++) if (!g[y][x] && (get(x - 1, y) || get(x + 1, y) || get(x, y - 1) || get(x, y + 1))) o[y][x] = INK;
    return { grid: o, mouth: [ox + 3, my - 3], w: W, h: Ht };
  }

  // the brass hook: shank, eye, the bend and its filed-down barb, the D on the shank (the mock's HOOK and smallHook)
  const HOOK = ['....III....', '...IhbbI...', '...Ib.bI...', '....IbI....', '....IhI....', '....IbI....', '....IdI....', '....IbI....', '....IbI....', '.I..IbI....', 'IbI.IbI....', 'IhbIIbI....', '.IbbbbI....', '..IIII.....'];
  const SMALL = ['.II.', 'IbbI', 'Ib.I', '.IbI', '.IbI', 'I.bI', 'IbbI', '.II.'];
  const HC = { I: INK, h: KC.brass0, b: KC.brass1, d: KC.brass2 };
  function rows(rs) {
    const [c, g] = canvas(rs[0].length, rs.length);
    rs.forEach((row, y) => [...row].forEach((ch, x) => { if (ch !== '.') R(g, x, y, 1, 1, HC[ch]); }));
    return c;
  }

  const prev = PARTS.fishing;
  PARTS.fishing = () => {
    prev();
    const frames = [];
    for (const gone of [false, true]) for (const eye of [0, 1, 2]) for (let fr = 0; fr < 4; fr++) frames.push(makeKing(fr, eye === 1 ? -1 : 0, eye === 2, !gone));
    const { w, h, mouth } = frames[0];
    const [c, g] = canvas(w * frames.length, h);
    frames.forEach((f, i) => f.grid.forEach((row, y) => row.forEach((col, x) => { if (col) R(g, i * w + x, y, 1, 1, col); })));
    png('fish/raja_muara.png', c);
    json('fish/raja_muara.json', { w, h, frames: frames.length, mouth });
    png('fish/hook.png', rows(HOOK));
    png('fish/hook_small.png', rows(SMALL));
    // the journal's Legenda page: him without the hook, swimming (frame f) at two bobs (b), drawn at (30, 64 + b) on a
    // page whose water line is y 101; under it he is mixed with the water's blue, by row as the scene does
    const [kc, kg] = canvas(w * 8, h);
    for (let b = 0; b < 2; b++) for (let f = 0; f < 4; f++) frames[12 + f].grid.forEach((row, y) => row.forEach((col, x) => {
      if (!col) return;
      const page = 64 + b + y, m = page < 101 ? 0 : page % 2 ? .62 : .5;
      const c = [1, 3, 5].map(i => parseInt(col.slice(i, i + 2), 16)), to = [206, 218, 240];
      R(kg, (f + 4 * b) * w + x, y, 1, 1, `rgb(${c.map((v, i) => Math.round(v + (to[i] - v) * m)).join(',')})`);
    }));
    png('book/king.png', kc);
  };
})();
