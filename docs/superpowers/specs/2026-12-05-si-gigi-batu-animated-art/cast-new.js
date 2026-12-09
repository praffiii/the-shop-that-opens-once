'use strict';
/* New reaction poses for Si Gigi Batu (v6 mock), authored in the exact same style and
   primitives as game/ArtSource/chars.js so they can be ported into chars.js almost verbatim.

   Porting guide into game/ArtSource/chars.js:
   1. Add EYE.wideUp and EYE.squeeze to EYE (~line 102).
   2. Add TORSO_RECLINE (tilted-back torso grid, using ch.torso.key) for reclined 'knocked' pose,
      and optional `a.thick` (extra face-side ink separation for bare shielding forearm) in arm().
   3. Add the optional `up` parameter to antenna() (~line 1085) for startled upright antennae,
      and pass `r.antUp` from render() (~line 1119).
   4. Copy the 4 case blocks in rig() below ('startled', 'knocked', 'rise', 'shield') into
      chars.js's rig() switch (~line 968).
      - 'startled' replaces 'shocked' (frames: 2, fps: 5) — Arlo approved in v5, unchanged.
      - 'knocked' (frames: 2, fps: 2) and 'rise' (frames: 2, fps: 3) are added to courier.
      - 'shield' (frames: 2, fps: 4) works for both courier (arm raised with thick dark
        separation in front of face, rod held cleanly low-forward out to the right) and
        arlo / other ants (approved in v5, unchanged).
   5. Register the pose names in POSES, FPS, and HAS[id]. */
(() => {
  const PAL = {
    ink: '#2a1b22', pupil: '#1b1016', white: '#ffffff',
    cream0: '#fffaf0', cream1: '#f5e6c8',
    roofR4: '#742d35',
    ant0: '#ffb08a', ant1: '#f27a4a', ant2: '#d9542e', ant3: '#a93a24', ant4: '#72261c',
    cap0: '#c9f28c', cap1: '#86d964', cap2: '#4fb34f', cap3: '#34884a', cap4: '#255e3d',
    water4: '#2c86c7', water5: '#255fa3', water6: '#1f437a',
    moss2: '#7c9b45', moss3: '#58733a',
    brass1: '#f7cf6a', brass2: '#d9a443', brass3: '#a8732f',
  };
  const col = c => (c in PAL ? PAL[c] : c);

  function canvas(w, h) {
    const c = document.createElement('canvas');
    c.width = w; c.height = h;
    const x = c.getContext('2d', { willReadFrequently: true });
    x.imageSmoothingEnabled = false;
    return [c, x];
  }
  const rect = (x, px, py, w, h, c) => { x.fillStyle = col(c); x.fillRect(Math.round(px), Math.round(py), Math.round(w), Math.round(h)); };
  const dot = (x, px, py, c) => rect(x, px, py, 1, 1, c);
  function line(x, x0, y0, x1, y1, c) {
    x0 = Math.round(x0); y0 = Math.round(y0); x1 = Math.round(x1); y1 = Math.round(y1);
    const dx = Math.abs(x1 - x0), dy = -Math.abs(y1 - y0), sx = x0 < x1 ? 1 : -1, sy = y0 < y1 ? 1 : -1;
    let e = dx + dy;
    x.fillStyle = col(c);
    for (;;) {
      x.fillRect(x0, y0, 1, 1);
      if (x0 === x1 && y0 === y1) break;
      const e2 = 2 * e;
      if (e2 >= dy) { e += dy; x0 += sx; }
      if (e2 <= dx) { e += dx; y0 += sy; }
    }
  }
  function grid(rows, key) {
    const h = rows.length, w = Math.max(...rows.map(r => r.length));
    const [c, x] = canvas(w, h);
    rows.forEach((r, y) => {
      for (let i = 0; i < r.length; i++) {
        const k = r[i];
        if (k === '.' || k === ' ') continue;
        x.fillStyle = col(key[k]);
        x.fillRect(i, y, 1, 1);
      }
    });
    return c;
  }
  function outlined(rows, key) {
    const h = rows.length, w = Math.max(...rows.map(r => r.length));
    const on = (i, j) => j >= 0 && j < h && i >= 0 && i < w && rows[j][i] !== undefined && rows[j][i] !== '.' && rows[j][i] !== ' ';
    const [c, x] = canvas(w + 2, h + 2);
    x.fillStyle = PAL.ink;
    for (let j = -1; j <= h; j++) for (let i = -1; i <= w; i++)
      if (!on(i, j) && (on(i - 1, j) || on(i + 1, j) || on(i, j - 1) || on(i, j + 1))) x.fillRect(i + 1, j + 1, 1, 1);
    x.drawImage(grid(rows, key), 1, 1);
    return c;
  }

  /* ---------------- shared body grids & cast specs (verbatim from chars.js) ---------------- */
  const BK = { a: 'ant0', b: 'ant1', c: 'ant2', d: 'ant3', e: 'ant4' };
  const CAP = { 1: 'cap0', 2: 'cap1', 3: 'cap2', 4: 'cap3', 5: 'cap4', w: 'cream0', v: 'cream1' };
  const HEAD_A = [
    '..aabbbb..',
    '.abbbbbbbc',
    'abbbbbbbcc',
    'bbbbbbbccc',
    'bbbbbbcccc',
    'bbbbcccccc',
    'bccccccccc',
    '.cccccccdd',
    '.dcccccdd.',
    '...ddddd..',
  ];
  const ABD_A = [
    '...bbbb..',
    '.bbabbbb.',
    'bbaabbbbc',
    'bbbbbbccc',
    'cbbbccccc',
    '.ccccccd.',
    '...dddd..',
  ];
  // Reclined (~45 deg backward) torso grid for Satria's knocked-back pose (uses ch.torso.key)
  const TORSO_RECLINE = [
    '.bccc4...',
    'bcccc43..',
    'bccc43dd.',
    '.ccc43ddd',
    '..cc43dde',
    '...cddeee',
    '....eeee.',
  ];
  const LAY_A = {
    head: [20, 14], torso: [16, 23], abd: [8, 25], hipF: [20, 31], hipB: [17, 31],
    shN: [19, 26], shF: [17, 26], leg: 8, eye: [5, 4], mouth: [6, 8], arm: 4,
    ant: [
      { base: [2, -1], path: [[0, -1], [0, -2], [1, -3], [1, -4], [2, -5], [2, -6]] },
      { base: [6, -1], path: [[0, -1], [1, -2], [1, -3], [2, -4], [2, -5], [3, -6]] },
    ],
  };

  const EK = { w: 'cream0', h: 'white', p: 'pupil', k: 'ink' };
  const EYE = {
    open:    ['.ww.', 'wwph', 'wwpp', '.ww.'],
    wide:    ['wwww', 'wwph', 'wwpw', '.ww.'],
    // NEW eyes for chars.js:
    wideUp:  ['wwph', 'wwpp', 'wwww', '.ww.'],   // wide eye staring up at the towering head
    squeeze: ['kk..', '..kk', 'kk..', '....'],   // squeezed shut '>' wince against spray
  };
  const MK = { k: 'ink', r: 'roofR4' };
  const MOUTH = {
    closed: ['.kk', '...'],
    open:   ['.kr', '.kk'],
    sad:    ['.kk', 'k..'],
  };

  const CAST = {
    courier: {
      id: 'courier',
      sleeve: ['ant1', 'ant2'],
      torso: {
        rows: ['.cccc4.', 'cccc43d', 'ccc43dd', 'cc43ddd', 'c43dddd', '43ddddd', '.dddde.', '..eee..'],
        key: { ...BK, 3: 'cap2', 4: 'cap3' },
      },
      bent: 1,
      parts: [
        { z: 'body', at: [-7, -3], rows: ['.222223.', '22ww2233', '22wv2233', '44444444', '33333334', '.444444.'], key: CAP },
        { z: 'hat', at: [-1, -1], rows: ['..12222223.....', '.12ww222333....', '122wv2233333...', '444444444443333'], key: CAP },
      ],
    },
    arlo: {
      id: 'arlo',
      sleeve: ['water4', 'water5'],
      torso: {
        rows: ['.kNNNN.', 'kNnNnNN', 'kNnNnNN', 'NNnNnNn', 'NNnNnNn', 'NnNnNnn', '.oooOO.', '..OOO..'],
        key: { k: 'water4', N: 'water5', n: 'water6', o: 'moss2', O: 'moss3' },
      },
      shoe: 'boot',
      parts: [
        { z: 'hat', at: [-1, -2], rows: ['...11111...', '.112222222.', '12222222223', '33333333333'], key: { 1: 'brass1', 2: 'brass2', 3: 'brass3' } },
      ],
    },
  };

  /* ---------------- rig & rendering primitives (matching chars.js) ---------------- */
  function knee(a, b, len) {
    const dx = b[0] - a[0], dy = b[1] - a[1], d = Math.hypot(dx, dy) || 1;
    const off = d < len ? Math.sqrt((len / 2) ** 2 - (d / 2) ** 2) : 0;
    return [Math.round((a[0] + b[0]) / 2 + off * dy / d), Math.round((a[1] + b[1]) / 2 - off * dx / d)];
  }
  function raster(x0, y0, x1, y1, fn) {
    const dx = Math.abs(x1 - x0), dy = -Math.abs(y1 - y0), sx = x0 < x1 ? 1 : -1, sy = y0 < y1 ? 1 : -1;
    let e = dx + dy;
    for (;;) {
      fn(x0, y0);
      if (x0 === x1 && y0 === y1) break;
      const e2 = 2 * e;
      if (e2 >= dy) { e += dy; x0 += sx; }
      if (e2 <= dx) { e += dx; y0 += sy; }
    }
  }
  function leg(x, l, L, shoe) {
    const c = l.far ? 'ant3' : 'ink';
    const kn = l.knee || knee(l.hip, l.foot, L.leg);
    line(x, l.hip[0], l.hip[1], kn[0], kn[1], c);
    line(x, kn[0], kn[1], l.foot[0], l.foot[1], c);
    if (shoe === 'boot') {
      rect(x, l.foot[0] - 1, l.foot[1] - 5, 2, 6, l.far ? 'moss3' : 'moss2');
      rect(x, l.foot[0], l.foot[1], 2, 1, 'ink');
    } else if (!l.far) {
      dot(x, l.foot[0] + 1, l.foot[1], c);
    }
  }
  function arm(x, a, ch) {
    const p = a.pts, [lit, shade, bare] = ch.sleeve, [g0, g1, g2] = ['ant0', 'ant1', 'ant2'];
    const up = a.far ? shade : lit, fore = a.hi ? g0 : (bare ? (a.far ? 'ant2' : 'ant1') : up);
    const el = p.length > 2 ? p[1] : [Math.round((p[0][0] + p[1][0]) / 2), Math.round((p[0][1] + p[1][1]) / 2)];
    const h = p[p.length - 1], core = new Map(), foreSet = new Set();
    const set = (px, py, c, isFore = false) => {
      const key = px + ',' + py;
      core.set(key, [px, py, c]);
      if (isFore) foreSet.add(key);
    };
    raster(p[0][0], p[0][1], el[0], el[1], (px, py) => set(px, py, up, false));
    raster(el[0], el[1], h[0], h[1], (px, py) => set(px, py, fore, true));
    const hand = a.far ? g2 : g1;
    set(h[0], h[1] - 1, a.far ? g1 : g0, true); set(h[0] + 1, h[1] - 1, hand, true);
    set(h[0], h[1], hand, true); set(h[0] + 1, h[1], hand, true);
    const ol = a.far ? 'ant4' : 'ink';
    for (const [k, [px, py]] of core.entries()) {
      const dirs = (a.thick && foreSet.has(k))
        ? [[1, 0], [-1, 0], [0, 1], [0, -1], [-2, 0], [-1, -1], [-1, 1]]
        : [[1, 0], [-1, 0], [0, 1], [0, -1]];
      for (const [ox, oy] of dirs)
        if (!core.has((px + ox) + ',' + (py + oy))) dot(x, px + ox, py + oy, ol);
    }
    for (const [px, py, c] of core.values()) dot(x, px, py, c);
  }

  // Same as chars.js antenna(), extended with `up` (0 = normal, 1 = stiff vertical recoil, 2 = held upright tremble)
  function antenna(x, hx, hy, spec, sway, bent, droop, idx, up = 0) {
    const bx = hx + spec.base[0], by = hy + spec.base[1];
    if (up) {
      const tilt = idx === 0 ? -1 : 1;
      const len = up === 1 ? 7 : 6;
      const path = [];
      for (let step = 1; step <= len; step++) {
        const ax = step >= 4 ? tilt * (up === 1 && step >= 6 ? 1 : (step >= 5 ? 1 : 0)) : 0;
        path.push([bx + ax + (step >= 5 ? sway : 0), by - step]);
      }
      for (const [px, py] of path) dot(x, px, py, 'ink');
      const [lx, ly] = path[path.length - 1];
      const cx = lx + (idx === 0 ? -1 : 0), cy = ly - 2;
      rect(x, cx, cy, 2, 2, 'ant2'); dot(x, cx, cy, 'ant1'); dot(x, cx + 1, cy + 1, 'ant3');
      return;
    }
    const shift = (dx, dy) => [bx + dx + (dy <= -4 ? sway : 0), by + dy + (dy <= -4 ? droop : 0)];
    for (const [dx, dy] of spec.path) { const [px, py] = shift(dx, dy); dot(x, px, py, 'ink'); }
    const [lx, ly] = shift(...spec.path[spec.path.length - 1]);
    let cx = lx + 1, cy = ly - 2;
    if (bent) { dot(x, lx + 1, ly - 1, 'ink'); cx = lx + 2; cy = ly - 1; }
    rect(x, cx, cy, 2, 2, 'ant2'); dot(x, cx, cy, 'ant1'); dot(x, cx + 1, cy + 1, 'ant3');
  }

  /* ---------------- NEW POSES: rig() cases (ready to drop into chars.js) ---------------- */
  function rig(ch, pose, f) {
    const L = LAY_A, G = 37;
    const r = {
      dx: 0, dy: 0, hx: 0, hy: 0,
      eye: 'open', mouth: 'closed', sway: 0, droop: 0, antUp: 0,
      behind: false, hold: null,
      recline: false, abdOff: null, bagOff: null, hatOff: null, hipOff: null, shNOff: null, shFOff: null,
      armNThick: false, armNHi: false,
    };
    const leg3 = (fx, fl, bx, bl) => [
      { far: true, hip: L.hipF, foot: [L.hipF[0] + 1 + bx, G - 1 - bl] },
      { hip: L.hipB, foot: [L.hipB[0] + bx, G - bl] },
      { hip: L.hipF, foot: [L.hipF[0] + fx, G - fl] },
    ];
    let legs = [
      { far: true, hip: L.hipF, foot: [L.hipF[0] + 4, G - 1] },
      { hip: L.hipB, foot: [L.hipB[0] - 2, G] },
      { hip: L.hipF, foot: [L.hipF[0] + 2, G] },
    ];
    let armN = [[1, L.arm]], armF = [[0, L.arm]];

    switch (pose) {
      case 'startled':   // Arlo (approved in v5, unchanged): antennae shot up, both hands up to head height, recoiling
        r.dx = f ? -1 : -2;
        r.dy = f ? 0 : -1;
        r.hx = f ? -1 : -2;
        r.hy = f ? 0 : -1;
        r.eye = 'wide';
        r.mouth = 'open';
        r.antUp = f ? 2 : 1;
        r.sway = f ? 0 : -1;
        legs = f ? leg3(4, 0, -2, 0) : leg3(4, 1, -2, 0);
        armN = f ? [[-4, -2], [-6, -8]] : [[-5, -3], [-6, -9]];
        armF = f ? [[9, -1], [14, -7]] : [[9, -2], [14, -9]];
        break;

      case 'knocked':   // Satria (v6): knocked flat on his backside — reclined torso, head leaned far back, back arm braced on planks, legs flung forward, rod held out cleanly to the right
        r.recline = true;
        r.eye = 'wideUp';
        r.mouth = 'open';
        r.hatOff = [-1, 0];      // cap tipped slightly back from the fall
        if (f === 0) {
          // f0: impact slam — thrown flat back, bracing elbow bent absorbing impact, feet kicked UP off the planks
          r.dx = -2; r.dy = 4;
          r.hx = -8; r.hy = 3;   // head at (10, 21) — thrown far back behind hips
          r.sway = -3;
          r.abdOff = [10, 2];    // backside planted forward-low on planks at (16, 31) so body slopes far back!
          r.bagOff = [0, 1];     // green pack tilted behind reclined back at (7, 25)
          r.hipOff = [5, 0];     // hips at (20, 35) / (23, 35)
          r.shFOff = [-2, -1];   // back shoulder (13, 29) -> braces down-left on deck at (6, 36)
          r.shNOff = [2, -1];    // front shoulder (19, 29) -> holds rod cleanly out-right at (28, 25)
          armF = [[-4, 4], [-7, 7]];
          armN = [[5, -1], [9, -4]];
          legs = [
            { far: true, hip: [L.hipF[0], L.hipF[1] - 1], foot: [34, 31], knee: [29, 31], absKnee: true },
            { hip: L.hipB, foot: [31, 34], knee: [26, 33], absKnee: true },
            { hip: L.hipF, foot: [36, 32], knee: [29, 32], absKnee: true },
          ];
        } else {
          // f1: knocked flat back, propped on straightened back arm, legs sprawled far forward (clearly knocked back, NOT sitting)
          r.dx = -1; r.dy = 3;
          r.hx = -8; r.hy = 2;   // head at (11, 19) — still 9px behind standing!
          r.sway = -2;
          r.abdOff = [9, 3];     // backside flat on planks at (16, 31) — unmistakable diagonal recline from head (11,19) to hips (23,35)
          r.bagOff = [-1, 1];    // green pack behind reclined back at (7, 24)
          r.hipOff = [4, 1];     // hips at (20, 35) / (23, 35)
          r.shFOff = [-2, -1];   // back shoulder (14, 28) -> braced straight down-left on planks at (7, 36)
          r.shNOff = [2, -1];    // front shoulder (20, 28) -> holds rod cleanly out-right at (29, 24)
          armF = [[-4, 4], [-7, 8]];
          armN = [[5, -1], [9, -4]];
          legs = [
            { far: true, hip: [L.hipF[0], L.hipF[1] - 1], foot: [35, 35], knee: [29, 32], absKnee: true },
            { hip: L.hipB, foot: [32, 37], knee: [26, 33], absKnee: true },
            { hip: L.hipF, foot: [36, 36], knee: [30, 33], absKnee: true },
          ];
        }
        break;

      case 'rise':   // Satria (v6): clear transition from knocked to standing — f0 pushing off back hand & front knee, f1 back hand lifted off planks as he rises, rod always cleanly out right
        if (f === 0) {
          // f0: pushing off the planks from his back hand while pulling front foot underneath into a bent knee
          r.dx = 0; r.dy = 4;
          r.hx = -4; r.hy = -1;  // head at (16, 17) — halfway forward from knocked (11,19) to idle (20,14)
          r.eye = 'open'; r.mouth = 'open';
          r.sway = -1;
          r.abdOff = [4, 0];     // abdomen lifting off planks at (12, 29), leaving open air behind for back push-off arm
          r.bagOff = [-1, 0];    // pack at (8, 24)
          r.shFOff = [-2, 0];    // back shoulder (15, 30) -> pushing off planks behind at (8, 36)
          r.shNOff = [1, -1];    // front edge of torso (20, 29) -> rod held cleanly out right at (29, 27)
          armF = [[-5, 3], [-7, 6]];
          armN = [[4, 0], [9, -2]];
          legs = [
            { far: true, hip: L.hipF, foot: [21, G - 1], knee: [21, 34], absKnee: true },
            { hip: L.hipB, foot: [14, G], knee: [16, 36], absKnee: true },
            { hip: L.hipF, foot: [26, G], knee: [25, 33], absKnee: true },
          ];
        } else {
          // f1: back hand lifted 3px off planks trailing for balance, knees straightening toward standing, rod held out cleanly to the right
          r.dx = 0; r.dy = 2;
          r.hx = -1; r.hy = -1;  // head at (19, 15) — almost upright (idle is 20,14)
          r.eye = 'open'; r.mouth = 'closed';
          r.abdOff = [2, -1];    // abdomen lifted to (10, 26) leaving clean air behind for lifted back hand
          r.shFOff = [-2, 0];    // back shoulder (15, 28) -> trailing hand lifted off planks at (8, 33) (opposite side from rod arm!)
          r.shNOff = [1, 0];     // front edge of torso (20, 28) -> holds rod cleanly out-right at (28, 26)
          armF = [[-4, 3], [-7, 5]];
          armN = [[4, -1], [8, -2]];
          legs = [
            { far: true, hip: L.hipF, foot: [22, G - 1] },
            { hip: L.hipB, foot: [14, G] },
            { hip: L.hipF, foot: [26, G], knee: [25, 34], absKnee: true },
          ];
        }
        break;

      case 'shield':
        if (ch.id === 'courier') {
          // Satria (v6): ducked & pulled back from tail spray, near forearm angled protectively up-inward across his face
          // with a thick 2px dark outline + bright highlight separating bare forearm from orange head;
          // far arm holds rod naturally bent low-forward strictly to the right so rod never crosses body or arms.
          r.eye = 'squeeze';
          r.mouth = 'sad';
          r.droop = 2;
          r.armNThick = true;
          r.armNHi = true;
          if (f === 0) {
            r.dx = -3; r.dy = 2;
            r.hx = -5; r.hy = 1;   // head tucked back at (12, 17), fill ends x=21, outline x=22
            r.sway = -2;
            r.shNOff = [1, -1];    // front edge of torso (17, 27) -> elbow out (24, 25) -> forearm angled inward-up to fist (22, 20)
            r.shFOff = [4, 0];     // lower-front chest (18, 28) -> bent elbow (22, 31) -> rod hand (27, 29)
            armN = [[7, -2], [5, -7]];
            armF = [[4, 3], [9, 1]];
            r.hold = [10, 2];      // sN (17,27) + [10,2] = (27,29) == exact far rod hand!
            legs = [
              { far: true, hip: L.hipF, foot: [20, G - 1] },
              { hip: L.hipB, foot: [11, G] },
              { hip: L.hipF, foot: [23, G] },
            ];
          } else {
            r.dx = -2; r.dy = 1;
            r.hx = -5; r.hy = 1;   // head at (13, 16), fill ends x=22, outline x=23
            r.sway = -3;
            r.shNOff = [1, -1];    // (18, 26) -> elbow out (25, 24) -> forearm angled inward-up to fist (23, 19)
            r.shFOff = [4, 0];     // (19, 27) -> bent elbow (23, 30) -> rod hand (28, 28)
            armN = [[7, -2], [5, -7]];
            armF = [[4, 3], [9, 1]];
            r.hold = [10, 2];      // sN (18,26) + [10,2] = (28,28) == exact far rod hand!
            legs = [
              { far: true, hip: L.hipF, foot: [21, G - 1] },
              { hip: L.hipB, foot: [12, G] },
              { hip: L.hipF, foot: [24, G] },
            ];
          }
        } else {
          // Arlo (approved in v5, unchanged): ducking low, eye squeezed shut, both arms arched over yellow hat
          r.dx = f ? -2 : -1;
          r.dy = f ? 2 : 3;
          r.hx = -2;
          r.hy = 2;
          r.eye = 'squeeze';
          r.mouth = 'sad';
          r.sway = -2;
          r.droop = 3;
          legs = leg3(4, 0, -3, 0);
          armN = f ? [[-4, -7], [2, -12]] : [[-4, -7], [2, -13]];
          armF = f ? [[12, -5], [9, -12]] : [[13, -6], [9, -13]];
        }
        break;
    }

    const o = p => [p[0] + r.dx, p[1] + r.dy];
    const hipBase = p => [p[0] + r.dx + (r.hipOff ? r.hipOff[0] : 0), p[1] + r.dy + (r.hipOff ? r.hipOff[1] : 0)];
    const sN = [L.shN[0] + r.dx + (r.shNOff ? r.shNOff[0] : 0), L.shN[1] + r.dy + (r.shNOff ? r.shNOff[1] : 0)];
    const sF = [L.shF[0] + r.dx + (r.shFOff ? r.shFOff[0] : 0), L.shF[1] + r.dy + (r.shFOff ? r.shFOff[1] : 0)];
    const abs = (s, pts) => pts.map(p => [s[0] + p[0], s[1] + p[1]]);
    r.legs = legs.map(l => ({
      far: !!l.far,
      hip: hipBase(l.hip),
      foot: l.foot,
      knee: l.knee ? (l.absKnee ? l.knee : o(l.knee)) : null,
    }));
    r.arms = [
      { far: true, pts: [sF, ...abs(sF, armF)] },
      { far: false, thick: r.armNThick, hi: r.armNHi, pts: [sN, ...abs(sN, armN)] },
    ];
    if (r.hold) r.hold = [sN[0] + r.hold[0], sN[1] + r.hold[1]];
    return r;
  }

  const partCache = {};
  function parts(id) {
    if (!partCache[id]) {
      const ch = CAST[id];
      partCache[id] = {
        head: outlined(HEAD_A, BK),
        abd: outlined(ABD_A, BK),
        torso: outlined(ch.torso.rows, ch.torso.key),
        torsoRecline: outlined(TORSO_RECLINE, ch.torso.key),
        extra: ch.parts.map(p => ({ ...p, img: p.ol === false ? grid(p.rows, p.key) : outlined(p.rows, p.key) })),
      };
    }
    return partCache[id];
  }
  const putImg = (x, img, fx, fy, ol = true) => x.drawImage(img, fx - (ol ? 1 : 0), fy - (ol ? 1 : 0));

  function renderFrame(id, pose, f) {
    const ch = CAST[id], P = parts(id), r = rig(ch, pose, f), L = LAY_A;
    const [c, x] = canvas(40, 40);
    const hx = L.head[0] + r.dx + r.hx, hy = L.head[1] + r.dy + r.hy;
    const tx0 = L.torso[0] + r.dx, ty0 = L.torso[1] + r.dy;
    const ax0 = L.abd[0] + r.dx + (r.abdOff ? r.abdOff[0] : 0);
    const ay0 = L.abd[1] + r.dy + (r.abdOff ? r.abdOff[1] : 0);
    const layer = z => {
      for (const p of P.extra) if (p.z === z) {
        const base = (z === 'body' || z === 'neck') ? [tx0, ty0] : [hx, hy];
        const bo = z === 'body' && r.bagOff ? r.bagOff : (z === 'hat' && r.hatOff ? r.hatOff : [0, 0]);
        putImg(x, p.img, base[0] + p.at[0] + bo[0], base[1] + p.at[1] + bo[1], p.ol !== false);
      }
    };

    for (const l of r.legs) if (l.far) leg(x, l, L, ch.shoe);
    arm(x, r.arms[0], ch);
    putImg(x, P.abd, ax0, ay0);
    for (const l of r.legs) if (!l.far) leg(x, l, L, ch.shoe);
    putImg(x, r.recline ? P.torsoRecline : P.torso, tx0, ty0);
    layer('body');
    if (r.behind) arm(x, r.arms[1], ch);
    putImg(x, P.head, hx, hy);
    x.drawImage(grid(EYE[r.eye] || EYE.open, EK), hx + L.eye[0], hy + L.eye[1]);
    x.drawImage(grid(MOUTH[r.mouth], MK), hx + L.mouth[0], hy + L.mouth[1]);
    L.ant.forEach((a, i) => antenna(x, hx, hy, a, r.sway, ch.bent === i, r.droop, i, r.antUp));
    layer('hat');
    if (!r.behind) arm(x, r.arms[1], ch);
    return c;
  }

  function handOffset(id, pose, f) {
    const r = rig(CAST[id], pose, f);
    const a = r.arms[1].pts;
    const h = r.hold || a[a.length - 1];
    return [h[0] - 20, h[1] - 37];
  }

  const SPEC = {
    arlo: {
      startled: { frames: 2, fps: 5, stride: 3 },
      shield:   { frames: 2, fps: 4, stride: 3 },
    },
    courier: {
      knocked: { frames: 2, fps: 2, stride: 3 },
      rise:    { frames: 2, fps: 3, stride: 3 },
      shield:  { frames: 2, fps: 4, stride: 3 },
    },
  };

  function register(charsData) {
    const built = {};
    for (const id of Object.keys(SPEC)) {
      built[id] = {};
      for (const pose of Object.keys(SPEC[id])) {
        const meta = SPEC[id][pose];
        const [strip, sx] = canvas(40 * meta.frames, 40);
        const hands = [], canvases = [];
        for (let f = 0; f < meta.frames; f++) {
          const fc = renderFrame(id, pose, f);
          sx.drawImage(fc, f * 40, 0);
          canvases.push(fc);
          hands.push(handOffset(id, pose, f));
        }
        const p = new Uint32Array(sx.getImageData(0, 0, strip.width, strip.height).data.buffer);
        const entry = {
          row: 0,
          frames: meta.frames,
          fps: meta.fps,
          stride: meta.stride,
          hand: hands,
          sheet: { w: strip.width, h: strip.height, p },
          canvases,
        };
        charsData.chars[id].poses[pose] = entry;
        built[id][pose] = entry;
      }
    }
    return built;
  }

  window.CAST_NEW = { SPEC, register, renderFrame, handOffset };
})();
