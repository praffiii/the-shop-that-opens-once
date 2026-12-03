'use strict';
/* Fishing part, the view: the three floats, the marks drawn over the scene ("!", heart, "z", sparks), the tackle
   box's icons for each bait and rod, the journal, and fish/view.json: the light for each time of day and for rain,
   and each rod's colours. The scene itself (sky, coast, sea, the jetty, its reflections and everything on the water)
   is drawn by FishingScene at runtime from that light, as the mockup fishing-water.html draws it. Writes fish/ under
   game/Assets/Resources/Art. */
(() => {
  const { canvas, png, json } = BAKE;
  const INK = '#2a1b22';
  const R = (g, x, y, w, h, c) => { g.fillStyle = c; g.fillRect(x, y, w, h); };

  // a float 5 x 8, standing on the water at (2, 6)
  const FLOATS = {
    merahputih: g => { R(g, 0, 1, 5, 7, INK); R(g, 1, 0, 3, 1, INK); R(g, 1, 2, 3, 2, '#f2545b'); R(g, 1, 1, 1, 1, '#ffb0b8'); R(g, 1, 4, 3, 2, '#fffaf0'); R(g, 2, 0, 1, 1, INK); },
    bulu: g => { R(g, 1, 0, 3, 8, INK); R(g, 2, 1, 1, 2, '#f7a64a'); R(g, 2, 3, 1, 3, '#fff4dc'); R(g, 0, 5, 5, 2, INK); R(g, 1, 5, 3, 1, '#c98a4a'); },
    labu: g => { R(g, 1, 0, 3, 1, INK); R(g, 0, 1, 5, 6, INK); R(g, 1, 7, 3, 1, INK); R(g, 2, 0, 1, 1, '#7a5a2e'); R(g, 1, 2, 3, 4, '#e08a3a'); R(g, 1, 2, 1, 2, '#f7c17a'); R(g, 1, 6, 3, 1, '#a8643a'); },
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
  // sea, [x, width].
  const LIGHT = {
    morning: {
      sky: ['#9fc4ec', '#b4d2f0', '#c9def2', '#dfe6ef', '#f6e6d8', '#ffeccf'], sea: ['#d6e6f4', '#a9c8ee', '#93b6e6', '#7fa3dc', '#6d8fcc'],
      hi: '#e8f2ff', lo: '#56709e', road: ['#fffdf2', '#fff4d6', '#ffe6c4'], sun: { at: [214, 44], r: 11, rings: ['#ffe6c4', '#fff4d6', '#fffdf2'] }, moon: null,
      stars: false, glow: false, lamp: false, beam: false, window: false, rain: false,
      land: { rock: '#9aaec8', dark: '#7c90ae', top: '#a4c89a', tree: '#64967e', rim: '#fff0dc', wall: '#e8d8c0', side: 1 },
      cloud: ['#fff8ee', '#eef4fc', '#c4d4ea'], cumulus: [[5, 54, 16, 10, 1.6], [8, 34, 12, 40, 2.6], [9, 40, 13, 22, 2.0]], streaks: [[60, 60, 50], [64, 250, 40]], cirrus: true,
    },
    midday: {
      sky: ['#7fb6ea', '#8fc0ee', '#a1caf0', '#b5d5f2', '#cae1f4', '#def0f6'], sea: ['#cfeef4', '#8ccbe6', '#6fb6dc', '#5aa2d2', '#4a8ec4'],
      hi: '#e6fbff', lo: '#3f78b0', road: ['#ffffff', '#e6fbff', '#bfe8f8'], sun: { at: [252, 16], r: 10, rings: ['#fff6d0', '#fffbe6', '#ffffff'] }, moon: null,
      stars: false, glow: false, lamp: false, beam: false, window: false, rain: false,
      land: { rock: '#97aab2', dark: '#748a93', top: '#8cc47e', tree: '#4e9670', rim: '#f2faff', wall: '#e8d8c0', side: 1 },
      cloud: ['#ffffff', '#eef6fc', '#c2d6ea'], cumulus: [[5, 58, 18, 8, 2.0], [6, 46, 15, 30, 2.8], [7, 66, 20, 0, 1.4], [8, 34, 12, 44, 3.4], [9, 40, 13, 18, 2.2]],
      streaks: [[62, 40, 50], [66, 200, 40]], cirrus: true,
    },
    dusk: {
      sky: ['#8f8ad6', '#b893d6', '#e79ab5', '#ffb3a0', '#ffd3a8', '#fff0cf'], sea: ['#c3a9e0', '#8aa2f0', '#7590e4', '#6a7fd6', '#5a6cc4'],
      hi: '#c9d6ff', lo: '#4b57a6', road: ['#fff6c8', '#ffd3a8', '#ffb3a0'], sun: { at: [262, 62], r: 13, rings: ['#ffd3a8', '#fff0a8', '#fffbe6'] }, moon: null,
      stars: false, glow: false, lamp: false, beam: false, window: true, rain: false,
      land: { rock: '#a088bf', dark: '#826ca6', top: '#c7a0d2', tree: '#705c9c', rim: '#ffcdb4', wall: '#e8d8c0', side: 1 },
      cloud: ['#fff2dc', '#ffd3e0', '#d996bc'], cumulus: [[1, 62, 16, 10, 1.6], [2, 44, 13, 26, 2.4], [3, 70, 18, 2, 1.1], [4, 38, 11, 40, 3.0]],
      streaks: [[60, 210, 80], [64, 240, 60], [52, 20, 70], [57, 120, 50], [66, 160, 40]], cirrus: true,
    },
    night: {
      sky: ['#2f3a78', '#3a4585', '#46519a', '#5060b0', '#6a7fd6', '#8a95dc'], sea: ['#7884d0', '#5060b0', '#45539e', '#3a4585', '#2f3a78'],
      hi: '#8aa2f0', lo: '#262f66', road: ['#fffbe6', '#c2cdf5', '#8aa2f0'], sun: null, moon: [250, 22, 7],
      stars: true, glow: true, lamp: true, beam: true, window: true, rain: false,
      land: { rock: '#34407a', dark: '#2a346c', top: '#3e4c86', tree: '#262f64', rim: '#6070c0', wall: '#8a86b0', side: 1 },
      cloud: ['#a8b2ec', '#5868b4', '#3e4a8e'], cumulus: [[10, 56, 14, 34, .9], [11, 40, 11, 46, 1.5]], streaks: [[60, 140, 70], [65, 30, 50]], cirrus: false,
    },
    rain: {
      sky: ['#7d86a8', '#8790b0', '#939bb8', '#a0a7c0', '#adb3c8', '#bbc0d0'], sea: ['#aab1c6', '#8a94b4', '#7a84a6', '#6c7698', '#5e688a'],
      hi: '#c4cbe0', lo: '#4a5376', road: null, sun: null, moon: null,
      stars: false, glow: false, lamp: true, beam: true, window: true, rain: true,
      land: { rock: '#78829c', dark: '#666f8a', top: '#829092', tree: '#5e6e7c', rim: '#949eb6', wall: '#e8d8c0', side: 0 },
      cloud: ['#aab0c6', '#8e95b0', '#6e7592'], cumulus: [], streaks: [[58, 60, 90], [63, 200, 80], [67, 120, 60]], cirrus: false,
      deck: [[38, '#b4bace'], [28, '#9aa1ba'], [18, '#838aa6'], [9, '#6e7592']], curtains: [[30, 46], [168, 38], [262, 52]],
    },
    rain_night: {
      sky: ['#2e3458', '#353c62', '#3d446c', '#464e76', '#505880', '#5a628a'], sea: ['#5a628a', '#454d78', '#3b4370', '#333a66', '#2b325c'],
      hi: '#6a76a8', lo: '#232a50', road: null, sun: null, moon: null,
      stars: false, glow: true, lamp: true, beam: true, window: true, rain: true,
      land: { rock: '#3a4068', dark: '#30365c', top: '#40486e', tree: '#2c3256', rim: '#4a5280', wall: '#7a7898', side: 0 },
      cloud: ['#4a5278', '#3d446c', '#2e3458'], cumulus: [], streaks: [[58, 60, 90], [63, 200, 80]], cirrus: false,
      deck: [[38, '#4a5278'], [28, '#40476e'], [18, '#363d62'], [9, '#2e3458']], curtains: [[30, 46], [168, 38], [262, 52]],
    },
  };
  // each rod: its cane and its nodes
  const RODS = { bambu: ['#eeb06e', '#a8643a'], kayu: ['#b07a4a', '#6e4326'], merah: ['#e2574c', '#8e2f2a'] };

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
  };
  const BC = { I: INK, p: '#f29aa8', P: '#d8707f', o: '#f7a04a', O: '#d86f2e', b: '#f3d29a', c: '#b8743c',
               w: '#fffaf0', g: '#e6e0cf', n: '#2f4a3a', m: '#6fae4a', M: '#3f7a34', l: '#a6d96a', k: '#c0604a', K: '#8f3f35' };
  // Satria's journal, open, 13 x 11: where a new fish's spark flies on the catch.
  const BOOK = ['.IIIII.IIIII.', 'IwwwwwIwwwwwI', 'IwggwwIwgggwI', 'IwwwwwIwwwwwI', 'IwgggwIwggwwI', 'IwwwwwIwwwwwI',
                'IwggwwIwgggwI', 'IwwwwwIwwwwwI', 'IkkkkkIkkkkkI', 'IKKKKKKKKKKKI', '.IIIIIIIIIII.'];
  function grid(rows) {
    const [c, g] = canvas(rows[0].length, rows.length);
    rows.forEach((row, y) => [...row].forEach((ch, x) => { if (ch !== '.') R(g, x, y, 1, 1, BC[ch]); }));
    return c;
  }
  function rodIcon([cane, node]) {
    const [c, g] = canvas(12, 12);
    for (let i = 0; i <= 9; i++) R(g, 1 + i, 10 - i, 1, 1, i % 3 === 2 ? node : cane);
    R(g, 1, 10, 1, 1, INK); R(g, 2, 9, 1, 1, INK);
    for (let y = 2; y <= 7; y++) R(g, 10, y, 1, 1, '#8a95dc');
    R(g, 9, 8, 3, 1, '#f2545b');
    return c;
  }

  const prev = PARTS.fishing;
  PARTS.fishing = () => {
    prev();
    for (const id in FLOATS) { const [c, g] = canvas(5, 8); FLOATS[id](g); png(`fish/float_${id}.png`, c); }
    for (const id in MARKS) png(`fish/${id}.png`, mark(MARKS[id]));
    for (const id in BAITS) png(`fish/tackle_${id}.png`, grid(BAITS[id]));
    for (const id in RODS) png(`fish/tackle_rod_${id}.png`, rodIcon(RODS[id]));
    png('fish/book.png', grid(BOOK));
    json('fish/view.json', { light: LIGHT, rods: RODS });
  };
})();
