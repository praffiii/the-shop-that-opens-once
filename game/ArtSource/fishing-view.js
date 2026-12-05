'use strict';
/* Fishing part, the view: the three floats, the marks drawn over the scene ("!", heart, "z", sparks), Satria's comic
   face panels, the tackle
   box's icons for each bait and rod, the journal, and fish/view.json: the light for each time of day and for rain,
   and each rod's colours. The scene itself (sky, coast, sea, the jetty, its reflections and everything on the water)
   is drawn by FishingScene at runtime from that light, as the mockup fishing-water.html draws it. Writes fish/ under
   game/Assets/Resources/Art. */
(() => {
  const { canvas, png, json } = BAKE;
  const INK = '#2a1b22';
  const R = (g, x, y, w, h, c) => { g.fillStyle = c; g.fillRect(x, y, w, h); };

  // the floats, each standing on the water in its middle column, its foot one row under the water line
  const small = draw => () => { const [c, g] = canvas(5, 8); draw(g); return c; };
  const FC = { I: INK, r: '#f2545b', R: '#b8323e', h: '#ffb0b8', w: '#fffaf0', g: '#c9c2b8' };
  const FLOATS = {
    // a round red-and-white bobber, lit from the top left, with a red tip on a short antenna
    merahputih: () => {
      const rows = ['...r...', '...I...', '..III..', '.IhrrI.', 'IhrrrRI', 'IrrrrRI', 'IwwwwgI', '.IwwgI.', '..III..'];
      const [c, g] = canvas(7, 9);
      rows.forEach((row, y) => [...row].forEach((ch, x) => { if (ch !== '.') R(g, x, y, 1, 1, FC[ch]); }));
      return c;
    },
    bulu: small(g => { R(g, 1, 0, 3, 8, INK); R(g, 2, 1, 1, 2, '#f7a64a'); R(g, 2, 3, 1, 3, '#fff4dc'); R(g, 0, 5, 5, 2, INK); R(g, 1, 5, 3, 1, '#c98a4a'); }),
    labu: small(g => { R(g, 1, 0, 3, 1, INK); R(g, 0, 1, 5, 6, INK); R(g, 1, 7, 3, 1, INK); R(g, 2, 0, 1, 1, '#7a5a2e'); R(g, 1, 2, 3, 4, '#e08a3a'); R(g, 1, 2, 1, 2, '#f7c17a'); R(g, 1, 6, 3, 1, '#a8643a'); }),
  };

  // the marks, from the mockup's sprites
  const MARKS = {
    excl: ['.IIIII.', 'IwwwwwI', 'IwwrwwI', 'IwwrwwI', 'IwwrwwI', 'IwwwwwI', 'IwwrwwI', '.IIIII.', '..II...', '..I....'],
    heart: ['.r.r.', 'rRrrr', 'rrrrr', '.rrr.', '..r..'],
    z: ['www', '..w', '.w.', 'www'],
    spark1: ['.w.', 'www', '.w.'],
    spark2: ['..w..', '..y..', 'wyWyw', '..y..', '..w..'],
    spark3: ['...w...', '...y...', '.......', 'wy.W.yw', '.......', '...y...', '...w...'],
  };
  const MC = { I: INK, w: '#fffaf0', W: '#ffffff', r: '#f2545b', R: '#ffb0b8', y: '#fff0a8' };
  function mark(rows) {
    const [c, g] = canvas(rows[0].length, rows.length);
    rows.forEach((row, y) => [...row].forEach((ch, x) => { if (ch !== '.') R(g, x, y, 1, 1, MC[ch]); }));
    return c;
  }

  // The light. sky: six keys stepped into the sky's bands; sea: far to near; hi and lo: the swell's lit faces and dark
  // backs; road: the sun's or moon's path on the water, brightest first (none under cloud); sun: where, its radius and
  // its rings outside in; moon: where and its radius. stars: the night sky (stars, the milky way, the moon); glow: the
  // plankton lit by anything breaking the water; lamp: the lantern on the jetty lit; beam: the lighthouse turning;
  // window: Theo's studio lit. land: the coast (rock, its dark, the grass, the trees, the edge the light catches, Theo's
  // wall), side: 1 when the light comes from the right. cloud: lit, middle, shade. cumulus: [seed, w, h, y, speed];
  // streaks: [y, x, length]; deck: the overcast's layers, highest last, [edge row, colour]; curtains: rain far out at
  // sea, [x, width]. under: the underwater shot of the AFK film: deep, the water's depth steps from the surface down
  // (the sea's own steps, then lo); sand, lit edge first; weed, tip first; wood, the posts above the water; wet, below
  // it; shell, the mussels; glint, the light caught under the surface; rays, the light's shafts [x, width, length].
  const LIGHT = {
    morning: {
      sky: ['#9fc4ec', '#b4d2f0', '#c9def2', '#dfe6ef', '#f6e6d8', '#ffeccf'], sea: ['#d6e6f4', '#a9c8ee', '#93b6e6', '#7fa3dc', '#6d8fcc'],
      hi: '#e8f2ff', lo: '#56709e', road: ['#fffdf2', '#fff4d6', '#ffe6c4'], sun: { at: [214, 44], r: 11, rings: ['#ffe6c4', '#fff4d6', '#fffdf2'] }, moon: null,
      stars: false, glow: false, lamp: false, beam: false, window: false, rain: false,
      land: { rock: '#9aaec8', dark: '#7c90ae', top: '#a4c89a', tree: '#64967e', rim: '#fff0dc', wall: '#e8d8c0', side: 1 },
      cloud: ['#fff8ee', '#eef4fc', '#c4d4ea'], cumulus: [[5, 54, 16, 10, 1.6], [8, 34, 12, 40, 2.6], [9, 40, 13, 22, 2.0]], streaks: [[60, 60, 50], [64, 250, 40]], cirrus: true,
      under: { deep: ['#a9c8ee', '#93b6e6', '#7fa3dc', '#6d8fcc', '#56709e'], sand: ['#e6d2c0', '#c8b8b4', '#a8a0aa', '#8a8aa0'],
        weed: ['#9adcb0', '#5fb494', '#3f8a80'], wood: ['#f2e4cc', '#d4c0a0', '#a89278'], wet: ['#a8a8c4', '#8a8aac', '#6c7094'],
        shell: '#3e3a5e', glint: '#fffdf2', rays: [[150, 9, 96], [196, 8, 108], [244, 10, 100], [96, 5, 56]] },
    },
    midday: {
      sky: ['#7fb6ea', '#8fc0ee', '#a1caf0', '#b5d5f2', '#cae1f4', '#def0f6'], sea: ['#cfeef4', '#8ccbe6', '#6fb6dc', '#5aa2d2', '#4a8ec4'],
      hi: '#e6fbff', lo: '#3f78b0', road: ['#ffffff', '#e6fbff', '#bfe8f8'], sun: { at: [252, 16], r: 10, rings: ['#fff6d0', '#fffbe6', '#ffffff'] }, moon: null,
      stars: false, glow: false, lamp: false, beam: false, window: false, rain: false,
      land: { rock: '#97aab2', dark: '#748a93', top: '#8cc47e', tree: '#4e9670', rim: '#f2faff', wall: '#e8d8c0', side: 1 },
      cloud: ['#ffffff', '#eef6fc', '#c2d6ea'], cumulus: [[5, 58, 18, 8, 2.0], [6, 46, 15, 30, 2.8], [7, 66, 20, 0, 1.4], [8, 34, 12, 44, 3.4], [9, 40, 13, 18, 2.2]],
      streaks: [[62, 40, 50], [66, 200, 40]], cirrus: true,
      under: { deep: ['#8ccbe6', '#6fb6dc', '#5aa2d2', '#4a8ec4', '#3f78b0'], sand: ['#f0e2b8', '#cfcfb0', '#a8bcae', '#88a6aa'],
        weed: ['#a6e6a0', '#62bc88', '#3a907a'], wood: ['#fff0d4', '#dcc8a4', '#b09a7a'], wet: ['#9ab8c8', '#7898b0', '#5a7a98'],
        shell: '#2e4a66', glint: '#ffffff', rays: [[170, 10, 110], [214, 9, 120], [262, 11, 112], [118, 6, 64]] },
    },
    dusk: {
      sky: ['#8f8ad6', '#b893d6', '#e79ab5', '#ffb3a0', '#ffd3a8', '#fff0cf'], sea: ['#c3a9e0', '#8aa2f0', '#7590e4', '#6a7fd6', '#5a6cc4'],
      hi: '#c9d6ff', lo: '#4b57a6', road: ['#fff6c8', '#ffd3a8', '#ffb3a0'], sun: { at: [262, 62], r: 13, rings: ['#ffd3a8', '#fff0a8', '#fffbe6'] }, moon: null,
      stars: false, glow: false, lamp: false, beam: false, window: true, rain: false,
      land: { rock: '#a088bf', dark: '#826ca6', top: '#c7a0d2', tree: '#705c9c', rim: '#ffcdb4', wall: '#e8d8c0', side: 1 },
      cloud: ['#fff2dc', '#ffd3e0', '#d996bc'], cumulus: [[1, 62, 16, 10, 1.6], [2, 44, 13, 26, 2.4], [3, 70, 18, 2, 1.1], [4, 38, 11, 40, 3.0]],
      streaks: [[60, 210, 80], [64, 240, 60], [52, 20, 70], [57, 120, 50], [66, 160, 40]], cirrus: true,
      under: { deep: ['#8aa2f0', '#7590e4', '#6a7fd6', '#5a6cc4', '#4b57a6'], sand: ['#d9b3c8', '#b996b8', '#9a7fa8', '#7e6a96'],
        weed: ['#7fd1b0', '#4fae94', '#2f8277'], wood: ['#e8dcc8', '#cbb99c', '#a08a70'], wet: ['#b49ac0', '#8f7aa8', '#6f5f8c'],
        shell: '#3d2a4e', glint: '#fff6c8', rays: [[196, 9, 90], [236, 7, 104], [282, 10, 96], [120, 5, 50]] },
    },
    night: {
      sky: ['#2f3a78', '#3a4585', '#46519a', '#5060b0', '#6a7fd6', '#8a95dc'], sea: ['#7884d0', '#5060b0', '#45539e', '#3a4585', '#2f3a78'],
      hi: '#8aa2f0', lo: '#262f66', road: ['#fffbe6', '#c2cdf5', '#8aa2f0'], sun: null, moon: [250, 22, 7],
      stars: true, glow: true, lamp: true, beam: true, window: true, rain: false,
      land: { rock: '#34407a', dark: '#2a346c', top: '#3e4c86', tree: '#262f64', rim: '#6070c0', wall: '#8a86b0', side: 1 },
      cloud: ['#a8b2ec', '#5868b4', '#3e4a8e'], cumulus: [[10, 56, 14, 34, .9], [11, 40, 11, 46, 1.5]], streaks: [[60, 140, 70], [65, 30, 50]], cirrus: false,
      under: { deep: ['#5060b0', '#45539e', '#3a4585', '#2f3a78', '#262f66'], sand: ['#8a95dc', '#6f7bc4', '#5a64aa', '#4a5292'],
        weed: ['#5fa8a8', '#3f8590', '#2b6274'], wood: ['#b8b8d8', '#9a9ac4', '#7a7aa8'], wet: ['#7884c0', '#5d679f', '#47507f'],
        shell: '#1f2350', glint: '#fffbe6', rays: [[230, 7, 96], [286, 5, 76]] },
    },
    rain: {
      sky: ['#7d86a8', '#8790b0', '#939bb8', '#a0a7c0', '#adb3c8', '#bbc0d0'], sea: ['#aab1c6', '#8a94b4', '#7a84a6', '#6c7698', '#5e688a'],
      hi: '#c4cbe0', lo: '#4a5376', road: null, sun: null, moon: null,
      stars: false, glow: false, lamp: true, beam: true, window: true, rain: true,
      land: { rock: '#78829c', dark: '#666f8a', top: '#829092', tree: '#5e6e7c', rim: '#949eb6', wall: '#e8d8c0', side: 0 },
      cloud: ['#aab0c6', '#8e95b0', '#6e7592'], cumulus: [], streaks: [[58, 60, 90], [63, 200, 80], [67, 120, 60]], cirrus: false,
      deck: [[38, '#b4bace'], [28, '#9aa1ba'], [18, '#838aa6'], [9, '#6e7592']], curtains: [[30, 46], [168, 38], [262, 52]],
      under: { deep: ['#8a94b4', '#7a84a6', '#6c7698', '#5e688a', '#4a5376'], sand: ['#b4b6c4', '#9a9eb2', '#848aa0', '#70778e'],
        weed: ['#8ab8a4', '#68968a', '#4e7676'], wood: ['#c8c6cc', '#a8a6b0', '#88889a'], wet: ['#9a9cb4', '#7e819c', '#646a86'],
        shell: '#3a3e58', glint: '#e6eaf4', rays: [[200, 8, 70]] },
    },
    rain_night: {
      sky: ['#2e3458', '#353c62', '#3d446c', '#464e76', '#505880', '#5a628a'], sea: ['#5a628a', '#454d78', '#3b4370', '#333a66', '#2b325c'],
      hi: '#6a76a8', lo: '#232a50', road: null, sun: null, moon: null,
      stars: false, glow: true, lamp: true, beam: true, window: true, rain: true,
      land: { rock: '#3a4068', dark: '#30365c', top: '#40486e', tree: '#2c3256', rim: '#4a5280', wall: '#7a7898', side: 0 },
      cloud: ['#4a5278', '#3d446c', '#2e3458'], cumulus: [], streaks: [[58, 60, 90], [63, 200, 80]], cirrus: false,
      deck: [[38, '#4a5278'], [28, '#40476e'], [18, '#363d62'], [9, '#2e3458']], curtains: [[30, 46], [168, 38], [262, 52]],
      under: { deep: ['#454d78', '#3b4370', '#333a66', '#2b325c', '#232a50'], sand: ['#5e668e', '#4f5780', '#434a72', '#383f66'],
        weed: ['#4f8a8e', '#3a6c78', '#2c5466'], wood: ['#8a8cae', '#72769a', '#5c6086'], wet: ['#5a6290', '#4a5180', '#3c426e'],
        shell: '#1f2446', glint: '#c4cbe0', rays: [[226, 5, 60]] },
    },
  };
  // each rod: its cane and its nodes, and a reel if it has one (Father's old rod: dark teak, brass rings, a brass reel)
  const RODS = { bambu: ['#eeb06e', '#a8643a'], kayu: ['#b07a4a', '#6e4326'], merah: ['#e2574c', '#8e2f2a'],
    ayah: ['#6b4128', '#f7cf6a', '#c9952f'] };

  // The tackle box's icons, 12 x 12: each bait, and each rod with its line.
  const BAITS = {
    cacing: ['............', '........II..', '.......IppI.', '......IpPI..', '.....IpPI...', '..II.IpI....',
             '.IppIpPI....', '.IpPppI.....', '..IPPI......', '...II.......', '............', '............'],
    udang: ['............', '....IIII....', '...IooooI...', '..IoOoooOI..', '..IoI..IoI..', '..II...IoI..',
            '.......IoI..', '......IoOI..', '.IIIIIooI...', 'IoOoooOI....', '.IIIIII.....', '............'],
    roti: ['............', '..IIIIIIII..', '.IccccccccI.', 'IcbbbbbbbbcI', 'IcbbbbbbbbcI', '.IbbbbbbbbI.',
           '.IbbbbbbbbI.', '.IbbbbbbbbI.', '.IbbbbbbbbI.', '.IccccccccI.', '..IIIIIIII..', '............'],
    nasi: ['............', '.....II.....', '....IwwI....', '...IwwwgI...', '..IwwwwwgI..', '..IwwwwwgI..',
           '.IwwwwwwwgI.', '.InnnnnnnnI.', '.InnnnnnnnI.', '..IIIIIIII..', '............', '............'],
    lumut: ['............', '............', '....II......', '...IlmI.II..', '..IlmmMIlmI.', '.IlmmmMmmMI.',
            '.ImmMmmmMmI.', 'IlmmmMmmmmMI', 'IMmmmmmMmmMI', '.IIIIIIIIII.', '............', '............'],
    // the fish kept back, whole, for bait: silver like a mullet, head to the right
    ikan: ['............', '............', '............', '.....IIII...', 'II..IFFFFI..', 'IFIIFFFFFFI.',
           '.IFFffffIffI', '.IFwwwwwwwfI', 'IFIIwwwwwwI.', 'II..IIIIII..', '............', '............'],
  };
  const BC = { I: INK, p: '#f29aa8', P: '#d8707f', o: '#f7a04a', O: '#d86f2e', b: '#f3d29a', c: '#b8743c',
               w: '#fffaf0', g: '#e6e0cf', n: '#2f4a3a', m: '#6fae4a', M: '#3f7a34', l: '#a6d96a', k: '#c0604a', K: '#8f3f35',
               f: '#b9cde0', F: '#7b93ad' };
  // Satria's journal, open, 13 x 11: where a new fish's spark flies on the catch.
  const BOOK = ['.IIIII.IIIII.', 'IwwwwwIwwwwwI', 'IwggwwIwgggwI', 'IwwwwwIwwwwwI', 'IwgggwIwggwwI', 'IwwwwwIwwwwwI',
                'IwggwwIwgggwI', 'IwwwwwIwwwwwI', 'IkkkkkIkkkkkI', 'IKKKKKKKKKKKI', '.IIIIIIIIIII.'];
  function grid(rows) {
    const [c, g] = canvas(rows[0].length, rows.length);
    rows.forEach((row, y) => [...row].forEach((ch, x) => { if (ch !== '.') R(g, x, y, 1, 1, BC[ch]); }));
    return c;
  }
  function rodIcon([cane, node, reel]) {
    const [c, g] = canvas(12, 12);
    for (let i = 0; i <= 9; i++) R(g, 1 + i, 10 - i, 1, 1, i % 3 === 2 ? node : cane);
    R(g, 1, 10, 1, 1, INK); R(g, 2, 9, 1, 1, INK);
    if (reel) { R(g, 3, 9, 2, 2, reel); R(g, 3, 9, 1, 1, node); } // the reel under the rod, just up from the grip
    for (let y = 2; y <= 7; y++) R(g, 10, y, 1, 1, '#8a95dc');
    R(g, 9, 8, 3, 1, '#f2545b');
    return c;
  }

  // Satria's face up close in a comic burst, 104 x 76, its tail's tip at (52, 72) on his cap: startled at a bite, glad at a
  // new fish, amazed at a ★ catch, let down when one gets away. As the mockup fishing-reel draws it; no words.
  const panel = (() => {
    const WHITE = '#ffffff', lerp = (a, b, t) => a + (b - a) * t;
    const R = (x, px, py, w, h, col) => { x.fillStyle = col; x.fillRect(px | 0, py | 0, w, h); };
    const hash = n => { const s = Math.sin(n * 127.1 + 311.7) * 43758.5453; return s - Math.floor(s); };
    function bres(x, x0, y0, x1, y1, col, thick = 1) {
      let dx = Math.abs(x1 - x0), dy = -Math.abs(y1 - y0), sx = x0 < x1 ? 1 : -1, sy = y0 < y1 ? 1 : -1, e = dx + dy, i = 0;
      while (true) { R(x, x0, y0, thick, thick, typeof col === 'function' ? col(i++) : col); if (x0 === x1 && y0 === y1) break; const e2 = 2 * e; if (e2 >= dy) { e += dy; x0 += sx; } if (e2 <= dx) { e += dx; y0 += sy; } }
    }
    function disc(x, cx, cy, r, col) { for (let dy = -r; dy <= r; dy++) { const w = Math.round(Math.sqrt(r * r - dy * dy)); R(x, cx - w, cy + dy, w * 2 + 1, 1, col); } }
    function ell(x, cx, cy, rx, ry, col, maxY = 1e9) {
      for (let dy = -ry; dy <= ry; dy++) { if (cy + dy > maxY) break; const w = Math.round(rx * Math.sqrt(Math.max(0, 1 - (dy * dy) / (ry * ry)))); R(x, cx - w, cy + dy, w * 2 + 1, 1, col); }
    }
    function poly(x, pts, col) {
      const xs = pts.map(p => p[0]), ys = pts.map(p => p[1]);
      for (let y = Math.min(...ys); y <= Math.max(...ys); y++) {
        const cuts = [];
        for (let i = 0, j = pts.length - 1; i < pts.length; j = i++) {
          const [xi, yi] = pts[i], [xj, yj] = pts[j];
          if ((yi > y + .5) !== (yj > y + .5)) cuts.push((xj - xi) * (y + .5 - yi) / (yj - yi) + xi);
        }
        cuts.sort((a, b) => a - b);
        for (let k = 0; k + 1 < cuts.length; k += 2) { const a = Math.round(cuts[k]), b = Math.round(cuts[k + 1]); if (b > a) R(x, a, y, b - a, 1, col); }
      }
    }
    const SPARK = [null, ['.w.', 'www', '.w.'], ['..w..', '..y..', 'wyWyw', '..y..', '..w..'], ['...w...', '...y...', '.......', 'wy.W.yw', '.......', '...y...', '...w...']];
    function spark(x, cx, cy, f) { const s = SPARK[f]; if (!s) return; const o = (s.length - 1) / 2; s.forEach((row, j) => [...row].forEach((ch, i) => { if (ch !== '.') R(x, cx - o + i, cy - o + j, 1, 1, ch === 'y' ? '#fff0a8' : WHITE); })); }
    const STAR = ['...I...', '..IyI..', 'IIIyIII', 'IyyyyyI', '.IyyyI.', '.IyIyI.', 'II...II'];
    const stamp = (x, rows, dx, dy, key) => rows.forEach((row, j) => [...row].forEach((ch, i) => { if (ch !== '.') R(x, dx + i, dy + j, 1, 1, key[ch]); }));
    const PW = 104, PH = 76, PCX = 52, PCY = 32;
    const MOODS = {
      kaget: { tone: ['#fff4c2', '#ffd86a'], spikes: 13, out: [34, 24], inn: [25, 19] },
      senang: { tone: ['#fff1f4', '#ffc2d6'], spikes: 11, out: [33, 24], inn: [27, 20] },
      takjub: { tone: ['#fff8d6', '#f7cf6a'], spikes: 15, out: [35, 25], inn: [25, 19] },
      kecewa: { tone: ['#eef3fb', '#c3d2ee'], spikes: 8, out: [31, 23], inn: [29, 21] },
    };
    function burstPts(m, grow, seed) {
      const n = m.spikes * 2;
      return Array.from({ length: n }, (_, i) => {
        const a = i / n * Math.PI * 2 - Math.PI / 2, out = i % 2 === 0, j = out ? .86 + hash(i * 3.1 + seed) * .26 : 1;
        let [rx, ry] = out ? m.out : m.inn; rx *= j; ry *= j;
        if (out && Math.abs(a - Math.PI / 2) < .3) ry += 7;   // the tail: one spike reaching down to his head
        return [Math.round(PCX + Math.cos(a) * (rx + grow)), Math.round(PCY + Math.sin(a) * (ry + grow))];
      });
    }
    function makePanel(mood) {
      const m = MOODS[mood], [c, x] = canvas(PW, PH);
      const seed = mood.length * 7;
      poly(x, burstPts(m, 2, seed), INK);
      const body = burstPts(m, 0, seed); poly(x, body, m.tone[0]);
      body.forEach((p, i) => { if (i % 2 === 0 && i % 4 === 0) bres(x, PCX, PCY + 4, Math.round(lerp(PCX, p[0], .9)), Math.round(lerp(PCY + 4, p[1], .9)), m.tone[1]); });   // action lines
      ell(x, PCX, PCY + 5, 19, 16, m.tone[1]);
      const hx = PCX, hy = PCY + 6, A = ['#ffb08a', '#f27a4a', '#d9542e', '#a93a24', '#72261c'], CAPC = ['#c9f28c', '#86d964', '#4fb34f', '#34884a'];
      // antennae, up in surprise, drooping when the fish got away
      const droop = mood === 'kecewa';
      for (const s of [-1, 1]) {
        const bx = hx + s * 6, tx = hx + s * (droop ? 17 : 11), ty = droop ? hy - 13 : hy - 24;
        bres(x, bx, hy - 14, tx, ty, INK); bres(x, bx + s, hy - 14, tx + s, ty, INK);
        disc(x, tx, ty, 2, INK); disc(x, tx, ty, 1, A[2]); R(x, tx - (s > 0 ? 0 : 1), ty - 1, 1, 1, A[0]);
      }
      // the head
      ell(x, hx, hy, 16, 14, INK); ell(x, hx, hy, 15, 13, A[2]); ell(x, hx - 1, hy - 1, 14, 12, A[1]); ell(x, hx - 6, hy - 6, 5, 3, A[0]);
      // the green cap, its brim toward the sea
      ell(x, hx, hy - 9, 16, 10, INK, hy - 7); ell(x, hx, hy - 9, 15, 9, CAPC[2], hy - 8); ell(x, hx - 4, hy - 12, 8, 4, CAPC[1], hy - 10); R(x, hx - 6, hy - 15, 3, 1, CAPC[0]);
      R(x, hx - 2, hy - 16, 4, 3, '#fff1d2'); R(x, hx - 1, hy - 15, 2, 1, '#e6cfa0');
      R(x, hx - 14, hy - 8, 34, 4, INK); R(x, hx - 13, hy - 7, 32, 2, CAPC[3]); R(x, hx - 13, hy - 7, 32, 1, CAPC[2]);
      // the eyes
      const E = [hx - 7, hx + 7], ey = hy + 1;
      for (const e of E) {
        if (mood === 'kaget') { ell(x, e, ey, 4, 5, INK); ell(x, e, ey, 3, 4, '#ffffff'); R(x, e, ey, 1, 2, INK); bres(x, e - 3, ey - 8, e + 2, ey - 9, INK); }
        if (mood === 'senang') { bres(x, e - 3, ey + 2, e, ey - 1, INK); bres(x, e, ey - 1, e + 3, ey + 2, INK); bres(x, e - 3, ey + 3, e, ey, INK); bres(x, e, ey, e + 3, ey + 3, INK); }
        if (mood === 'takjub') stamp(x, STAR, e - 3, ey - 3, { I: INK, y: '#ffd86a' });
        if (mood === 'kecewa') { R(x, e - 3, ey, 7, 1, INK); R(x, e - 2, ey + 1, 5, 2, INK); R(x, e - 1, ey + 1, 1, 1, '#ffffff'); bres(x, e - 3, ey - 4 + (e < hx ? 2 : 0), e + 3, ey - 4 + (e < hx ? 0 : 2), INK); }
      }
      if (mood !== 'kaget' && mood !== 'kecewa') { R(x, hx - 13, ey + 4, 4, 2, '#ff8fa8'); R(x, hx + 10, ey + 4, 4, 2, '#ff8fa8'); }
      // the mouth
      const my = hy + 8;
      if (mood === 'kaget') { ell(x, hx, my, 4, 4, INK); ell(x, hx, my, 3, 3, A[4]); R(x, hx - 1, my + 2, 3, 1, '#f2545b'); }
      if (mood === 'senang') { for (let dy = 0; dy <= 4; dy++) { const w = Math.round(6 * Math.sqrt(1 - (dy / 5) ** 2)); R(x, hx - w, my - 2 + dy, w * 2 + 1, 1, INK); if (dy < 4 && w > 1) R(x, hx - w + 1, my - 2 + dy, w * 2 - 1, 1, dy < 1 ? '#ffffff' : dy > 2 ? '#f2545b' : A[4]); } }
      if (mood === 'takjub') { ell(x, hx, my, 2, 3, INK); ell(x, hx, my, 1, 2, A[4]); }
      if (mood === 'kecewa') { bres(x, hx - 4, my + 1, hx - 2, my, INK); bres(x, hx - 2, my, hx, my + 1, INK); bres(x, hx, my + 1, hx + 2, my, INK); bres(x, hx + 2, my, hx + 4, my + 1, INK); }
      // what flies off him
      if (mood === 'kaget') for (const [dx, dy] of [[-22, -4], [21, -7]]) { R(x, hx + dx, hy + dy, 2, 3, '#b3e6ff'); R(x, hx + dx, hy + dy - 1, 1, 1, '#b3e6ff'); R(x, hx + dx + 1, hy + dy + 3, 1, 1, '#5d8fd6'); }
      if (mood === 'kecewa') { R(x, hx + 17, hy - 6, 3, 4, '#b3e6ff'); R(x, hx + 18, hy - 8, 1, 2, '#b3e6ff'); R(x, hx + 19, hy - 3, 1, 1, '#5d8fd6'); for (let i = 0; i < 3; i++) R(x, hx + 22 + i * 3, hy + 10, 2, 2, '#8f7a58'); }
      if (mood === 'takjub') for (const [dx, dy] of [[-27, -10], [25, -12], [-28, 8], [27, 6]]) stamp(x, STAR, hx + dx - 3, hy + dy - 3, { I: INK, y: '#fff0b3' });
      if (mood === 'senang') for (const [dx, dy, f] of [[-25, -8, 2], [24, -10, 1], [26, 8, 2]]) spark(x, hx + dx, hy + dy, f);
      return c;
    }
    return makePanel;
  })();

  const prev = PARTS.fishing;
  PARTS.fishing = () => {
    prev();
    for (const id in FLOATS) png(`fish/float_${id}.png`, FLOATS[id]());
    for (const id in MARKS) png(`fish/${id}.png`, mark(MARKS[id]));
    for (const id in BAITS) png(`fish/tackle_${id}.png`, grid(BAITS[id]));
    for (const id in RODS) png(`fish/tackle_rod_${id}.png`, rodIcon(RODS[id]));
    png('fish/book.png', grid(BOOK));
    for (const mood of ['kaget', 'senang', 'takjub', 'kecewa']) png(`fish/panel_${mood}.png`, panel(mood));
    json('fish/view.json', { light: LIGHT, rods: RODS });
  };
})();
