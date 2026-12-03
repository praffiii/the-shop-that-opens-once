'use strict';
/* Fishing part, the view: the jetty end as a layer (posts, deck, Arlo's tackle box, the bucket, the lantern dark and
   lit), the three floats, the marks drawn over the scene ("!", heart, "z", sparks), the tackle box's icons for each
   bait and rod, and fish/view.json, the light for
   each time of day and for rain (sky and sea bands, glints, the sun's road, clouds, the hill) and each rod's colours.
   The scene itself (water, rings, splashes, the line) is drawn by FishingScene at runtime from these. Follows the
   mockup fishing-anim.html. Writes fish/ under game/Assets/Resources/Art. */
(() => {
  const { canvas, png, json } = BAKE;
  const W = 176, H = 99, JY = 72, WL = 82, JX = 96, INK = '#2a1b22';
  const R = (g, x, y, w, h, c) => { g.fillStyle = c; g.fillRect(x, y, w, h); };
  const disc = (g, cx, cy, r, c) => { for (let dy = -r; dy <= r; dy++) { const w = Math.round(Math.sqrt(r * r - dy * dy)); R(g, cx - w, cy + dy, w * 2 + 1, 1, c); } };

  // the jetty end, its posts down to the water, the tackle box, the bucket and the lantern
  function jetty(lit) {
    const [c, g] = canvas(W, H);
    for (let x = JX - 5; x > -8; x -= 14) { R(g, x, JY + 3, 3, WL - JY - 2, '#7a452e'); R(g, x, JY + 3, 1, WL - JY - 2, '#4f2d25'); }
    R(g, 0, JY, JX, 1, '#ffd9a0'); R(g, 0, JY + 1, JX, 2, '#cf8a4c'); R(g, 0, JY + 3, JX, 1, '#7a452e');
    for (let x = 5; x < JX; x += 7) R(g, x, JY + 1, 1, 2, '#a8643a');
    R(g, 14, JY - 7, 10, 7, INK); R(g, 15, JY - 6, 8, 5, '#4fb34f'); R(g, 15, JY - 6, 8, 1, '#86d964'); R(g, 18, JY - 4, 2, 1, '#f7cf6a');
    R(g, 27, JY - 6, 7, 6, INK); R(g, 28, JY - 5, 5, 4, '#aab3c5'); R(g, 28, JY - 5, 5, 1, '#dfe4ee');
    R(g, 34, JY - 7, 5, 7, INK);
    if (lit) {
      R(g, 35, JY - 6, 3, 5, '#ffd86a'); R(g, 36, JY - 5, 1, 2, '#fffbe6');
      disc(g, 36, JY - 4, 15, 'rgba(255,216,106,.10)'); disc(g, 36, JY - 4, 9, 'rgba(255,216,106,.14)');
    } else { R(g, 35, JY - 6, 3, 5, '#8a7a66'); R(g, 36, JY - 5, 1, 2, '#b8a888'); }
    return c;
  }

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

  // The light. sky and sea: [colour, rows] from the top and from the horizon; glint: the far and near water's
  // sparkle; road: the sun's or moon's path on the water (none in rain); sun: where, and its rings, outside in.
  const LIGHT = {
    morning: {
      sky: [['#9fc4ec', 8], ['#b4d2f0', 8], ['#c9def2', 8], ['#dfe6ef', 7], ['#f6e6d8', 7], ['#ffeccf', 6]],
      sea: [['#cfe0f2', 2], ['#a9c8ee', 7], ['#93b6e6', 10], ['#7fa3dc', 14], ['#6d8fcc', 40]],
      glint: ['#e2efff', '#5f7fc0'], road: ['#fffbe6', '#ffeccf'], shadow: '#56709e', cloud: ['#f4f8ff', '#ffffff', '#c9d8ec'], hill: '#8fb0d4',
      sun: { at: [30, 36], rings: ['#ffe6c4', '#fff4d6', '#fffdf2'] }, moon: null, stars: false, lamp: false, rain: false,
    },
    midday: {
      sky: [['#7fb6ea', 8], ['#8fc0ee', 8], ['#a1caf0', 8], ['#b5d5f2', 7], ['#cae1f4', 7], ['#def0f6', 6]],
      sea: [['#d6eef4', 2], ['#8ccbe6', 7], ['#6fb6dc', 10], ['#5aa2d2', 14], ['#4a8ec4', 40]],
      glint: ['#e6fbff', '#3f78b0'], road: ['#ffffff', '#d6f2ff'], shadow: '#3d6e9e', cloud: ['#ffffff', '#ffffff', '#cfe2f2'], hill: '#7fae9a',
      sun: { at: [124, 10], rings: ['#fff6d0', '#fffbe6', '#ffffff'] }, moon: null, stars: false, lamp: false, rain: false,
    },
    dusk: {
      sky: [['#8f8ad6', 8], ['#b893d6', 8], ['#e79ab5', 8], ['#ffb3a0', 7], ['#ffd3a8', 7], ['#fff0cf', 6]],
      sea: [['#b0a4e6', 2], ['#8aa2f0', 7], ['#7590e4', 10], ['#6a7fd6', 14], ['#5a6cc4', 40]],
      glint: ['#b4c8ff', '#5060b0'], road: ['#fff0a8', '#ffd3a8'], shadow: '#4b57a6', cloud: ['#ffd3e0', '#ffe6ee', '#e79ab5'], hill: '#a184c8',
      sun: { at: [150, 41], rings: ['#ffd3a8', '#fff0a8', '#fffbe6'] }, moon: null, stars: false, lamp: false, rain: false,
    },
    night: {
      sky: [['#3a4585', 8], ['#46519a', 8], ['#5060b0', 8], ['#6a7fd6', 7], ['#8a95dc', 7], ['#a9b2e6', 6]],
      sea: [['#8a95dc', 2], ['#5f70c8', 7], ['#5060b0', 10], ['#45539e', 14], ['#3a4585', 40]],
      glint: ['#8aa2f0', '#2f3a78'], road: ['#fffbe6', '#c2cdf5'], shadow: '#2f3a78', cloud: ['#6a7fd6', '#8a95dc', '#46519a'], hill: '#46519a',
      sun: null, moon: [140, 14], stars: true, lamp: true, rain: false,
    },
    rain: {
      sky: [['#7d86a8', 8], ['#8790b0', 8], ['#939bb8', 8], ['#a0a7c0', 7], ['#adb3c8', 7], ['#bbc0d0', 6]],
      sea: [['#aab1c6', 2], ['#8a94b4', 7], ['#7a84a6', 10], ['#6c7698', 14], ['#5e688a', 40]],
      glint: ['#c4cbe0', '#4a5376'], road: null, shadow: '#4a5376', cloud: ['#8a90ac', '#9aa0ba', '#6f7694'], hill: '#6f7a94',
      sun: null, moon: null, stars: false, lamp: false, rain: true,
    },
    rain_night: {
      sky: [['#2e3458', 8], ['#353c62', 8], ['#3d446c', 8], ['#464e76', 7], ['#505880', 7], ['#5a628a', 6]],
      sea: [['#5a628a', 2], ['#454d78', 7], ['#3b4370', 10], ['#333a66', 14], ['#2b325c', 40]],
      glint: ['#6a76a8', '#232a50'], road: null, shadow: '#232a50', cloud: ['#3d446c', '#464e76', '#2e3458'], hill: '#353c62',
      sun: null, moon: null, stars: false, lamp: true, rain: true,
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
    png('fish/jetty.png', jetty(false));
    png('fish/jetty_lit.png', jetty(true));
    for (const id in FLOATS) { const [c, g] = canvas(5, 8); FLOATS[id](g); png(`fish/float_${id}.png`, c); }
    for (const id in MARKS) png(`fish/${id}.png`, mark(MARKS[id]));
    for (const id in BAITS) png(`fish/tackle_${id}.png`, grid(BAITS[id]));
    for (const id in RODS) png(`fish/tackle_rod_${id}.png`, rodIcon(RODS[id]));
    png('fish/book.png', grid(BOOK));
    json('fish/view.json', { light: LIGHT, rods: RODS });
  };
})();
