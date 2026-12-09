'use strict';
/* Fishing part, Satria's journal as a book on his desk (the mockup fishing-journal.html). The book is 320 x 180 art px:
   the desk, the open book and its page lines are whole-size layers; the ribbons, the selection rings, the stamps and
   the marks are small pieces that Book places. The fish, the words and the turning sheet are Book's own, at runtime.
   Writes book/ under game/Assets/Resources/Art. */
(() => {
  const { canvas, png } = BAKE;
  const AW = 320, AH = 180;
  const INK = '#2a1b22', PAPER = '#fffaf0', PAPER2 = '#f6ead0', PAPER3 = '#ead9b4', RULE = '#efe2c6';
  const PENCIL = '#c9b48c', PENCIL2 = '#8f7a58', BLUE = '#2f6fae', RED = '#d8503f';
  const PL = [14, 10, 145, 161], PR = [162, 10, 145, 161];
  const R = (g, x, y, w, h, c) => { g.fillStyle = c; g.fillRect(x, y, w, h); };
  const hash = n => { const s = Math.sin(n * 127.1 + 311.7) * 43758.5453; return s - Math.floor(s); };
  const mixHex = (a, b, k) => {
    const p = h => [1, 3, 5].map(i => parseInt(h.slice(i, i + 2), 16)), A = p(a), B = p(b);
    return '#' + A.map((v, i) => Math.round(v + (B[i] - v) * k).toString(16).padStart(2, '0')).join('');
  };
  function bres(g, x0, y0, x1, y1, c) {
    let dx = Math.abs(x1 - x0), dy = -Math.abs(y1 - y0), sx = x0 < x1 ? 1 : -1, sy = y0 < y1 ? 1 : -1, e = dx + dy;
    for (;;) {
      R(g, x0, y0, 1, 1, c);
      if (x0 === x1 && y0 === y1) break;
      const e2 = 2 * e;
      if (e2 >= dy) { e += dy; x0 += sx; }
      if (e2 <= dx) { e += dx; y0 += sy; }
    }
  }
  // a hard-edged ellipse outline from integer spans
  function ring(g, cx, cy, rx, ry, c) {
    for (let i = -rx; i <= rx; i++) {
      const h = Math.round(ry * Math.sqrt(Math.max(0, 1 - (i * i) / (rx * rx))));
      R(g, cx + i, cy - h, 1, 1, c); R(g, cx + i, cy + h, 1, 1, c);
    }
  }
  function disc(g, cx, cy, r, c) {
    for (let dy = -r; dy <= r; dy++) { const w = Math.round(Math.sqrt(r * r - dy * dy)); R(g, cx - w, cy + dy, w * 2 + 1, 1, c); }
  }
  const GOLD1 = '#f7cf6a', GOLD2 = '#d9a443', GOLD3 = '#a8732f';
  const ICON = {
    crown: ['#.#.#', '#####', '.###.'],
    moon: ['.##.', '#...', '#...', '.##.'], fish: ['.##.#', '#####', '.##.#'], star: ['..#..', '.###.', '#####', '.#.#.'],
    check: ['.....#', '....#.', '#..#..', '.##...'],
  };
  const icon = (g, name, x, y, c) => ICON[name].forEach((row, j) => [...row].forEach((ch, i) => { if (ch !== '.') R(g, x + i, y + j, 1, 1, c); }));
  function tape(g, x, y, w, h, c) {
    R(g, x, y, w, h, c);
    for (let i = 0; i < h; i += 2) { R(g, x - 1, y + i, 1, 1, c); R(g, x + w, y + i + 1, 1, 1, c); }
    R(g, x, y, w, 1, mixHex(c, '#ffffff', .4));
  }
  const layer = draw => { const [c, g] = canvas(AW, AH); draw(g); return c; };
  const piece = (w, h, draw) => { const [c, g] = canvas(w, h); draw(g); return c; };

  // the desk, a pencil beside the book, and the book open on it: green stitched leather, the page stacks, the gutter
  // shaded toward the spine, a dog-eared corner on each page to turn it, and the red ribbon hanging out of the spine
  function base(g) {
    const P = ['#cf8a4c', '#c27d43', '#b8743f'];
    for (let y = 0; y < AH; y++) R(g, 0, y, AW, 1, P[Math.floor(y / 15) % 3]);
    for (let y = 15; y < AH; y += 15) R(g, 0, y, AW, 1, '#a8643a');
    for (let i = 0; i < 14; i++) {
      const gy = 3 + Math.floor(hash(i) * 12) + Math.floor(i / 2) * 15 % AH, gx = Math.floor(hash(i + 20) * AW);
      R(g, gx, gy, 6 + (i % 3) * 3, 1, '#b06a3a');
    }
    for (let i = 0; i < 34; i++) {
      const x = 282 + i, y = 176 - Math.floor(i / 3);
      R(g, x, y, 1, 2, i < 4 ? '#3a2e22' : i < 7 ? '#ffd9a0' : i > 30 ? '#ff9fd0' : '#ffd86a');
      R(g, x, y + 2, 1, 1, i < 7 ? '#c9a77a' : '#d9a443');
    }
    R(g, 6, 6, 302, 172, INK); R(g, 7, 7, 300, 170, '#2f7a4e'); R(g, 7, 7, 300, 1, '#4f9a5e'); R(g, 7, 176, 300, 1, '#245c3c');
    for (let x = 10; x < 305; x += 3) { R(g, x, 8, 1, 1, '#9ee6c4'); R(g, x, 175, 1, 1, '#9ee6c4'); }
    for (let k = 0; k < 3; k++) {
      R(g, 12 + k, 171 + k, 148 - k, 1, k % 2 ? PAPER3 : PAPER2); R(g, 160, 171 + k, 148 - k * 2, 1, k % 2 ? PAPER3 : PAPER2);
    }
    for (const [x, y, w, h] of [PL, PR]) {
      R(g, x, y, w, h, PAPER); R(g, x - 1, y, 1, h, INK); R(g, x + w, y, 1, h, INK); R(g, x, y - 1, w, 1, INK); R(g, x, y + h, w, 1, INK);
    }
    for (const [x, c] of [[154, PAPER2], [156, PAPER3], [158, '#dcc79c'], [162, '#dcc79c'], [163, PAPER3], [165, PAPER2]])
      R(g, x, 10, x === 158 || x === 162 ? 1 : 2, 161, c);
    R(g, 159, 9, 3, 163, '#c9a77a'); R(g, 160, 9, 1, 163, INK);
    // the corner folded in over the page along its diagonal: the page under it shows in the corner, the flap above
    for (let i = 0; i < 7; i++) {
      R(g, 14, 164 + i, i + 1, 1, PAPER3); R(g, 15 + i, 164 + i, 6 - i, 1, PAPER2);
      R(g, 306 - i, 164 + i, i + 1, 1, PAPER3); R(g, 300, 164 + i, 6 - i, 1, PAPER2);
    }
    bres(g, 14, 164, 20, 170, PENCIL2); bres(g, 306, 164, 300, 170, PENCIL2);
    R(g, 158, 172, 4, 6, RED); R(g, 158, 172, 1, 6, '#f2545b'); R(g, 158, 178, 1, 2, RED); R(g, 161, 178, 1, 2, RED);
  }

  const header = (g, p) => R(g, p[0] + 8, 27, p[2] - 16, 1, PENCIL);
  const ruled = (g, p, y0) => { for (let y = y0; y < p[1] + p[3] - 6; y += 7) R(g, p[0] + 6, y, p[2] - 12, 1, RULE); };
  // the grids of fish, a pencil line under each cell (Book's cells: x 20, y 34, these widths and heights)
  const GRID = { ikan: { cols: 3, cells: 12, cw: 44, ch: 32 }, langka: { cols: 2, cells: 6, cw: 66, ch: 32 } };
  function grid(g, G) {
    header(g, PL); header(g, PR);
    for (let i = 0; i < G.cells; i++) {
      const cx = 20 + (i % G.cols) * G.cw, cy = 34 + Math.floor(i / G.cols) * G.ch;
      R(g, cx + 2, cy + G.ch - 3, G.cw - 4, 1, RULE);
    }
  }

  // the sketch card taped to the right page (124 x 54 at 172, 32): pale sky and water for a fish caught, bare paper else
  function card(g, caught) {
    const X = 172, Y = 32, W = 124, H = 54;
    R(g, X - 1, Y - 1, W + 2, H + 2, PENCIL); R(g, X, Y, W, H, caught ? '#e3ecf7' : PAPER2);
    if (caught) {
      R(g, X, Y + H - 9, W, 9, '#d2def2'); R(g, X, Y + H - 9, W, 1, '#c3d2ee');
      for (let i = 0; i < 5; i++) R(g, X + 8 + i * 23, Y + H - 6 + (i % 2) * 2, 5, 1, '#c3d2ee');
    }
    tape(g, X - 4, Y - 3, 16, 6, '#bfe3d6'); tape(g, X + W - 12, Y + H - 3, 16, 6, '#ffd4ea');
  }
  // the ruler under the note: 80 cm, 1.5 px a centimetre, a tick each 2 cm and a long one each 10; Book lays the red
  // record over it at (176, 153)
  function ruler(g) {
    const x0 = 176, y = 152, len = 120;
    R(g, x0 - 1, y - 1, len + 3, 9, INK); R(g, x0, y, len + 1, 7, '#ffe9b0'); R(g, x0, y + 6, len + 1, 1, '#f7cf6a');
    for (let i = 0; i <= 40; i++) R(g, x0 + i * 3, y, 1, i % 5 === 0 ? 4 : 2, '#a8732f');
  }

  // a ribbon tab on the right edge, 14 x 13 pulled out (the section open) or 10 x 13 tucked in
  const TABS = [['malam', 'moon', '#8a9be6', '#5060b0'], ['ikan', 'fish', '#5cc9a3', '#2b7a6c'], ['langka', 'star', '#c7a6e6', '#633f8f'], ['legenda', 'crown', GOLD1, GOLD3]];
  function tab(on, ico, c0, c1) {
    const w = on ? 12 : 8;
    return piece(w + 2, 13, g => {
      R(g, 0, 0, w + 2, 13, INK); R(g, 1, 1, w, 11, on ? c0 : mixHex(c0, '#9a9a9a', .25)); R(g, 1, 11, w, 1, c1);
      icon(g, ico, w - 6, 4, on ? PAPER : c1);
    });
  }

  // a morph's stamp, 15 x 15: coloured and stamped with a fish once found, a dashed pencil circle until then
  const MORPHS = { normal: ['#9ee6c4', '#3aa287'], albino: ['#fff4f2', '#e79ab5'], emas: ['#ffd86a', '#a8732f'], bayang: ['#b48ad6', '#633f8f'] };
  const stamp = colours => piece(15, 15, g => {
    if (colours) { disc(g, 7, 7, 7, colours[1]); disc(g, 7, 7, 6, colours[0]); icon(g, 'fish', 5, 6, colours[1]); return; }
    for (let a = 0; a < 24; a++) {
      if (a % 3 === 2) continue;
      const t = a / 24 * Math.PI * 2;
      R(g, Math.round(7 + Math.cos(t) * 7), Math.round(7 + Math.sin(t) * 7), 1, 1, PENCIL);
    }
  });

  // Legenda: a mythic's gold spread (the journal mock's option C made richer). What stays still is drawn here: a gold
  // wash and gold page edges, a double gold frame with a flourish in each corner, the crown over his name, the pencil
  // moon, the seal's rings and its ribbons, the thread to the D tag, the rule and Arlo's quote mark. Book lays the rest
  // over it: him swimming, the water line and ripples, the stars, the photo, the hook, the glints and every word.
  const LEFT = [17, 13, 139, 155], RIGHT = [165, 13, 139, 155];
  function gildFrame(g, [x, y, w, h]) {
    R(g, x, y, w, 1, GOLD2); R(g, x, y + h - 1, w, 1, GOLD2); R(g, x, y, 1, h, GOLD2); R(g, x + w - 1, y, 1, h, GOLD2);
    R(g, x + 2, y + 2, w - 4, 1, GOLD1); R(g, x + 2, y + h - 3, w - 4, 1, GOLD1); R(g, x + 2, y + 2, 1, h - 4, GOLD1); R(g, x + w - 3, y + 2, 1, h - 4, GOLD1);
    for (const [cx, cy, dx, dy] of [[x, y, 1, 1], [x + w - 1, y, -1, 1], [x, y + h - 1, 1, -1], [x + w - 1, y + h - 1, -1, -1]]) {
      R(g, cx + dx * 4, cy + dy * 4, 1, 1, GOLD3); R(g, cx + dx * 5, cy + dy * 4, 1, 1, GOLD2); R(g, cx + dx * 4, cy + dy * 5, 1, 1, GOLD2);
      R(g, cx + dx * 6, cy + dy * 6, 1, 1, GOLD3); R(g, cx, cy, 1, 1, GOLD3);
    }
  }
  function goldWash(g, [x, y, w, h]) {
    R(g, x, y, w, h, 'rgba(247,207,106,.16)');
    for (const [cx, cy, dx, dy] of [[x, y, 1, 1], [x + w - 1, y, -1, 1], [x, y + h - 1, 1, -1], [x + w - 1, y + h - 1, -1, -1]])
      for (let i = 0; i < 6; i++) { R(g, cx + dx * i, cy, 1, 1, GOLD2); R(g, cx, cy + dy * i, 1, 1, GOLD2); }
  }
  // a ribbon tail hanging from the seal, cut in a swallowtail
  function ribbon(g, x, y, len, c0, c1) {
    for (let j = 0; j < len; j++) { const dx = x + Math.round(j * .25); R(g, dx, y + j, 5, 1, c0); R(g, dx + 4, y + j, 1, 1, c1); }
    const end = x + Math.round((len - 1) * .25); R(g, end + 1, y + len - 1, 3, 1, PAPER); R(g, end + 2, y + len - 2, 1, 1, PAPER);
  }
  // what every mythic's gold spread shares: the gold page edges, the wash, the frames, the seal's ribbons and rings
  function gold(g) {
    for (let k = 0; k < 3; k++) { R(g, 12 + k, 171 + k, 148 - k, 1, k % 2 ? GOLD2 : GOLD1); R(g, 160, 171 + k, 148 - k * 2, 1, k % 2 ? GOLD2 : GOLD1); }
    goldWash(g, PL); goldWash(g, PR);
    gildFrame(g, LEFT); gildFrame(g, RIGHT);
    ribbon(g, 189, 64, 18, GOLD2, GOLD3); ribbon(g, 201, 64, 14, GOLD1, GOLD3);
    for (const [r, c] of [[21, GOLD3], [18, GOLD2]]) for (let a = 0; a < 360; a += 1) {
      const t = a / 180 * Math.PI; R(g, Math.round(201 + Math.cos(t) * r), Math.round(44 + Math.sin(t) * r), 1, 1, c);
    }
  }
  function legenda(g) {
    gold(g);
    // the crown over his name, a ruby in its middle
    ['#..#..#', '#######', '#.#.#.#', '#######'].forEach((row, j) => [...row].forEach((ch, i) => { if (ch === '#') R(g, 83 + i, 18 + j, 1, 1, j % 2 ? GOLD3 : GOLD1); }));
    R(g, 86, 20, 1, 1, RED);
    // the pencil crescent moon over his night
    for (let j = 0; j < 7; j++) R(g, 132 + [1, 0, 0, 0, 0, 0, 1][j], 46 + j, [2, 1, 1, 1, 1, 1, 2][j], 1, PENCIL2);
    R(g, 135, 46, 1, 1, PENCIL); R(g, 135, 52, 1, 1, PENCIL);
    // the photo's mount is Book's (it hangs at a slant); the thread from the taped hook to its tag with a D
    for (let i = 0; i < 14; i++) R(g, 189 + i, 92 + Math.round(Math.sin(i / 3) * 1.5), 1, 1, PENCIL2);
    R(g, 203, 88, 9, 8, INK); R(g, 204, 89, 7, 6, PAPER2); R(g, 203, 91, 1, 2, PAPER);
    ['##.', '#.#', '#.#', '##.'].forEach((row, j) => [...row].forEach((ch, i) => { if (ch === '#') R(g, 206 + i, 90 + j, 1, 1, GOLD3); }));
    R(g, 172, 104, 124, 1, PENCIL);
    // Arlo's quote mark, in his blue
    for (const x of [170, 173]) { R(g, x, 109, 2, 2, BLUE); R(g, x + 1, 111, 1, 1, BLUE); }
  }
  // the pencil notes' dotted leaders, from each word to him, for each bob of his swim (Book writes the words)
  const NOTES = [[99, 76, 76, 70], [30, 124, 41, 98], [100, 116, 88, 97]];
  function notes(g, bob) {
    for (const [x0, y0, x1, y] of NOTES) {
      const y1 = y + bob, n = Math.max(Math.abs(x1 - x0), Math.abs(y1 - y0));
      for (let i = 0; i <= n; i += 2) R(g, Math.round(x0 + (x1 - x0) * i / n), Math.round(y0 + (y1 - y0) * i / n), 1, 1, PENCIL2);
      R(g, x1 - 1, y1, 3, 1, PENCIL2); R(g, x1, y1 - 1, 1, 3, PENCIL2);
    }
  }

  // Si Gigi Batu's gold spread (the journal mock 2026-12-09): the gold tooth over his name, his shadow under the pencil
  // sea with its tail's two lobes, the water line, the rule and Arlo's quote mark. Book lays the rest over it: his torn
  // fin (fish/gigi_dorsal) cut at the water line and bobbing, the rain, the foam and ripples, the sketch of the end post
  // (gigi_post), the glints and every word.
  const SHADOW = 'rgba(56,66,128,', GIGI_WATER = 101;
  function gigi(g) {
    gold(g);
    ['GGGGGGG', 'gHHHHHg', '.gHHHg.', '.gHHg..', '..gHg..', '..gg...'].forEach((row, j) => [...row].forEach((ch, i) => {
      const c = { G: GOLD3, g: GOLD2, H: GOLD1 }[ch]; if (c) R(g, 83 + i, 16 + j, 1, 1, c);
    }));
    // his shadow: a long dark wash, dithered at its edge, narrowing toward the tail
    const cx = 84, cy = 111, rx = 60, ry = 8;
    for (let y = -ry; y <= ry; y++) for (let x = -rx; x <= rx; x++) {
      const taper = x > 0 ? 1 - (x / rx) * .55 : 1, q = (x * x) / (rx * rx) + (y * y) / (ry * ry * taper * taper);
      if (q > 1) continue;
      const edge = q > .7;
      if (edge && (x + y) % 2) continue;
      R(g, cx + x, cy + y, 1, 1, SHADOW + (edge ? .32 : .55) + ')');
    }
    for (let i = 0; i < 9; i++) for (let j = 0; j <= i * .7; j++) for (const sgn of [-1, 1]) {
      if ((i + j) % 2 && i > 5) continue;
      R(g, 140 + i, cy + sgn * (1 + j + Math.round(i * .3)), 1, 1, SHADOW + '.45)');
    }
    R(g, 22, GIGI_WATER, 130, 1, '#b6c6ea');
    R(g, 172, 103, 124, 1, PENCIL);
    for (const x of [170, 173]) { R(g, x, 129, 2, 2, BLUE); R(g, x + 1, 131, 1, 1, BLUE); }
  }
  // his notes' dotted leaders, the fin's for each bob of it (Book writes the words)
  const GIGI_NOTES = [[111, 70, 98, 86, true], [64, 129, 70, 117, false]];
  function gigiNotes(g, bob) {
    for (const [x0, y0, x1, y, bobs] of GIGI_NOTES) {
      const y1 = y + (bobs ? bob : 0), n = Math.max(Math.abs(x1 - x0), Math.abs(y1 - y0));
      for (let i = 0; i <= n; i += 2) R(g, Math.round(x0 + (x1 - x0) * i / n), Math.round(y0 + (y1 - y0) * i / n), 1, 1, PENCIL2);
      R(g, x1 - 1, y1, 3, 1, PENCIL2); R(g, x1, y1 - 1, 1, 3, PENCIL2);
    }
  }
  // the pencil sketch of the jetty's end post on a night-blue card, 56 x 50, its tooth in it (Book tilts it)
  function gigiPost(g) {
    R(g, 0, 0, 56, 50, PAPER2); R(g, 3, 3, 50, 40, '#e3ecf7'); R(g, 3, 31, 50, 12, '#d2def2'); R(g, 3, 31, 50, 1, '#c3d2ee');
    R(g, 3, 27, 30, 2, PENCIL2);
    R(g, 26, 7, 5, 30, PENCIL); R(g, 26, 7, 1, 30, PENCIL2); R(g, 30, 7, 1, 30, PENCIL2); R(g, 26, 7, 5, 1, PENCIL2);
    R(g, 31, 12, 5, 1, PENCIL2); R(g, 35, 13, 1, 1, PENCIL2); R(g, 34, 14, 3, 5, PENCIL2); R(g, 35, 15, 1, 3, GOLD1);
    ['KKKK.', 'HHHMK', 'MHMSK', 'KMSK.', '.KSK.', '..K..'].forEach((row, j) => [...row].forEach((ch, i) => {
      const c = { K: INK, H: '#fffaf0', M: '#eae0ca', S: '#b6aea6' }[ch]; if (c) R(g, 31 + i, 20 + j, 1, 1, c);
    }));
  }
  // a later mythic's gold spread (Myths): his plate (book/<id>_plate, baked from his risen drawing) in a gilt window under
  // his name, the rule and Arlo's quote mark. Book lays the rest over it: the plate, the glints and every word.
  const PLATE = [30, 48, 112, 90];
  function myth(g) {
    gold(g);
    const [x, y, w, h] = PLATE;
    R(g, x - 2, y - 2, w + 4, h + 4, GOLD2); R(g, x - 1, y - 1, w + 2, h + 2, GOLD1); R(g, x - 1, y - 1, w + 2, 1, GOLD3);
    for (const [cx, cy] of [[x - 3, y - 3], [x + w + 2, y - 3], [x - 3, y + h + 2], [x + w + 2, y + h + 2]]) R(g, cx, cy, 1, 1, GOLD3);
    R(g, 172, 103, 124, 1, PENCIL);
    for (const x of [170, 173]) { R(g, x, 129, 2, 2, BLUE); R(g, x + 1, 131, 1, 1, BLUE); }
  }
  // a band of light leaning right, for Book to sweep over the gold: as tall as what it sweeps
  const glint = h => piece(4 + Math.ceil(h / 2), h, g => { for (let j = 0; j < h; j++) R(g, Math.round((h - 1 - j) / 2), j, 4, 1, 'rgba(255,240,190,.38)'); });

  const prev = PARTS.fishing;
  PARTS.fishing = () => {
    prev();
    png('book/base.png', layer(base));
    png('book/malam.png', layer(g => { header(g, PL); ruled(g, PL, 41); header(g, PR); ruled(g, PR, 34); }));
    for (const id in GRID) png(`book/${id}.png`, layer(g => grid(g, GRID[id])));
    png('book/card.png', layer(g => card(g, true)));
    png('book/card_blank.png', layer(g => card(g, false)));
    png('book/ruler.png', layer(ruler));
    for (const [id, ico, c0, c1] of TABS) for (const on of [true, false]) png(`book/tab_${id}_${on ? 'on' : 'off'}.png`, tab(on, ico, c0, c1));
    // the blue pencil ring round the cell picked (both grids), and round the night picked
    for (const id in GRID) {
      const { cw, ch } = GRID[id], rx = cw / 2 - 1, ry = (ch - 3) / 2;
      png(`book/ring_${id}.png`, piece(cw + 1, ch - 2, g => { ring(g, rx + 1, Math.floor(ry), rx, Math.floor(ry), BLUE); ring(g, rx + 2, Math.floor(ry), rx, Math.floor(ry) - 1, BLUE); }));
    }
    png('book/ring_night.png', piece(11, 11, g => ring(g, 5, 5, 5, 5, BLUE)));
    for (const m in MORPHS) png(`book/stamp_${m}.png`, stamp(MORPHS[m]));
    png('book/stamp_none.png', stamp(null));
    png('book/check.png', piece(6, 4, g => icon(g, 'check', 0, 0, BLUE)));
    png('book/legenda.png', layer(legenda));
    for (const bob of [0, 1]) png(`book/legenda_notes_${bob}.png`, layer(g => notes(g, bob)));
    png('book/legenda_gigi.png', layer(gigi));
    for (const bob of [0, 1]) png(`book/legenda_gigi_notes_${bob}.png`, layer(g => gigiNotes(g, bob)));
    png('book/gigi_post.png', piece(56, 50, gigiPost));
    png('book/legenda_myth.png', layer(myth));
    // a pencil raindrop's slanting streak, for Book to let fall over his storm
    png('book/rain.png', piece(2, 3, g => { R(g, 1, 0, 1, 2, PENCIL); R(g, 0, 2, 1, 1, PENCIL); }));
    for (const h of [10, 42]) png(`book/glint_${h}.png`, glint(h));
    png('book/tape.png', piece(18, 5, g => tape(g, 1, 0, 16, 5, '#ffe9b0')));
    png('book/dash.png', piece(94, 1, g => { for (let x = 0; x < 94; x += 4) R(g, x, 0, 2, 1, PENCIL); }));
    // a fish no one has told Satria of yet: a pencil question mark
    png('book/unknown.png', piece(3, 6, g => { R(g, 0, 0, 3, 1, PENCIL); R(g, 2, 1, 1, 2, PENCIL); R(g, 1, 3, 1, 1, PENCIL); R(g, 1, 5, 1, 1, PENCIL); }));
  };
})();
