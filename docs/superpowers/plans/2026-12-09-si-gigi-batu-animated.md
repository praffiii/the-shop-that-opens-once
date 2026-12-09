# Si Gigi Batu, animated: Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Si Gigi Batu and the people on the jetty move through every beat as they do in mock v6, on the met path,
the away path and the missed bite.

**Architecture:**
- The painted parts are exported as strips from `game/ArtSource/si-gigi-batu.js` and `chars.js`.
- A new pure timeline, `GigiBeats`, ports the mock's `castPoses` and `castTargets` and its timings.
- A new partial, `FishingScene.Gigi.cs`, ports the mock's computed motion: the shadow field, the fin clip, the rise
  path, collar, wake, tail, bursts and the eye cut. Each is a pure function of the beat's time.
- `FishingView` only feeds the beat, its time, the swim phase and the lunge into the `Shot`.

**Tech Stack:** Unity 6.6 (C#, NUnit PlayMode tests). The JS exporters run through `ArtSource/export.py` (headless
Chrome).

**Spec:** `docs/superpowers/specs/2026-12-05-si-gigi-batu-animated-design.md`. The mock it follows is
`docs/superpowers/specs/2026-12-05-si-gigi-batu-animated-mock-v6.html`. Its sources are copied into the repo in
Task 1: `art.js`, `cast-new.js` and `mock.src.html` in `docs/superpowers/specs/2026-12-05-si-gigi-batu-animated-art/`.

## Global Constraints

- **The mock wins.** Where the spec and the mock disagree, the mock wins, except where the spec says otherwise:
  - Arlo's lines stay in his bubble;
  - the card waits for a press;
  - the line never snaps;
  - the coil plays after the win;
  - a missed bite plays the slack version.
- **Art.** Every image is drawn in `game/ArtSource/` and exported with `python3 ArtSource/export.py <part>`, run from
  `game/`. Never AI-generated. Never painted from scratch in C#: C# only clips, moves, dithers and composes strips and
  particles, as the mock does.
- **No dark palette** (`ART.md`). Neon's colours are kept as `art.js` has them.
- **Met timings, in seconds from the coil's end:** burst 0.48, up 2.05, eyeIn 3.45, eyeOut 6.05, brace 6.25, snap
  6.45, snapEnd 6.69, sinkFrom 7.18, sinkTo 8.38, tailFrom 8.20, tailTop 9.15, tailDown 9.55, tailEnd 10.22, fadeEnd
  11.25, card 11.35.
  - The coil is 0.8 s, so `GigiMet` = 12.15.
  - The fin is 6 s and the breath 3 s, as now.
- **The line never snaps.** On the away path it jerks and goes slack, with Father's hook still on it.
- **Existing poses.** Every existing pose in `chars.png` exports pixel-identical. Raja Muara's and ★ fish beats keep
  `shocked` and their current `React`.
- **Commits.** Conventional, present-tense titles. Each ends with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.
- **Never stage:**
  - `docs/*.pdf`;
  - devlogs 89–91;
  - `docs/superpowers/specs/2026-12-03-fishing-25d-mock.html`;
  - the mock HTML files v1–v5;
  - `game/Assets/Tests/PlayMode/MuaraStillsTest.cs`, `MuaraSceneTest.cs` and their `.meta` files;
  - `.superpowers/` and `.playwright-mcp/`.
- **After any sound export,** run `git checkout game/Assets/Resources/Art/sound`, then `git add` only the new clip and
  its `.meta`.
- **After every test run:**
  `git checkout game/ProjectSettings/ProjectSettings.asset; rm -rf game/Assets/InitTestScene*`.
  - Never edit Unity files while a test run is going.
  - Before a full-suite run, move the two temp tests (`MuaraStillsTest.cs` and `MuaraSceneTest.cs`, with their
    `.meta` files) into the scratchpad's `temp-tests/` folder, and move them back afterwards.
- **Test command.** From `game/`:

  ```
  /Applications/Unity/Hub/Editor/6000.6.6f1/Unity.app/Contents/MacOS/Unity -batchmode -projectPath . -runTests -testPlatform PlayMode -testFilter "<filter>" -testResults <scratch>/<name>.xml -logFile <scratch>/<name>.log
  ```

  The scratchpad's `ut.sh <name> "<filter>"` wraps this and prints the pass and fail counts. A compile error leaves
  no XML; grep the log for `error CS`.

## Review Focus

1. **A fight of any length, won or lost at any moment.** The swim phase must stay continuous: no jump in the shadow's
   wave at the bite, the fight, the coil or the Lepas. Pinned by `TheSwimNeverJumps` (Task 2).
2. **Arlo absent.** Every beat must play with no Arlo drawn and no `ArloX` set. Pinned by
   `WithoutArloOnlySatriaPlays` (Task 2).
3. **Leaving the view mid-sequence,** whether during the breath, the rise or the card. No Gigi state may leak into the
   next cast, and the hook stays on the line. The existing `LeavingTheHeldBreathPutsTheStormBack` stays green, and
   `Shot.Clear` resets every new field (pinned by `ClearForgetsHim`, Task 3).
4. **The shadow under the jetty.** Rows above y = 108 and the end post at (194, 125) are never darkened, in any beat.
   Pinned by `TheShadowStaysInTheSea` and `TheJettyStandsInFrontOfHim` (Task 3).
5. **Frame time.** The per-pixel shadow field and fin clip run every frame on the CPU. They must stay within the
   current frame. Pinned by `HeDrawsWithinTheFrameBudget` (Task 3).

---

### Task 1: The new poses and the reference

**Files:**
- Create: `docs/superpowers/specs/2026-12-05-si-gigi-batu-animated-art/`, holding:
  - from the scratchpad's `mock-neon/`: `art.js`, `cast-new.js`, `mock.src.html`, `build.py` (with its paths made
    relative to the folder), `font.css` and the backdrops it inlines (`bg-*-nocast.png`, `props-nocast.png`,
    `float_merahputih.png`, `hook_small.png`, `gigi_tooth.png`);
  - `docs/superpowers/specs/2026-12-05-si-gigi-batu-animated-mock-v6.html`.
- Modify: `game/ArtSource/chars.js`:
  - `POSES` and `FPS` (around line 616);
  - `HAS`;
  - `rig()`, `arm()`, `antenna()` (around line 1085), `EYE` and `render()`.
- Regenerate: `game/Assets/Resources/Art/chars/` (`python3 ArtSource/export.py cast`).
- Test: `game/Assets/Tests/PlayMode/SiGigiBatuTest.cs`.

**Interfaces:**
- Produces these poses in `chars.json`:

  | Character | Pose | Frames | fps |
  |-----------|------|--------|-----|
  | `courier` | `knocked` | 2 | 2 |
  | `courier` | `rise` | 2 | 3 |
  | `courier` | `shield` | 2 | 4 |
  | `arlo` | `startled` | 2 | 5 |
  | `arlo` | `shield` | 2 | 4 |

  Each has the `hand` points in `cast-new.js`. Later tasks name them by these strings.

- [ ] **Step 1: Copy the reference into the repo,** and commit it with
  `docs(postgame): the approved animated mock and its sources`. Check that `python3 build.py out.html` in the folder
  rebuilds a page that opens (then delete `out.html`).
- [ ] **Step 2: Write the failing test** `TheCastHasItsNewPoses` in `SiGigiBatuTest`. It reads
  `Art.Json("chars/chars")`, then:
  - asserts each pose in the table above, with `frames` and `fps` as given, and a `hand` array;
  - asserts `arlo.poses.shocked` still exists.
- [ ] **Step 3: Run it.** Filter `Shop.Tests.SiGigiBatuTest.TheCastHasItsNewPoses`. Expected: FAIL (missing
  `knocked`).
- [ ] **Step 4: Snapshot the current sheet** for the identity check: copy `Assets/Resources/Art/chars/chars.png` and
  `chars.json` to the scratchpad as `chars.before.*`.
- [ ] **Step 5: Port the poses.** Port the `cast-new.js` additions into `chars.js`, as its header lists:
  - `TORSO_RECLINE`;
  - the optional `abdOff`, `bagOff`, `hatOff`, `hipOff`, `shNOff` and `shFOff` in `rig()`;
  - `a.thick` and `a.hi` in `arm()`;
  - `EYE.wideUp` and `EYE.squeeze`;
  - `antenna()`'s `up` and `r.antUp` in `render()`;
  - the four `rig()` cases;
  - the registrations in `POSES`, `FPS` and `HAS`.

  Then run `python3 ArtSource/export.py cast`.
- [ ] **Step 6: Check the identity.** For every `(char, pose)` present in `chars.before.json`, a PIL script crops its
  rows from both sheets and compares their bytes. Expected: `0 differing poses`. If any differ, the port changed a
  default; fix the port, not the check.
- [ ] **Step 7: Run the test.** Expected: PASS.
- [ ] **Step 8: Commit** `chars.js`, the regenerated `chars/` files and the test with
  `feat(postgame): Satria and Arlo get the poses Si Gigi Batu knocks them into`.

### Task 2: The timeline (`GigiBeats`)

**Files:**
- Create: `game/Assets/Scripts/Fishing/GigiBeats.cs`, and its `.meta` (generated by Unity).
- Test: `game/Assets/Tests/PlayMode/SiGigiBatuTest.cs`.

**Interfaces:**
- Produces, in namespace `Shop`:

  ```csharp
  public enum GigiPhase { Fin, Breath, Bite, Fight, Coil, Rise, Lepas, Slack }
  public struct GigiCast { public string Courier, Arlo; public int? Frame, ArloFrame; public bool Strain; }
  public struct GigiAim { public float Lean, Squash, Step, ArloLean, ArloSquash, ArloX, RodTension, RodAngle; }
  public static class GigiBeats
  {
      public const float Coil = .8f, Burst = .48f, Up = 2.05f, EyeIn = 3.45f, EyeOut = 6.05f, Brace = 6.25f,
          Snap = 6.45f, SnapEnd = 6.69f, SinkFrom = 7.18f, SinkTo = 8.38f, TailFrom = 8.20f, TailTop = 9.15f,
          TailDown = 9.55f, TailEnd = 10.22f, FadeEnd = 11.25f, Card = 11.35f, Lepas = 2f;
      public const int ArloAt = 116, HaulX = 158;
      public static GigiCast Cast(GigiPhase phase, float t, float pull);   // castPoses
      public static GigiAim Aim(GigiPhase phase, float t, float pull);     // castTargets
      public static float Speed(GigiPhase phase, float t);                 // swim phase per second (swimPhase's rates)
      public static float Shake(GigiPhase phase, float t);                 // screen shake, px, signed
  }
  ```

- `t` is the seconds into the phase. For `Rise`, it is counted from the coil's end.
- `pull` (0 to 1) is how hard he is pulling: it stands for the mock's `fightPos` pull. Task 4 feeds it from the bar.
- The `Fin` and `Breath` mock times are offset: `Breath`'s `t` = mock `t` − 6.
- `Lepas` and `Slack` count from the escape.
- `Cast` returns an `Arlo` pose as if Arlo were there. The caller drops it when he is not.

- [ ] **Step 1: Write the failing tests** in `SiGigiBatuTest`:
  - **`HisBeatsPoseTheCastAsTheMock`.** Assert `Cast(...)` equals:

    | Phase | t | Courier | Arlo |
    |-------|---|---------|------|
    | Fin | 1.0 | `idle` | `startled` |
    | Breath | 0.5 | `idle` | `talk` |
    | Bite | 0.2 | `reel` | `startled` |
    | Fight | 2.0, pull .8 | `reel`, with `Strain` true | `haul` |
    | Rise | 0.7 | `slip` | `startled` |
    | Rise | 1.2 | `knocked` | `startled` |
    | Rise | 7.0 | `knocked` | |
    | Rise | 8.0 | `rise` | `talk` |
    | Rise | 9.0 | `idle` | |
    | Rise | 10.5 | `shield` | `shield` |
    | Rise | 12.0 | `tired` | `talk` |
    | Lepas | 0.1 | `slip` | `startled` |
    | Lepas | 1.5 | `tired` | `idle` |
    | Slack | 0.1 | `tired` | not `startled` |

  - **`TheSwimNeverJumps`.** Summing `Speed` over 1/240 s steps along every path (Fin 6 s, Breath 3 s, Bite 1 s,
    Fight 0.5 / 4 / 30 s, then Coil and Rise, or Lepas), no step's swim phase grows by more than `Speed` × dt × 1.01.
    No rate is negative or NaN.
  - **`TheJawsAndTailShakeTheFrame`.** `Shake` is 0 at `Rise` 5.0. Its absolute value is greater than 0.5 within
    0.1 s after `SnapEnd`, and also within 0.1 s after `TailDown`. It is 0 again by `FadeEnd`.
  - **`WithoutArloOnlySatriaPlays`.** `Aim(...).ArloX` stays within [100, 170] for every phase and `t`. This keeps the
    caller's clamp honest. The caller then never sets `ArloX` without Arlo; that is checked in Task 4.
- [ ] **Step 2: Run them.** Expected: a compile error (no `GigiBeats`). That is the RED.
- [ ] **Step 3: Implement `GigiBeats`.**
  - Port `castPoses` and `castTargets` from `mock.src.html`, with `ARLO_X` 116 and `HAUL_X` 158, using the phase
    offsets above.
  - Its `hard` is `pull > .46`, or the coil.
  - `Speed` holds `swimPhase`'s rates as functions of the phase. The ramps are linear in `t`, so the sum is
    continuous.
  - `Shake` holds the mock's snap and slap shakes, from `risen()`'s step 9.
  - `Slack` is new, per the spec: Satria `tired`, with no recoil; Arlo `idle`; the targets ease back to rest.
- [ ] **Step 4: Run the tests.** Expected: PASS.
- [ ] **Step 5: Commit** with `feat(postgame): Si Gigi Batu's beats as the approved mock times them`.

### Task 3: His art and the scene that moves it

**Files:**
- Modify: `game/ArtSource/si-gigi-batu.js`. It takes over `rise(shut, gill, tall)`, `collar(f, boil)`,
  `getFinCache`, `gaze(p, pupil, {pad, withRunnels})`, `leaveTail(sink, angle, f)` and `leaveWake(f, swell)` from
  `art.js`, and exports strips. `toothIcon` stays.
- Regenerate: `game/Assets/Resources/Art/fish/gigi_*` (`python3 ArtSource/export.py fishing`). Delete the old
  `gigi_fin`, `gigi_shadow`, `gigi_rise`, `gigi_eye` and `gigi_tail` files and their `.meta` files.
- Create: `game/Assets/Scripts/Fishing/FishingScene.Gigi.cs` (a partial of `FishingScene`, like
  `FishingScene.Under.cs`).
- Modify: `game/Assets/Scripts/Fishing/FishingScene.cs`:
  - `Shot`'s fields and `Clear()` (around lines 76–94);
  - the draw order around lines 242–330;
  - remove `Gigi()` and `GigiLayer()` (around lines 1250–1272).
- Modify: `game/Assets/Scripts/UI/FishingView.cs`: `GigiPose` sets the new fields as a stopgap, so the build stays
  green. Task 4 replaces it.
- Test: `SiGigiBatuTest`. These tests are rewritten for the new `Shot`: `TheEyeFillsTheFrame`,
  `TheEyeFadesOverHimRisen`, `TheHookStaysOnTheSlackLine`, `TheJettyStandsInFrontOfHim` and
  `HisLayersAndSoundsAreExported`.

**Interfaces:**
- Consumes: `GigiPhase` and the `GigiBeats` constants (Task 2).
- **Produces these strips,** each with `{ w, h, frames, x, y }`:
  - `fish/gigi_head`: frames in the order of a `steps` array of `[shut, gill]`. `SHUT_STEPS` is
    `[-0.08, 0, 0.04, 0.14, 0.28, 0.45, 0.64, 0.82, 0.94, 1]`. Shuts 0, 0.04 and 1 take each `GILL_STEPS` value
    `[0, 0.35, 0.7, 1]`; the others take only 0. The strip also has `corner`: one `[x, y]` per frame.
  - `fish/gigi_collar`: frames by `boil` steps, listed in `boil`.
  - `fish/gigi_dorsal`: one frame, the shaded fin body, unclipped.
  - `fish/gigi_gaze`: 22 frames, the full 320 × 180. First the 8 `pupil` steps
    `[-0.06, 0, 0.12, 0.28, 0.48, 0.68, 0.85, 1]`, then 14 membrane steps. It lists `pupil` and `membrane: 14`.
  - `fish/gigi_lobe`: frames by `angles`, with the tip stepping at most about 1 px between frames, and `hook` per
    frame.
  - `fish/gigi_wake`: frames by `swell`.
- **Produces these `Shot` fields.** They replace `Gigi` and `GigiCover`, and `Clear()` resets them:

  ```csharp
  public GigiPhase? Gigi;
  public float GigiT, GigiSwim, ArloSquash = 1;
  public Vector2 GigiLunge;
  ```

- **Draws by phase,** in `FishingScene.Gigi.cs`, each a pure function of `(GigiT, GigiSwim, GigiLunge, Calm)`:
  - `Fin`: the fin and its shadow;
  - `Breath`: the shadow, passing on under the jetty;
  - `Bite` and `Fight`: the lunging shadow;
  - `Coil`: the slowing shadow;
  - `Rise`: the met sequence, through to the fade;
  - `Lepas` and `Slack`: the leaving shadow diving away.
- `ArloSquash` scales Arlo's sprite as `CourierSquash` scales Satria's.

- [ ] **Step 1: Write and rewrite the failing tests:**
  - **`HisLayersAndSoundsAreExported`.** It checks the six new strips: frames × `w` = width, and `x` and `y`
    present. It also checks:
    - `gigi_head.steps` has 19 entries and `corner` has 19;
    - `gigi_gaze` is 320 × 180 with 22 frames;
    - the old `fish/gigi_shadow` is gone;
    - the sounds `gigi_thrum`, `gigi_surge` and `gigi_jaws` still exist.
  - **`TheEyeFillsTheFrame`.** With `Gigi = Rise` at `GigiT = EyeIn + 0.5`, every pixel equals `gigi_gaze` frame 0
    (pupil step −0.06 or 0, whichever the mock picks at that time). Read the expected index from the same step
    function the scene uses, which the scene exposes as `internal static int GazeFrame(float t)`.
  - **`TheEyeCutDipsThroughDark`.** At `GigiT = EyeIn + 0.12`, every pixel is the dip's dark colour (the mock's
    `dark` = 1, `showEye` = 0). At `EyeIn − 0.01`, the frame is not dark.
  - **`TheHookStaysOnTheSlackLine`.** At `Rise`, `GigiT = FadeEnd − 0.3`, against `FadeEnd + 0.5`: the 5 × 5 hook box
    under the line's end is unchanged, though the tail is gone. Use a midday light, as now.
  - **`TheJettyStandsInFrontOfHim`.** At `Breath`, `GigiT = 2.5`: the end post pixel (194, 125) matches a bare frame,
    and more than 1000 pixels differ.
  - **`TheShadowStaysInTheSea`.** For each of `Fin`, `Breath`, `Fight`, `Coil`, `Lepas` and `Slack`, at three times
    each, every pixel with y < 108 matches a bare frame drawn with the same clock.
  - **`ClearForgetsHim`.** After setting every new field and calling `Clear()`: `Gigi` is null, `GigiT`, `GigiSwim`
    and `GigiLunge` are zero, and `ArloSquash` is 1.
  - **`HeDrawsWithinTheFrameBudget`.** Draw 240 frames of `Rise` from t = 0 and 240 of `Fight`. The mean
    `scene.Draw` time is at most 1.5 × the mean of 240 bare frames, plus 2 ms. If it fails, cache the shadow field per
    rounded swim phase, as the spec allows.
- [ ] **Step 2: Run** `Shop.Tests.SiGigiBatuTest`. Expected: compile errors, then FAILs once `Shot` compiles.
- [ ] **Step 3: Port and export the art.** Port the `art.js` functions named under Files into `si-gigi-batu.js`, with
  the strip writer `strip()`. Export with `python3 ArtSource/export.py fishing`, and delete the five old strips.
- [ ] **Step 4: Port the computed motion** into `FishingScene.Gigi.cs`, from `art.js` and `mock.src.html`:
  - `fishShadowField` and `leaveShadowField`, drawn through `drawSeaShadow`'s Bayer dither and depth fade, never at
    y < 108;
  - `finSmooth`'s live waterline clip;
  - `headOffset` and `risen()`'s steps 1 to 10: the heave, the burst curtain, the head's path with the shut and gill
    steps (`nearestStep`), the collar and wake hand-off, the tail pivot and clip, drips, the snap's foam and gill
    mist, the plunge splash, the slap plumes and rings, and the line and hook release;
  - step 11, the eye cut.

  Bursts and drips are pure functions of `t`, as in the mock, not entries in `bits`. Keep the existing draw order:
  the jetty, the ants and the lamp stand in front of him, and the eye goes over everything.
- [ ] **Step 5: Stopgap `GigiPose`** so the view still plays:
  - the fin beat sets `Fin`, the breath `Breath`, the fight `Fight` and the rise `Rise`, each with `GigiT` = the
    beat's time;
  - `GigiSwim` += 2.4 × dt.
- [ ] **Step 6: Run the tests.** Run `Shop.Tests.SiGigiBatuTest`, then `Shop.Tests.FishingTest`. Expected: all PASS.
- [ ] **Step 7: Commit** with `feat(postgame): Si Gigi Batu swims, breaches and sinks as the mock draws him`.

### Task 4: The view plays every beat

**Files:**
- Modify: `game/Assets/Scripts/UI/FishingView.cs`:
  - the constants at lines 29–33: `GigiMet` = 12.15, and remove `EyeFrom`, `EyeTo`, `EyeFade`, `TailFrom` and
    `TailFade`;
  - `GigiEncounter`, `GigiAway`, `GigiPose`, `React`, the shake at line 814, and a new `Spring arloX, arloSquash`.
- Modify: `game/ArtSource/audio.js`, and the sound list in `export-sound.js`: add `gigi_slap`.
- Test: `SiGigiBatuTest`.

**Interfaces:**
- Consumes: `GigiBeats.Cast`, `Aim`, `Speed` and `Shake`, and the constants (Task 2); the `Shot` fields (Task 3); the
  pose names (Task 1).
- **Feeds the `Shot`:**
  - `GigiSwim` is summed per frame from `Speed`;
  - `GigiLunge` comes from the bar while fighting. It is `x = 12 - FishY / (Column - FishHeight) * 24` scaled into
    the mock's −5 to 19 px, plus `fightPos`'s vertical bob;
  - `pull` is 1 when the bar is out of the zone, else 0.3, eased through a spring.
- **Phase per beat:**

  | Beat | Phase |
  |------|-------|
  | the fin | `Fin` |
  | the held breath | `Breath` |
  | `Bite` | `Bite` |
  | `Fighting` | `Fight` |
  | `Rising`, `tau` < 0.8 | `Coil` |
  | `Rising`, `tau` ≥ 0.8 | `Rise`, with `t` = `tau` − 0.8 |
  | `Diving`, after a fight | `Lepas` |
  | `Diving`, after a missed bite | `Slack` |

- **Springs.** While `gigi`, `GigiBeats.Aim` replaces `React`'s targets, through the same springs with the same
  constants:
  - lean (130, 11), squash (240, 12), step (90, 12) and `arloLean` (130, 11);
  - `arloX` (90, 12) and `arloSquash` (240, 12) are new.
  - `ArloX` and `Arlo` are set only when `arlo`.

- [ ] **Step 1: Write the failing PlayMode tests,** in `StormAtHighTide`, `Main.Auto` off as needed:
  - **`ArloHaulsHisFight`.** In `Fighting` with Arlo there, the `Shot`'s `Arlo` is `haul` within 2 s.
  - **`HeRisesAfterTheCoil`.** Reel to a full meter. At `tau` 0.4 the `Shot`'s `Gigi` is `Coil`. At `tau` 2.0 it is
    `Rise`, and Satria is `knocked`. The card shows after `tau` ≥ 12.15.
  - **`TheTailSendsThemUnderTheirArms`.** On the met path, at `Rise` t = 10.5, Satria is `shield`, and so is Arlo.
  - **`AFishLostMidFightLeavesTheHookOnTheSlackLine`.** Unreel. In `Diving` the `Shot` is `Lepas`, `Sag` is 14 (slack)
    and the line is drawn. Satria is `tired` by `tau` 1.5.
  - **`AMissedBiteHasNoRecoil`.** Let the bite pass. In `Diving` the `Shot` is `Slack`, and Satria is never `slip`.
  - **`WithoutArloNoOneStandsBesideHim`.** With Arlo absent, through the fin, the fight and the rise, the `Shot`'s
    `Arlo` and `ArloX` stay null.
  - **`TheTailSlapIsHeard`.** `gigi_slap` exists as an `AudioClip`.

  The existing `AFullMeterMeetsHimWithoutACatch` keeps its "storm back within 3 s" check.
- [ ] **Step 2: Run** `Shop.Tests.SiGigiBatuTest`. Expected: these FAIL.
- [ ] **Step 3: Implement.** Rewrite `GigiPose`. Add a `GigiReact` used by `React` while `gigi`. Run the coil in
  `GigiEncounter`'s loop.
  - **Sounds at the new times:**
    - `gigi_surge` at `Burst`;
    - `gigi_jaws` at `Snap`;
    - `dive` and the `scene.Splash` and `Ring` at `SinkFrom`;
    - `gigi_slap` at `TailDown`.
  - **Arlo's lines at the mock's subtitle times:**
    - `Jaws` at `Rise` 0.6;
    - `Leaving` at `Rise` 6.45.
  - **The away path.** `GigiAway` knows whether the bite was answered. It plays `Lepas` or `Slack` over
    `GigiBeats.Lepas` (2 s), within `GigiDive` (2.5 s). The line jerks, then goes slack, and is never cut.
  - **Shake.** Add `GigiBeats.Shake` to the existing shake (rounded to px) while `gigi` and the film is off.
- [ ] **Step 4: Make the slap sound.** Synthesize `gigi_slap` in `audio.js`: a short heavy slap, about 0.6 s, of noise
  through a low-pass with a thump, in the style of `gigi_jaws`. Export with `python3 ArtSource/export.py sound`, run
  `git checkout game/Assets/Resources/Art/sound`, then copy back only `gigi_slap.ogg` and its `.meta`.
- [ ] **Step 5: Run** `Shop.Tests.SiGigiBatuTest` and `Shop.Tests.RajaMuaraTest`. Expected: all PASS, and Raja Muara
  unchanged.
- [ ] **Step 6: Commit** with `feat(postgame): Satria and Arlo are thrown, knocked and soaked by Si Gigi Batu`.

### Task 5: The card fades out

**Files:**
- Modify: `game/Assets/Scripts/UI/FishingView.cs`: `ShowGift` (around line 628) and `AnimateGift` (around line 668).
- Test: `SiGigiBatuTest`.

**Interfaces:**
- Produces: `ShowGift` returns after a 0.4 s fade-out that starts on the press. `Gift` stays set until the fade ends.
  Every gift card gets it (the rod, the hook and the met card).

- [ ] **Step 1: Write the failing test** `TheCardFadesOutWhenDismissed`. On the met card, press Space. After one frame,
  the card's `CanvasGroup` alpha is between 0 and 1 and `Gift` is not null. Within 0.6 s, `Gift` is null.
- [ ] **Step 2: Run it.** Expected: FAIL. The card vanishes in one frame.
- [ ] **Step 3: Implement.** After the press, run a 0.4 s ease-in-out fade-out in `ShowGift` (`Main.Frame()` steps,
  `Speed`-scaled as the hold is). Then deactivate. `AnimateGift` reads the fade direction.
- [ ] **Step 4: Run** `Shop.Tests.SiGigiBatuTest` and `Shop.Tests.RajaMuaraTest`. The rod card's tests are there.
  Expected: PASS.
- [ ] **Step 5: Commit** with `feat(postgame): the gift card fades out as it fades in`.

### Task 6: Checked against the mock, and recorded

**Files:**
- Temp only (never committed): `game/Assets/Tests/PlayMode/MuaraStillsTest.cs`, extended to capture Gigi beats.
- Create: `docs/devlog/117-si-gigi-batu-bergerak.md`, in Bahasa. Check the next free number with `ls docs/devlog`.
  Do not touch the README index.
- Modify: `GAME-CONTEXT.md`. Add a dated decision before "**Carried over from the Godot build**".

- [ ] **Step 1: Capture each beat** on both paths. Use the times of the mock's beat buttons, with `Rise` counted from
  the coil's end, plus `v6_*`'s times. Capture into the scratchpad. Compare them side by side with the mock's frames
  (`verify_v6.mjs` renders those) and look at each pair.
  - Fix any beat whose motion, pose or placement differs from the mock in the owning task's file, and re-run that
    task's tests.
  - Show Praffi the side-by-side sheet (`html_render`).
- [ ] **Step 2: Run the full suite.** Move the temp tests out first, then run with no filter. Expected: all PASS,
  except the known flakes, which must be named in the report if they fail. Move the temp tests back and run the
  cleanup.
- [ ] **Step 3: Write the devlog and the decision.**
  - The devlog covers what moved, Praffi's calls (the line never snaps, and Arlo hauls) and the times.
  - The decision is the animated beats as built:
    - the coil;
    - 12.15 s;
    - the slack away paths;
    - `startled` only for him;
    - the card's fade-out;
    - the reference folder.
- [ ] **Step 4: Commit** with `docs(postgame): devlog 117 and the decision on Si Gigi Batu animated`.
