'use strict';
/* Sound part: the presentation's music, evening wind and small sounds (presentation/audio.js) -> sound/ under game/Assets/Resources/Art.
   Sound does all the synthesis: each render hands it an OfflineAudioContext in place of its AudioContext, with a clock
   (currentTime) we set by hand, and plays through its own _play, _windBed and sfx. The synthesis is mono; every file
   keeps the presentation's levels (through its master gain) and goes out as a float WAV, which export.py encodes. */
(() => {
  const RATE = 44100;
  const SETTLE = 0.25;                        // Sound eases into its mood's filter and echo over 10 ms; start once they're set
  const LOUD = -38;                           // every mood's loudness (RMS, dBFS), the dusk theme's, so none sounds faint by the others
  const WIND = 2 / 0.07, FADE = 4;            // the wind loop: two periods of its 0.07 Hz swell, so its loudness lines up
  const MOODS = ['dusk', 'night', 'shop', 'memory', 'resolved', 'coast', 'loom', 'letter', 'dawn', 'market', 'fishing', 'senandung'];
  const EFFECTS = ['bell', 'tick', 'chime', 'motif', 'page', 'pop', 'wrong', 'right', 'whoosh', 'latch', 'bus_far', 'bus_stop', 'drop', 'gate', 'door', 'bed', 'blow', 'crickets', 'bell_toll', 'match', 'scrub', 'pour', 'hiss', 'kettle', 'pen', 'sift', 'thump', 'click', 'ting', 'ticktock', 'oil', 'flare', 'whistle', 'rain', 'clink', 'snip', 'rustle', 'whir', 'trrak', 'knot', 'spray', 'lullaby',
    'pump', 'squeal', 'gurgle', 'tumbler', 'blot', 'pinch', 'fan',
    'lantern_out', 'waves', 'chain', 'tea', 'projector', 'shutter', 'thunder', 'drip', 'vault', 'ledger', 'seal', 'unfold', 'run', 'start_whistle', 'radio_static', 'radio_hum', 'musicbox', 'tear', 'flutter', 'train', 'cheer', 'stamp',
    'climb', 'gust', 'sreek', 'snag', 'pluck', 'slosh', 'ice', 'bubble', 'alarm', 'radio_crackle', 'radio_howl', 'radio_tone', 'keroncong', 'ink_spill', 'wax_press',
    'crank', 'mbox_1', 'mbox_2', 'mbox_3', 'mbox_4', 'klangg', 'stall', 'drawer', 'rip', 'crumple',
    'cast', 'zip', 'plop', 'bite', 'reel', 'reel_fast', 'snap', 'land', 'book_open', 'book_close', 'page_turn', 'rumble', 'dive', 'gigi_thrum', 'gigi_surge', 'gigi_jaws', 'gigi_slap', 'whale_song'];

  // Math.random with a fixed seed (mulberry32), so Sound's noise, and so every export, comes out the same.
  const seeded = a => () => {
    a = (a + 0x6D2B79F5) | 0;
    let t = Math.imul(a ^ (a >>> 15), 1 | a);
    t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };

  /* Render `secs` seconds of a fresh Sound in `mood`. play(s, clock) queues what to hear; Sound reads clock.t as the time
     now. Returns the samples. */
  async function render(secs, play, mood = 'dusk') {
    const ctx = new OfflineAudioContext(1, Math.ceil(secs * RATE), RATE), clock = { t: 0 };
    // Sound plays only while its context runs, and takes the time from it: here both come from us.
    Object.defineProperties(ctx, { state: { value: 'running' }, currentTime: { get: () => clock.t } });
    const { AudioContext } = window, { random } = Math;
    window.AudioContext = function () { return ctx; };   // Sound's _init builds its graph in ctx...
    Math.random = seeded(1817);                          // ...and fills its noise buffer
    const s = new Sound(); s._scene = mood; s._init();
    window.AudioContext = AudioContext; Math.random = random;
    s._on = true;          // sfx() plays only while the sound is on
    s._track = () => {};   // no voice cap: it counts each voice until it ends, and here every voice is queued up front
    play(s, clock);
    return (await ctx.startRendering()).getChannelData(0);
  }

  // One loop of a mood, seamless: its eighths play once from the first bar, and what still rings past the loop's end
  // (note decays, the echo) is folded back onto its start, as it sounds once the music has been playing a while.
  // Each mood loops at its own tempo and bar (Sound.meter), and is evened out to LOUD.
  async function music(mood) {
    const { step, steps } = Sound.meter(mood), at = Math.round(SETTLE * RATE), n = Math.round(steps * step * RATE);
    const d = await render((at + 2 * n) / RATE, s => {
      s.mus.gain.value = 1;   // the music already up, not fading in
      for (let i = 0; i < steps; i++) s._play(i, at / RATE + i * step);
    }, mood);
    const loop = d.slice(at, at + n);
    for (let i = 0; i < n; i++) loop[i] += d[at + n + i];
    let sq = 0;
    for (let i = 0; i < n; i++) sq += loop[i] * loop[i];
    const k = 10 ** (LOUD / 20) / Math.sqrt(sq / n);
    for (let i = 0; i < n; i++) loop[i] *= k;
    return loop;
  }

  // The wind bed after its 4 s fade-in. The FADE seconds that follow the loop cross-fade into its start (at equal power,
  // as the two stretches of noise are unrelated), so the end runs straight on into the start.
  async function wind() {
    const at = 4 * RATE, n = Math.round(WIND * RATE), x = FADE * RATE;
    const d = await render((at + n + x) / RATE, s => s._windBed(true));
    const loop = d.slice(at, at + n);
    for (let i = 0; i < x; i++) {
      const a = (Math.PI / 2) * (i / x);
      loop[i] = loop[i] * Math.sin(a) + d[at + n + i] * Math.cos(a);
    }
    return loop;
  }

  // One loop of a phase's ambience, seamless the way the music is: what still rings past its end folds back onto its start.
  async function ambience(name) {
    const L = Sound.ambienceLength, n = L * RATE;
    const d = await render(L + 3, s => s._ambience(name, 0, 1952));
    const loop = d.slice(0, n);
    for (let i = n; i < d.length; i++) loop[i - n] += d[i];
    return loop;
  }

  // One effect, trimmed to its sound and its decay. k picks the variation: footsteps cycle through four.
  async function effect(name, opts = {}, k = 0) {
    const d = await render(6, s => { s._n = k; s.sfx(name, opts); });   // 6 s is more than any effect needs, as checked below
    let a = 0, b = d.length;
    while (a < b && !d[a]) a++;
    while (b > a && !d[b - 1]) b--;
    if (b === d.length) throw new Error(`sound: ${name} is silent, or still rings at the end of its render`);
    return d.slice(a, b);
  }

  // A mono 32-bit float WAV, as a data URL.
  function wav(samples) {
    const h = new DataView(new ArrayBuffer(44)), text = (at, s) => [...s].forEach((c, i) => h.setUint8(at + i, c.charCodeAt(0)));
    text(0, 'RIFF'); h.setUint32(4, 36 + samples.byteLength, true); text(8, 'WAVE');
    text(12, 'fmt '); h.setUint32(16, 16, true); h.setUint16(20, 3, true); h.setUint16(22, 1, true);   // IEEE float, mono
    h.setUint32(24, RATE, true); h.setUint32(28, RATE * 4, true); h.setUint16(32, 4, true); h.setUint16(34, 32, true);
    text(36, 'data'); h.setUint32(40, samples.byteLength, true);
    return new Promise(done => {
      const r = new FileReader();
      r.onload = () => done(r.result);
      r.readAsDataURL(new Blob([h, samples], { type: 'audio/wav' }));
    });
  }

  PARTS.sound = async () => {
    const put = async (name, samples) => { BAKE.out[`sound/${name}.ogg`] = await wav(samples); };
    for (const mood of MOODS) await put(`music_${mood}`, await music(mood));
    await put('wind', await wind());
    for (const name of Sound.ambiences) await put(`amb_${name}`, await ambience(name));
    for (const name of EFFECTS) await put(name, await effect(name));
    for (const id of Sound.voices) await put(`voice_${id}`, await effect(`voice_${id}`));
    for (let k = 0; k < 4; k++) {
      await put(`step_wood_${k}`, await effect('step', { surface: 'wood' }, k));
      await put(`step_${k}`, await effect('step', {}, k));
    }
  };
})();
