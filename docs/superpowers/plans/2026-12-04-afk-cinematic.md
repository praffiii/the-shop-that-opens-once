# AFK Cinematic Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** When Satria dozes off in the fishing view, the view plays as a film. An automatic director crops the
320x180 picture into shots, with focus, a film grade, letterbox bars, a caption and subtitles. Every other AFK cast goes
under the water before the bite.

**Architecture:**
- **The director.** `FishingFilm` is a pure C# director. Each frame it turns the view's state into a take: a crop,
  a focus line, and whether the shot is under water.
- **The underwater sequence.** `Underwater` is a pure C# timeline of the fish's moves.
- **The picture.** `FishingScene` (CPU, 320x180) draws the underwater picture and the grade, plus a blurred copy.
- **The UI.** `FilmLayers` (uGUI) shows two crop "rigs" for the focus and the dissolve, the vignette, the grain, the
  bars and the text.
- **The wiring.** `FishingView` connects them and runs the underwater schedule.

**Tech Stack:** Unity 6.6 (6000.6.6f1), C#, uGUI (`RawImage.uvRect`, `RectMask2D.softness`, `CanvasGroup`), the
Unity Test Framework (PlayMode assembly `Shop.Tests`), and ArtSource JS exported by `python3 ArtSource/export.py fishing`.

**Spec:** `docs/superpowers/specs/2026-12-04-afk-cinematic-design.md` (approved 2026-12-04). Mocks:
`docs/superpowers/specs/2026-12-04-afk-cinematic-mock.html` and `docs/superpowers/specs/2026-12-04-underwater-shot-mock.html`.

## Global Constraints

- **Awake play is unchanged.** With the film off, the picture draws exactly as today. `uvRect` stays
  `(0, 1, 1, -1)`, there is no soft layer or second rig, and the keys card shows as now.
- **Fishing state.** Fishing never calls `MovePhase`, never marks a flag and never saves a checkpoint. The film is
  view-only state.
- **Ramps.** The film comes in over 1 s and goes out over 0.35 s. Zoom is never over 2. The crop is always inside
  0..320 x 0..180.
- **Shot rhythm.**
  - The waiting shots hold 5 s and dissolve over 0.75 s, after 2 s of wide.
  - The order is Satria asleep, Arlo, Sky, Reflection, Float. It carries on across casts. Arlo is skipped without him,
    and Sky is skipped without a sun or moon.
  - The bite and the catch beats are hard cuts.
- **Handheld drift.** `x += sin(c·0.31)·1.1 + sin(c·0.83)·0.4`, `y += sin(c·0.47)·0.7`, where `c` is the film's own
  clock.
- **Grade.**
  - Contrast is `1 + 0.08·film` and saturation is `1 + 0.12·film`.
  - The film glow is screened at `0.22·film`, slightly brightened.
  - The vignette is `#140a1e`, up to 0.5 alpha at the edges.
  - The grain is about 0.1 alpha, four 160x90 seeded textures cycled at 12 fps.
- **Bars and text.**
  - The letterbox is `#0b0a0d`, 23 art px top and bottom at full strength.
  - The caption is cream `#fffaf0`, the subtitle warm cream `#f1dcbc`, with the ink shadow `Look` uses.
- **Focus band.** The band is ±10·zoom art px around the focus line. Its softness is 26·zoom art px. Both are converted
  to canvas px.
- **Underwater timeline.**
  - Approach 2.6 s, circle 1.0 s, nibble 0.9 s ×2, strike 1.7 s. The total is 7.1 s, and it starts 5.4 s before the
    bite.
  - The strike: lunge `s < 0.18`. Hooked run `0.18–0.7` at (−46, +22) px with a shake of ±0.26 rad at 14 Hz.
    Pull-up `0.7–1.7` toward (FX−14, S+20) at −0.75 ±0.3 rad at 10 Hz.
  - Positions: surface `S = 40`, bait `(214, 110)`, float x `FX = 214`, deck end `176`.
  - The fish turns in 15° steps.
- **Underwater casts.** The first full AFK cast of each film goes under water, then every other one. A cast starts
  under water only if Satria is dozing at the start of Waiting. Its wait is rolled from 8–14 s instead of 4–14 s.
- **Art.** All art is made in code. Blur, grade, vignette and grain are allowed only inside the film (the `ART.md`
  exception in `GAME-CONTEXT.md`).
- **Text and docs.**
  - Text goes through `Lang`: "Arlo's Jetty", the light word, and "Night {0}".
  - Code, comments and commits are in English. Commits are conventional and end with
    `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.
  - `git add` named files only.
  - Each task's devlog is in Bahasa Indonesia in `docs/devlog/`, starting at 100.
- **Tests and the editor.**
  - Never edit project files while a Unity test job runs.
  - If the editor is closed, run tests in batch mode from `game/`:
    `/Applications/Unity/Hub/Editor/6000.6.6f1/Unity.app/Contents/MacOS/Unity -batchmode -projectPath . -runTests -testPlatform PlayMode -testFilter "<names>" -testResults <xml> -logFile <log>`.
  - `TheSceneFillsTheScreenUnderItsKeys` fails in batch mode only (a 640x480 screen). That failure is known and
    pre-existing.

## Review Focus

1. **A window resized while the film runs.** The bars, the band and both rigs re-fit to the new area, as the picture
   does today. Test in Task 6.
2. **Reopening the view after a film.** A new fishing session starts with no bars, a full `uvRect` and the keys card.
   Test in Task 6.
3. **Waking in the middle of a dissolve.** The outgoing rig is gone once the film has ramped out, and no half-faded
   crop stays on screen. Test in Task 6.
4. **The bite arriving during a dissolve.** The hard cut cancels the dissolve: `Was` is null on the bite's first frame.
   Test in Task 2.
5. **Rain.** With no sun or moon, the sky shot is skipped. The underwater picture has a palette for rain and for rain
   at night. Tests in Tasks 2 and 3.

---

### Task 1: The underwater timeline

**Files:**
- Create: `game/Assets/Scripts/Fishing/Underwater.cs`
- Test: `game/Assets/Tests/PlayMode/UnderwaterTest.cs`

**Interfaces:**
- Produces:
  - `public static class Underwater` with constants:
    - `Approach = 2.6f`, `Circle = 1f`, `Nibble = .9f`, `Strike = 1.7f`;
    - `Length = 7.1f`, `Lead = 5.4f` (seconds before the bite that the sequence starts);
    - `Surface = 40`, `FloatX = 214`, `Deck = 176`;
    - `static readonly Vector2Int Hook = new(214, 110)`.
  - `public static float[] Nibbles(float start)`: the two twitch times, `start + Approach + Circle + .16f` and that
    plus `Nibble`.
  - `public readonly struct Swim { public readonly Vector2 Centre; public readonly int Face; public readonly float Angle; public readonly int Fps; public readonly int Bob; public readonly bool Hooked; }`.
    `Face` is 1 when facing right. `Angle` is in radians, y down, a multiple of π/12.
  - `public static Swim Fish(float t, Vector2 mouth)`. `t` is seconds into the sequence. `mouth` is the mouth's offset
    from the sprite's centre when facing right.
  - `public static Vector2Int Mouth(in Swim s, Vector2 mouth)`: the mouth in picture px, turned with the fish.

- [ ] **Step 1: Write the failing tests** in `UnderwaterTest` (plain `[Test]`s, `mouth = new Vector2(18, 1)` as in the
  mock):
  - `TheFishSwimsInFromTheLeft`: `Fish(0).Centre.x == -30` and `Fish(Approach).Centre.x > 100`.
  - `ItNibblesAtTheBait`: at both `Nibbles(0)` times, `Vector2.Distance(Mouth(Fish(t, mouth), mouth), Hook) <= 8`.
  - `ItIsHookedOnlyAfterTheLunge`: `!Fish(Lead + .17f).Hooked` and `Fish(Lead + .19f).Hooked`.
  - `ItTurnsInWholeSteps`: for t from 0 to `Length` in steps of 0.01, `Mathf.Abs(a / (Mathf.PI / 12) - Mathf.Round(a / (Mathf.PI / 12))) < 1e-4`.
  - `ItEndsPulledUpUnderTheFloat`: `Vector2.Distance(Fish(Length - .001f).Centre, new Vector2(FloatX - 14, Surface + 20)) < 3`.
  - `ItStaysUnderTheSurface`: for every t, `Fish(t).Centre.y > Surface`.
- [ ] **Step 2: Run** `-testFilter Shop.Tests.UnderwaterTest`. Expected: a compile failure, because `Underwater` does
  not exist yet.
- [ ] **Step 3: Implement `Underwater`.** Port the mock's `action()` (`under-shell.html`, beats `BEATS[0..4]`), with
  this one fix:
  - The mock's `wait` centre is `HOOK - (7 + mouth.x, mouth.y)`.
  - The circle eases in with smoothstep, and the nibble is `sin(k/.35·π)` for `k < .35`.
  - The pull-up eases with `k²`.
  - The mock treats `Hooked` as true from `s > .18` and reports the ±0.26 / ±0.3 shake already snapped. Here `Angle`
    is snapped to π/12 inside `Fish`.
- [ ] **Step 4: Run** the same filter. Expected: 6/6 pass.
- [ ] **Step 5: Commit** with the message `feat(fishing): the underwater timeline of a fish coming to the bait`.

### Task 2: The director

**Files:**
- Create: `game/Assets/Scripts/Fishing/FishingFilm.cs`
- Test: `game/Assets/Tests/PlayMode/FishingFilmTest.cs`

**Interfaces:**
- Consumes: `Underwater.Fish`, `Underwater.Hook` (Task 1), `FishingView.Beat`, `FishingScene.CourierX`,
  `FishingScene.Feet` and `FishingScene.Entry`.
- Produces:
  - `public struct Cue { public FishingView.Beat Beat; public float Tau; public bool Arlo; public Vector2Int Land; public string Light; public Vector2Int? Sun, Moon; public float? Below; public Vector2 Mouth; }`.
    `Below` is seconds into the underwater sequence, or null.
  - `public readonly struct Take { public readonly Vector2 Centre; public readonly float Zoom, Focus; public readonly bool Below; public Rect Crop { get; } }`.
    `Crop` is in art px, top row first, with size `(320/Zoom, 180/Zoom)`, clamped inside the picture.
  - `public sealed class FishingFilm` with:
    - constants `In = 1`, `Out = .35f`, `Hold = 5`, `Fade = .75f`, `WideFirst = 2`, `MaxZoom = 2`, `Bar = 23`,
      `CaptionSeconds = 5`;
    - properties `float Amount`, `float Clock` (seconds since this film began), `Take Now`, `Take? Was`
      (the outgoing take), `float WasAlpha` (1→0 over the dissolve) and `string ShotName` (for tests and the devlog);
    - `void Step(float dt, bool dozing, in Cue cue)`;
    - `bool TakeBelow()`: called at the start of a cast's Waiting while dozing. It returns true for the 1st, 3rd, 5th…
      call since this film began.

The director's own rules:
- `Now` blends with `Amount` from the wide full picture `(160, 90, 1)` to the shot. With the film off it is exactly
  the full picture.
- Each shot eases with smoothstep over its own length: the 5 s hold, or its beat.
- On the frame dozing becomes false, `Now.Below` is false. Waking under water is a cut.
- Shot values come from the spec's table.
  - Sky at dusk is `(250, 74) → (250, 56)`, focus 62. Sky at night is `(246, 52) → (246, 34)`, focus 22.
  - Otherwise Sky goes `(body.x - 10, body.y + 18) → (body.x - 10, body.y)`, with the focus on `body.y`.
- Under water:
  - Before `Approach`, the shot is wide, `(170, 92)` at zoom 1→1.05.
  - After that it is close: zoom 2, centre `(200, 96)`. Once the fish is hooked, the centre leans toward the fish:
    70% of the way, eased in over 0.4 s.
  - The focus is on `Hook.y`.

- [ ] **Step 1: Write the failing tests** (plain `[Test]`s that step a `FishingFilm` with `dt = 1/60f` through scripted
  cues):
  - `TheCropStaysInsideAndNeverPastTwoX`: for each light in `{"morning","midday","dusk","night","rain","rain_night"}`,
    step 200 s of Waiting/Bite/Landing/Card/Releasing cycles while dozing. On every frame:
    - `Now.Zoom <= 2`;
    - `Now.Crop.xMin >= 0`, `Now.Crop.yMin >= 0`, `Now.Crop.xMax <= 320` and `Now.Crop.yMax <= 180`.
  - `AwakeTheTakeIsTheWholePicture`: when it is never dozing, after any steps `Now.Crop == new Rect(0, 0, 320, 180)`
    and `Amount == 0`.
  - `TheFilmComesInOverASecondAndGoesInAThird`:
    - dozing, `Amount` is about 0.5 at 0.5 s and 1 at 1 s;
    - then awake, `Amount` is 0 by 0.35 s.
  - `ArloIsSkippedWithoutHim`: through 60 s of Waiting with `Arlo = false`, `ShotName` is never `"arlo"`. With
    `Arlo = true` it is `"arlo"` at some point.
  - `NoSkyInTheRain`: with `Light = "rain"`, `Sun = Moon = null`, `ShotName` is never `"sky"`.
  - `TheOrderCarriesOnAcrossCasts` (with Arlo): two casts of Waiting, each 6.9 s long (2 s wide plus most of one
    hold), with a Bite between them. The first cast's hold is `"sleep"`. The second cast's first hold is `"arlo"`, not
    `"sleep"`. A shot counts as shown once its hold has started.
  - `OnlyWaitingShotsDissolve` (Review Focus 4): start the Bite beat 0.2 s into a dissolve. On the bite's first frame
    `Was == null`, and `ShotName == "bite"`.
  - `WakingUnderWaterCuts`: dozing with `Below = 3`, `Now.Below` is true. On the first awake frame, `Now.Below` is
    false.
  - `EveryOtherCastGoesUnderWater`: in one film, `TakeBelow()` returns true, false, true. After waking and dozing
    again, the first call returns true.
- [ ] **Step 2: Run** `-testFilter Shop.Tests.FishingFilmTest`. Expected: a compile failure.
- [ ] **Step 3: Implement `FishingFilm`, `Cue` and `Take`** in `FishingFilm.cs`, keeping to the rules above and the
  Global Constraints.
- [ ] **Step 4: Run** the same filter. Expected: 9/9 pass.
- [ ] **Step 5: Commit** with the message `feat(fishing): a director that cuts the dozing jetty into shots`.

### Task 3: Underwater palettes for the six lights

**Files:**
- Modify: `game/ArtSource/fishing-view.js:44-95`, adding an `under` block to each `LIGHT` entry.
- Modify: `game/Assets/Scripts/Fishing/FishLight.cs`, reading it.
- Regenerate: `game/Assets/Resources/Art/fish/view.json` with `python3 ArtSource/export.py fishing` (from `game/`).
- Test: `game/Assets/Tests/PlayMode/FishingTest.cs`, adding a test next to the existing six-light test at about
  line 310.

**Interfaces:**
- Produces:
  - `FishLight.Under` (`public UnderLight Under`).
  - `public sealed class UnderLight { public Color32[] Deep, Sand, Weed, Wood, Wet; public Color32 Shell, Glint; public int[][] Rays; }`,
    with these sizes:
    - `Deep` has 5 colours;
    - `Sand` has 4;
    - `Weed`, `Wood` and `Wet` have 3 each;
    - each entry in `Rays` is `[x, width, length]`.

The under block's contents:
- Dusk and night take the mock's `PAL` values exactly (`under-shell.html` lines 73–88). The sky band above the surface
  reuses the light's last four `sky` colours, and the underside uses `hi`. Neither is stored again.
- Morning, midday, rain and rain at night are new. Draw them in the same structure:
  - `deep` steps down from the light's `sea[1..]`;
  - sand, weed and wood are hue-shifted toward the water;
  - everything follows `ART.md` rules 3 and 4 (bright, no near-black, at most about 12 new colours a light);
  - rays: 4 by day, 2 by night, and 1 in the rain.

- [ ] **Step 1: Write the failing test** `EachLightHasItsUnderwater`:
  - for every `FishLight.All` value, `Under` is not null;
  - the counts are `Deep.Length == 5`, `Sand.Length == 4` and `Weed.Length == 3`, and `Rays.Length >= 1`;
  - `All["dusk"].Under.Deep[0] == Art.Color("#8aa2f0")` and `All["night"].Under.Deep[4] == Art.Color("#262f66")`.
- [ ] **Step 2: Run** `-testFilter Shop.Tests.FishingTest.EachLightHasItsUnderwater`. Expected: a compile failure on
  `Under`.
- [ ] **Step 3: Add the `under` blocks** to `fishing-view.js`. Run `python3 ArtSource/export.py fishing`. Read
  `under` in `FishLight.Read`.
- [ ] **Step 4: Run** the same filter. Expected: PASS. Confirm with `git diff --stat` that `view.json` gained only
  `under` keys.
- [ ] **Step 5: Commit** `fishing-view.js`, `view.json`, `FishLight.cs` and the test, with the message
  `feat(fishing): an underwater palette for each light`.

### Task 4: The underwater picture

**Files:**
- Modify: `game/Assets/Scripts/Fishing/FishingScene.cs`:
  - line 7 (`Shot`): add `public float? Below;` and clear it in `Clear()`;
  - line 169 (`Draw`): when `s.Below` is set, draw the underwater picture instead of the surface layers. The marks,
    the bloom, the panel, the bar and the wave paths stay as they are;
  - make the class `partial`.
- Create: `game/Assets/Scripts/Fishing/FishingScene.Under.cs` with `partial class FishingScene` and
  `void Underwater(Shot s, FishLight L, float below, float t)`.
- Test: `game/Assets/Tests/PlayMode/LivingFishTest.cs`, which already draws `FishingScene` frames.

**Interfaces:**
- Consumes: `Underwater` (Task 1), `FishLight.Under` (Task 3), and the scene's own `Sprite(Shot, frame)`, `Pixels`,
  `Blit` and `screen.Turned(...)`.
- Produces: `Shot.Below` (seconds into the underwater sequence, or null).

What the picture shows (the spec's list, in the mock's draw order, at 320x180 in whole pixels):
- the sky band above `Surface` and the `hi` underside with its glints;
- the deck at y 27–36, with plank ends every 9 px and an ink outline, and the lantern on post x 168 when `L.Lamp`;
- the posts at x 52, 108 and 164, with barnacles, mussels and a caustic dash;
- the deck's shadow on the water;
- the depth bands at `[43, 62, 84, 106, 128]`;
- the ridge and the school of 7 fish;
- the rays, swaying ±1 px;
- the seabed `146 + round(sin(x·.05)·3 + sin(x·.13+1)·2)`, with pebbles, rocks at (134, 141) and (268, 145),
  and weed;
- motes and bubbles;
- the float, the line, and the bait or the taut line to the mouth;
- the fish via `screen.Turned` at `Underwater.Fish(...).Angle`, mirrored for `Face`;
- the hook's glint;
- the plankton when `L.Glow`.

The fish's `mouth` offset is the head end of its sprite: the edge given by the sprite's `left` flag, at half its height.

- [ ] **Step 1: Write the failing tests** in `LivingFishTest`:
  - `UnderTheWaterTheSurfaceIsGone`: draw one frame with `Below = null` and one with `Below = 3` (same light, dusk).
    - At least 60% of the pixels in rows 50–170 differ.
    - In the `Below` frame, the pixel at (5, 100) is one of `L.Under.Deep`.
  - `TheFishIsWhereTheTimelineSaysUnderWater`: with `Below = Underwater.Lead + .4f` and fish `"belanak"`, at least 20
    non-water pixels lie within 14 px of `Underwater.Fish(...).Centre`.
- [ ] **Step 2: Run** `-testFilter Shop.Tests.LivingFishTest`. Expected: FAIL (no `Shot.Below`).
- [ ] **Step 3: Implement** `FishingScene.Under.cs` and the switch in `Draw`.
- [ ] **Step 4: Run** the same filter. Expected: all pass.
- [ ] **Step 5: Make stills for approval.** Use a temporary test, never committed, in the style of the capture tests in
  the devlogs. Save one PNG per light at `Below = 4.7f` (the second nibble) and one at `Lead + .5f` (the pull-up) into
  the scratchpad, and flip them vertically with ffmpeg `vflip`. Show the six lights side by side to Praffi. **Wait for
  their approval of the four new palettes before Task 7 is merged.** Delete the temporary test and its `.meta`.
- [ ] **Step 6: Commit** with the message `feat(fishing): the jetty seen from under the water`.

### Task 5: The grade and the soft copy

**Files:**
- Modify: `game/Assets/Scripts/Fishing/FishingScene.cs`:
  - the `Draw` signature (line 169) becomes
    `public void Draw(Shot s, FishLight light, string rod, string floatId, float dt, float film = 0, float soft = 0)`;
  - add a `Grade(float film)` call after `Bloom(light)`;
  - add a new `public readonly Texture2D Soft` (320x180 RGBA32, `FilterMode.Bilinear`, clamp), filled only when
    `film > 0`.
- Test: `game/Assets/Tests/PlayMode/LivingFishTest.cs`.

**Interfaces:**
- Produces:
  - `FishingScene.Soft`;
  - the `Draw(..., float film, float soft)` overload. `soft` is the blur radius in art px; 0 leaves `Soft`
    untouched.

The grade:
- The film glow is the whole frame averaged into the existing quarter-size `bloom` buffers with no threshold, blurred
  with the same passes, multiplied by 1.1, and screened at `0.22·film`.
- Contrast and saturation are per pixel, about mid-grey, by the constants above.
- `Soft` is a separable box blur of radius `soft`, rounded up to whole px and at least 1, over the finished screen.
- The work must allocate nothing per frame, which means reusing buffers.

- [ ] **Step 1: Write the failing tests:**
  - `TheSoftCopyLeavesThePictureAlone`: two scenes at the same clock. A frame drawn with `Draw(..., 0, 0)` and one
    drawn with `Draw(..., 0, 2)` have identical `Texture` pixels. Making `Soft` never touches the picture, and the
    grade at 0 is a no-op. This guards the awake picture; it fails if the blur is applied in place.
  - `TheFilmGradeSaturates`: the mean HSV saturation of the frame with `film = 1` is greater than with `film = 0`, at
    dusk.
  - `TheSoftCopyIsSofter`: after `Draw(..., 1, 2)`, `Soft` is 320x180, uses bilinear filtering, and its summed
    horizontal neighbour differences are below 70% of `Texture`'s.
- [ ] **Step 2: Run** `-testFilter Shop.Tests.LivingFishTest`. Expected: a compile failure on the new parameters.
- [ ] **Step 3: Implement** `Grade` and the `Soft` blur.
- [ ] **Step 4: Run** the same filter. Expected: all pass. Then add a temporary `Stopwatch` log around 300 frames of
  `Draw(..., 1, 2)` against `Draw(..., 0, 0)`. Record the extra milliseconds per frame in the devlog (target under
  2 ms in the editor), and remove the log.
- [ ] **Step 5: Commit** with the message `feat(fishing): a film grade and a soft copy of the jetty's frame`.

### Task 6: The film on screen

**Files:**
- Create: `game/Assets/Scripts/UI/FilmLayers.cs`.
- Modify: `game/Assets/Scripts/UI/FishingView.cs`:
  - `Create` (line 101): build the `FilmLayers` over `picture` and keep `picture` named `"scene"`;
  - `Update` (line 422): step the film, pass `film.Amount` and the soft radius to `scene.Draw`, and call
    `layers.Show`;
  - `Fit` (line 587): call `layers.Fit(area, scale)`;
  - `ShowCatch` (line 612): while filming, send the line to the subtitle instead of `rise`;
  - `Say`: while filming, send Arlo's line to the subtitle instead of the bubble;
  - `Hints`: hide while `film.Amount > 0`.
- Test: `game/Assets/Tests/PlayMode/FishingTest.cs`.

**Interfaces:**
- Consumes: `FishingFilm`, `Cue` and `Take` (Task 2), plus `FishingScene.Soft` and `Draw(..., film, soft)` (Task 5).
- Produces:
  - `public sealed class FilmLayers` with:
    - `static FilmLayers Create(Transform parent, RawImage picture, Texture sharp, Texture soft)`;
    - `void Fit(Rect area, int scale)`;
    - `void Show(FishingFilm film, string caption, string subtitle)`;
    - `void Hide()`.
  - The UI nodes are named `"film"`, `"soft"`, `"band"`, `"rig out"`, `"vignette"`, `"grain"`, `"bar top"`,
    `"bar foot"`, `"caption"` and `"subtitle"`.
  - `public FishingFilm Film` on `FishingView`, read-only, for tests.

How the layers work:
- `uvRect = new Rect(c.x/320, 1 - c.y/180, c.width/320, -c.height/180)` for `c = take.Crop`.
- The band in canvas px, as in the mock: its centre is `area.y + (focus - crop.y) / crop.height · area.height`.
  Its half-height is `10·zoom·scale`, and `RectMask2D.softness = new Vector2Int(0, round(26·zoom·scale))`, which grows
  the band by the softness on each side. The sharp image inside it keeps the full area's rect, so it lines up with the
  soft one.
- `"rig out"` repeats the soft image and the band for `film.Was`, in a `CanvasGroup` whose alpha is `film.WasAlpha`.
- The vignette and grain textures are made once in code. The grain is seeded with `new System.Random(12)`.
- The caption is `Lang.T("Arlo's Jetty")` over the light word and `Lang.F("Night {0}", Game.Chapter)` during chapters
  1–7, and the light word alone otherwise. It fades in and out over the film's first 5 s.
- The subtitle fades in over 4 frames at 12 fps and out over 6, as in the mock.
- `Lang` entries for the new strings go in the project's Indonesian table next to the existing fishing strings:
  "Dermaga Arlo", "Malam ke-{0}", and the light words "pagi", "siang", "senja", "malam" and "hujan".

- [ ] **Step 1: Write the failing tests** in `FishingTest`. Each one is seeded through `Run`. Each lets Satria doze
  under `Main.Auto`, then sets `Main.Auto = false` and `Time.captureDeltaTime = 1/60f`:
  - `DozingRollsTheFilm`: within 1.5 s of `Dozing`, `"bar top"` and `"bar foot"` are active with a height of
    `23·scale`, `"caption"` shows "Arlo's Jetty", and `"hints"` is inactive.
  - `AKeyGivesTheScreenBack`: once the film is full, press Q.
    - Within 0.4 s, both bars have height 0 or are inactive, and the `"scene"` `uvRect` equals `new Rect(0, 1, 1, -1)`.
    - `"hints"` is active again.
    - `State` is not `Casting`: the press did nothing else.
  - `AwakeThereIsNoFilm`: through a whole awake cast with `NextBite = "belanak"`, a bite answered and the fish reeled,
    `"bar top"` is never active and `uvRect` is always `(0, 1, 1, -1)`.
  - `TheCatchIsASubtitleInTheFilm`: while dozing, at `Beat.Card`, `"subtitle"` text starts with `"+ "` and `"rise"` is
    inactive.
  - `AResizedWindowFitsTheFilm` (Review Focus 1): while the film is full, `Fit(Main.Size + new Vector2(160, 0))`, then
    let `Update` re-fit. `"bar top"` spans the scene's width, at the scene's top edge.
  - `ANewSessionStartsWithoutTheFilm` (Review Focus 2): doze, press Esc twice (wake, then leave), and open the view
    again. On its first frame the bars are inactive and `uvRect` is `(0, 1, 1, -1)`.
  - `WakingMidDissolveLeavesNoGhost` (Review Focus 3): press a key 0.3 s into a dissolve (`film.Was != null`). After
    0.4 s, `"rig out"` is inactive.
- [ ] **Step 2: Run** these tests by name. Expected: FAIL (nodes not found).
- [ ] **Step 3: Implement `FilmLayers` and the `FishingView` wiring.**
- [ ] **Step 4: Run** the new tests and the whole `FishingTest`, `BookTest` and `LivingFishTest`. Expected: all pass
  (in batch mode, apart from the known 16:9 test).
- [ ] **Step 5: Capture the film.** Use a temporary capture test, as in Task 4, at dusk and at night, 12 fps for 20 s.
  Encode with ffmpeg (VP9, yuv444p, crf 20, `vflip`). Compare it frame for frame with the round 2 mock in the browser.
  Tune the blur radius per zoom, the glow and the grain alpha until they match. Delete the temporary test.
- [ ] **Step 6: Commit** with the message `feat(fishing): Satria's dozing plays as a film`.

### Task 7: The underwater cast

**Files:**
- Modify: `game/Assets/Scripts/UI/FishingView.cs`, in `Cast()` (lines 199–315), `Pose()` and `Update()`.
- Test: `game/Assets/Tests/PlayMode/FishingTest.cs`.

**Interfaces:**
- Consumes: `FishingFilm.TakeBelow()`, the `Cue.Below` and `Cue.Mouth` fields (Task 2), `Underwater` (Task 1) and
  `Shot.Below` (Task 4).
- Produces:
  - `public float? Below` on `FishingView`: seconds into the underwater sequence, or null;
  - `public string Biting => shot.Fish`.

The schedule:
- **At the start of Waiting,** if `dozing && film.TakeBelow()`:
  - roll `wait` from (8, 14);
  - set `belowFrom = wait - Underwater.Lead`;
  - roll the fish now (`FishTable.Bite(..., afk: true, rng)` then `Roll`, into `shot.Fish/Size/Morph` and locals);
  - set `twitches = Underwater.Nibbles(belowFrom)`.
- **Each Waiting frame:** `Below = tau >= belowFrom ? tau - belowFrom : null`.
- **During the Bite,** if the cast is still under water, `Below = Underwater.Lead + tau`. The dozing answer waits
  `Underwater.Strike` instead of `AfkAnswer`, and the window is `Mathf.Max(BiteSeconds, Underwater.Strike)`.
- **Landing** clears `Below`.
- **Woken before the strike** (on the waking frame, Waiting, `Below` set or pending):
  - drop the early fish;
  - set `Below` to null and `belowFrom` to null;
  - roll at the bite as today.
- **Woken during the strike** (Bite, `Below` set): the bite counts as answered. With `dozing` now false, the existing
  `Fight(fish)` path runs with the same fish.
- **Surface casts** keep today's order of dice exactly.

- [ ] **Step 1: Write the failing tests.** Each one is seeded through `Run`. Each lets Satria doze under `Main.Auto`,
  then sets `Main.Auto = false` and `Time.captureDeltaTime = 1/60f`:
  - `TheFirstDozingCastGoesUnderWater`:
    - wait for a Waiting that starts while dozing;
    - before `State == Bite`, `Below != null` at some point;
    - record `Biting` while `Below != null`;
    - on `Beat.Landing`, `Below == null`;
    - the catch that lands is that species (`Catches.Get(id) != null`), and it is never lost (no `Beat.Ready` with
      `lost` between Bite and Card).
  - `WakingBeforeTheStrikeComesUp`: press Q when `Below` is between 1 and 3. On the next frame, `Below == null`. The
    next Bite then waits for Space (`State` is still `Bite` 0.5 s in without a press).
  - `WakingInTheStrikeReelsThatFish`: press Q when `State == Bite && Below != null`. Then `State` reaches `Fighting`,
    and `Biting` is the same species as before the press.
  - The existing `AfkLandsOnlyCommons` passes unchanged.
- [ ] **Step 2: Run** these tests by name. Expected: FAIL (`Below` does not exist).
- [ ] **Step 3: Implement the schedule** in `Cast()`, `Pose()` (`s.Below = Below`) and the cue.
- [ ] **Step 4: Run** the full PlayMode suite in batch mode. Expected: every test passes except the known
  `TheSceneFillsTheScreenUnderItsKeys`.
- [ ] **Step 5: Capture** one underwater AFK cast at dusk and one at night, as in Task 6. Compare them with the
  underwater mock.
- [ ] **Step 6: Commit** with the message `feat(fishing): every other dozing cast goes under the water before the bite`.

### Task 8: Devlog and hand-off

**Files:**
- Create: `docs/devlog/100-film-afk.md` (Bahasa Indonesia, in the format of devlog 98: Tujuan, Yang dikerjakan,
  Cara dicek).

- [ ] **Step 1: Write devlog 100.** It records:
  - what each task built;
  - the frame-time measurement;
  - the captures compared with the mocks;
  - Praffi's approval of the underwater stills;
  - test results with counts, naming the known batch-mode failure.
- [ ] **Step 2: Commit** with the message `docs(devlog): the AFK film`.
- [ ] **Step 3: Open the PR** with the `pr` skill. Attach the dusk and night film captures and the underwater stills.
  Praffi has said not to run a review loop before PRs for this work.
