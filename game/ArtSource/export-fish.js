'use strict';
/* Fishing part: each fish's 4-frame swim strip (fish.js), one per size word for a ★ fish, and the colours a morph
   keeps. Writes fish/ under game/Assets/Resources/Art. */
(() => {
  const { KEEP, SIZES, COMMON, RARE, draw, sized } = FISH;
  const { canvas, png, json } = BAKE;
  const FRAMES = 4;

  // four frames side by side, each the same width
  function strip(sp, star) {
    const frames = Array.from({ length: FRAMES }, (_, f) => draw(sp, f, star)), w = frames[0][0].length, h = frames[0].length;
    const [c, g] = canvas(w * FRAMES, h);
    frames.forEach((rows, f) => rows.forEach((row, y) => row.forEach((col, x) => { if (col) { g.fillStyle = col; g.fillRect(f * w + x, y, 1, 1); } })));
    return c;
  }

  PARTS.fishing = () => {
    for (const id in COMMON) png(`fish/${id}.png`, strip(COMMON[id], false));
    for (const id in RARE) for (const [size, f] of SIZES) png(`fish/${id}_${size}.png`, strip(sized(RARE[id], f), true));
    json('fish/keep.json', { colours: KEEP });
  };
})();
