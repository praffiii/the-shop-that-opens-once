# Si Gigi Batu, slice 3: he comes. Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** On a post-game storm at high tide, from dusk into the night, with Father's hooked rod and a whole fish, Si
Gigi Batu is the next bite. His torn fin comes first, then a held breath that stills the storm. The bite and a
heavier pull follow. If the pull is won, he rises beside the jetty, a full-frame eye looks at Satria, he sinks, and the
"Met" card shows. If it is lost, he gets away until the next storm at high tide.

**Architecture:**
- **The rule.** `SiGigiBatu.Rises` answers "is he the next bite", as `RajaMuara.Rises` does.
- **The encounter.** `FishingView` gets a second mythic path (`gigi`), beside Raja Muara's `king`. It reuses the
  wait, `breath`, the bite window, `Fight`, `Speak` and `ShowGift`.
- **The calm.** A new `calm` value (0 to 1) is handed to the scene through `Shot.Calm`. While it is up, the rain and
  the swell are taken away, the lightning is held (`Lightning.Held`) and the storm's ambience is silenced
  (`Sound.Still`).
- **The art.** Neon's drawing is ported to `game/ArtSource/si-gigi-batu.js`. It is exported as layers in scene
  coordinates, and `FishingScene` draws them from one `Shot.Gigi` field.

**Tech Stack:** Unity 6.6, C#, NUnit PlayMode tests through the Unity MCP. The art and sound are JS, run in headless
Chrome by `ArtSource/export.py`. The reference drawing is Python with PIL.

**Spec:** `docs/superpowers/specs/2026-12-05-si-gigi-batu-design.md`, especially "Si Gigi Batu comes", "The rules",
"The encounter", "Si Gigi Batu's art", "The lines" and "What is checked".

## Global Constraints

- The branch is `feat/postgame-gigi-comes`. It ships as one PR. The devlog is `docs/devlog/116-si-gigi-batu-datang.md`.
- **His conditions:** a post-game day; `Game.Phase` is Dusk or Night; `Sky.Stormy`; `Almanac.HighTide(Game.Day)`;
  `Catches.HookDay > 0` and `Catches.Rod == FishData.FathersRod`; `Catches.Bait == Bait.Ikan && Catches.Kept !=
  null`; Satria is awake; he is not met (`Catches.Met(Id) == null`); and he did not get away today (`Catches.EscapedDay
  != Game.Day`).
- **Arlo is not required.** When Arlo is there, he speaks the subtitles. Without him, nobody speaks.
- **Arlo's lines, verbatim:**
  - (a) fin: "Si Gigi Batu... he only passes when the sea is angry." / "Si Gigi Batu... dia cuma lewat kalau laut
    sedang marah."
  - (b) held breath: "...The rain's stopped. Don't move, son." / "...Hujannya berhenti. Jangan bergerak, Nak."
  - (c) jaws rise: "Hold on, Satria! Don't let go!" / "Tahan, Satria! Jangan lepaskan!"
  - (d) leaving: "He's seen you. That's enough for him." / "Dia sudah melihatmu. Itu cukup buatnya."
- **The met card:** title "Si Gigi Batu", line "Met" / "Bertemu", footer "A gold page in the journal" / "Halaman
  emas di jurnal". Its icon is the tooth.
- **The whole fish is eaten at his bite** (`Catches.Keep(null)`), whether he is then met or gets away.
- **On an escape, Arlo says nothing.**
- **Calm.** The calm comes in with the held breath. It holds through the bite, the pull and the met sequence, and
  fades back to the storm over about 2 s after the card or after an escape.
- **Art.** Every asset is drawn or synthesized in code in `game/ArtSource/` and exported with
  `python3 ArtSource/export.py fishing` (art) or `sound` (sound), run from `game/`. Neon's palette and shapes stay. No
  dark palette, dithering or noise (`ART.md`).
- **Test hygiene.** After every test run: `git checkout game/ProjectSettings/ProjectSettings.asset; rm -rf
  game/Assets/InitTestScene*`. Never stage the temporary capture tests (`MuaraStillsTest.cs`, `MuaraSceneTest.cs`).

## Rulings made in this plan (Praffi to check)

- **The card's icon is a tooth drawn from Neon's tooth.** It is `fish/gigi_tooth`, 16 × 16 like `fish/hook`, made
  with `draw_tooth`'s shape and the `TOOTH_*` palette. Slice 4's mock decides the tooth on the post, and it may redraw
  this icon.
- **The card says "A gold page in the journal" before slice 4 adds that page.** The spec's copy is kept. The page
  follows in slice 4.
- **The glassy sea is the scene's own sea, with its swell taken to 0,** and not Neon's repainted sea from
  `render_breath`. Only the shadow is ported from that beat. This is judged by capture against `neon-breath.png`.
- **Layers are drawn at scene coordinates, and the scene's own order puts the jetty in front.** The scene draws the
  layers before the props layer, as it draws Raja Muara. So the foreground masks, the float and the line that Neon
  copied from the base captures are not ported. The float and the line are drawn by the scene on top. The eye is the
  exception: it is drawn over everything.
- **"The rain cut" is the ambience fading out under `Sound.Still`,** not a sound of its own. Three new sounds are
  synthesized: `gigi_thrum` (under the fin), `gigi_surge` (the breach) and `gigi_jaws` (the jaws closing). His bite
  reuses Raja Muara's `rumble`, and his dive reuses `dive`.
- **One PlayMode guard stands for the spec's list of "ordinary fish" cases.** That guard is worms as bait. Every
  other condition is pinned one at a time by the pure `Rises` test.
- **A neutral reference for the port.** `neon_layers.py` is added beside Neon's scripts. It writes each beat's bare
  layer (no base capture), so the JS port can be diffed pixel by pixel against Neon's own output.

## Review Focus

- **The storm passes, or Satria dozes, after the fin is seen.** The next re-ask turns false: no held breath, the calm
  never comes, and an ordinary fish bites. This is pinned in Task 6 by `AStormThatPassesBeforeTheBreathBringsAFish`.
- **Esc during the held breath.** The storm comes back at once: `Calm` is 0 and `Lightning.Held`, `Sound.Still` and
  `Sound.Hush` are all off. The whole fish is not eaten (`Kept` is unchanged) and `EscapedDay` stays 0. This is pinned
  in Task 6 by `LeavingTheHeldBreathPutsTheStormBack`.
- **A missed bite window.** It is an escape: the fish is eaten, `EscapedDay` is today, and the calm fades back. This
  is pinned in Task 6 by `AMissedBiteIsAnEscape`.
- **Met once, never again.** Even on a later storm at high tide with a whole fish, he does not come back. This is
  pinned in Task 1 by the `Rises` test's "met" case.
- **The game quits during the met sequence.** The fish is gone (eaten at the bite) and he is not met, so he can come
  again. That is acceptable, and the same as Raja Muara, whose meeting is also written only after his sequence. No
  test.

---

### Task 1: His rule and his lines

**Files:**
- Modify: `game/Assets/Scripts/Fishing/SiGigiBatu.cs`.
- Modify: `game/Assets/Resources/Lang/id.json`, for the four subtitles and the card's "Met" and footer. The title "Si
  Gigi Batu" is a name: check that `Lang.T` returns it unchanged without an entry. If the language check needs an
  entry, add `"Si Gigi Batu": "Si Gigi Batu"`.
- Test: `game/Assets/Tests/PlayMode/SiGigiBatuTest.cs`.

**Interfaces:**
- Produces:
  - `public const string Id = "si_gigi_batu";`
  - `public const string Fin, Breath, Jaws, Leaving;`, which are lines (a) to (d);
  - `public static readonly (string Title, string Line, string Footer) MetCard`;
  - `public static bool Rises(bool dozing)`.

- [ ] **Step 1: Write the failing tests.**
  - `HeRisesOnlyWhenEveryConditionHolds`, written with `RajaMuaraTest.Saved` and the pattern of
    `RajaMuaraTest.HeRisesOnlyWhenEveryConditionHolds`. `Ready()` does this:
    - `Catches.Raw = null`, then `Game.StartChapter(Game.PostGame, Phase.Night)`;
    - `Game.Day` is set to the first day at or after it with `Almanac.HighTide`;
    - `Catches.GiveRod(Game.Day - 1)`, `Catches.FitHook(Game.Day - 1)`, `Catches.Keep("belanak")` and
      `Catches.Bait = Bait.Ikan`;
    - `Sky.Show(WeatherMix.Of(Weather.Storm), Vector2.zero)`.
  - Every condition holds → true. At Dusk → true.
  - Each of these breaks it, one per `Breaks(...)`:
    - not the post-game (`StartChapter(7, Phase.Night)`);
    - Morning, and then Midday;
    - drizzle, not a storm (`WeatherMix.Of(Weather.Drizzle)`);
    - a day without a high tide (`Game.Day + 1`);
    - no fitted hook: a fresh `Catches.Raw` with the rod, the fish and the bait, but no `FitHook`;
    - another rod (`Catches.Rod = "bambu"`);
    - worms (`Catches.Bait = Bait.Cacing`);
    - the kept fish gone (`Catches.Keep(null)`);
    - dozing;
    - met (`Catches.Meet(SiGigiBatu.Id, Game.Day - 1)`);
    - got away today (`Catches.Escape(Game.Day)`).
  - `Catches.Escape(Game.Day - 1)` → true again.
  - Restore `Sky` in `finally`, as the Raja Muara test does.
  - In `EveryHookLineHasItsIndonesian`, add `Fin`, `Breath`, `Jaws`, `Leaving`, and `MetCard.Line` and
    `MetCard.Footer`.
- [ ] **Step 2: Run `SiGigiBatuTest` and see it fail.** Expected: a compile failure, because `Rises` and the lines do
  not exist.
- [ ] **Step 3: Implement the rule and the lines** with the values in Global Constraints. Add the Bahasa lines to
  `id.json`.
- [ ] **Step 4: Run `SiGigiBatuTest` and see it pass.** Then do the test hygiene.
- [ ] **Step 5: Commit.** The message: `feat(postgame): Si Gigi Batu's rule, a storm at high tide with a whole fish`.

### Task 2: The Deep bar

**Files:**
- Modify: `game/Assets/Scripts/Fishing/ReelBar.cs`.
- Test: `game/Assets/Tests/PlayMode/ReelBarTest.cs`.

**Interfaces:**
- Produces `ReelKind.Deep`, added after `Mythic`.

- [ ] **Step 1: Write the failing tests.**
  - In `TheMeterFillsAndDrainsAtTheKindsRates`, add `(ReelKind.Deep, 6f, 8f)`: a fuller meter needs longer in the zone,
    and it drains faster than `Mythic`'s 10.
  - `AnAttentivePlayerLandsADeepFish`: on seeds 1 to 10, `Play(Bar(ReelKind.Deep, seed), 60)` lands at least 8 of them.
  - `ANeglectedDeepFishIsLost`: on seeds 1 to 10, never holding, the bar is `Lost` within 60 s on every seed.
- [ ] **Step 2: Run `ReelBarTest` and see it fail.** Expected: a compile failure, because `Deep` does not exist.
- [ ] **Step 3: Implement `Deep`.** It is heavier and faster than `Mythic`:
  - `Zone = 28, Fill = 6, Drain = 8, Rate = 1.5f, Reach = 20, Every = (1, 1.8), Lunge = (1.8, 3), Height = 20`;
  - `ReelBar`'s constructor maps the kind to these settings.
  - Tune `Rate`, `Reach` and `Lunge` only if the attentive test fails. Ledger any change.
  - Everything that branches on `ReelKind.Mythic` treats `Deep` as a mythic too: no leaps in `FishingView.Fight`, and
    the mythic silhouette in `FishingScene`'s bar (`KingIcon`). Search for `ReelKind.Mythic`.
- [ ] **Step 4: Run `ReelBarTest` and see it pass.** Then do the test hygiene.
- [ ] **Step 5: Commit.** The message: `feat(postgame): the Deep catch bar, heavier and faster than a mythic's`.

### Task 3: The calm

**Files:**
- Modify: `game/Assets/Scripts/Fishing/FishingScene.cs`:
  - add `public float Calm` on `Shot`, cleared to 0 in `Clear()`;
  - `Drops(FishLight L, float calm = 0)` scales by `1 - calm`;
  - the swell runs `Mathf.Lerp(Swell(L), 0, calm)` where the sea uses it;
  - `Flash` is skipped while `calm > 0`.
- Modify: `game/Assets/Scripts/UI/Lightning.cs`: a `public static bool Held`. While it is set, `Update` neither
  flashes nor rolls thunder, and `Glare` is 0. Add it to `Reset`.
- Modify: `game/Assets/Scripts/Core/Sound.cs`: a `public static bool Still`. While it is set, the wind and the
  ambience beds (`i >= 2`) go to 0, as `Hush` does for the music.
- Test: `game/Assets/Tests/PlayMode/SiGigiBatuTest.cs`.

**Interfaces:**
- Produces `Shot.Calm`, `FishingScene.Drops(FishLight, float)`, `Lightning.Held` and `Sound.Still`. Task 6 sets them.

- [ ] **Step 1: Write the failing tests.**
  - `CalmTakesTheRainAway`, with `storm = FishLight.Now(Phase.Night, 0, WeatherMix.Of(Weather.Storm), 4)`:
    - `Drops(storm, 0) > 0`;
    - `Drops(storm, 1) == 0`;
    - `Drops(storm, .5f)` lies between the two.
  - `CalmStillsTheStormSea`, as `RajaMuaraTest.StillHoldsTheSea`:
    - draw a storm night at `Calm = 0`, then at `Calm = 1`, each at `dt = 0`;
    - count the rows below `Water` (133) whose pixels are not all one colour;
    - assert that `Calm = 1` has fewer of them than `Calm = 0`, which means a flatter, glassier sea.
- [ ] **Step 2: Run them and see them fail.** Expected: a compile failure, because `Shot.Calm` and the two-argument
  `Drops` do not exist.
- [ ] **Step 3: Implement the Files above.** `Rain(dt, Drops(light, s.Calm), …)` is the call in `Surface`.
- [ ] **Step 4: Run `SiGigiBatuTest` and `RajaMuaraTest` and see them pass.** Then do the test hygiene.
- [ ] **Step 5: Commit.** The message: `feat(postgame): a calm that stills the storm's rain, swell, lightning and sound`.

### Task 4: His art

**Files:**
- Create: `docs/superpowers/specs/2026-12-05-si-gigi-batu-art/neon_layers.py`. It imports Neon's two scripts unchanged
  and writes each `render_*` result, the bare 320 × 180 RGBA layer, as `layer-<beat>.png` beside them. The beats are
  `fin`, `breath`, `rise`, `gaze`, `gaze-lid` and `leave`. Commit the script and its PNGs.
- Create: `game/ArtSource/si-gigi-batu.js`, which ports `neon_draw_2.py` and `neon_beats.py` to the project's JS art.
  - It wraps `PARTS.fishing` as `raja-muara.js` does.
  - It is added to `export.html` after `raja-muara.js`.
- Modify: `game/ArtSource/audio.js` and `export-sound.js`, for `gigi_thrum`, `gigi_surge` and `gigi_jaws`.
- Writes under `game/Assets/Resources/Art/fish/`. Each layer is a horizontal strip of equal frames, cropped to the
  layer's bounding box. It comes with a JSON file `{ w, h, frames, x, y }`, where `(x, y)` is the frame's top-left in
  scene pixels at rest. The layers:
  - `gigi_fin`: the torn fin and its wake, 3 frames, from `render_fin`;
  - `gigi_shadow`: the vast shadow under the fin and under the jetty, 1 frame, from the shadows of `render_fin` and
    `render_breath`;
  - `gigi_rise`: the 3/4 head and jaws, from `render_rise`, in 2 frames, open (the approved frame) and closed. The
    JSON also holds `corner`, the jaw corner where the line and the brass hook sit, in frame pixels;
  - `gigi_eye`: the full-frame eye, 320 × 180 with no crop, 5 frames, from `render_gaze(p)` with `p` in
    `{0, .2, .41, .7, 1}`. Frame 2 is the approved `neon-gaze-lid`;
  - `gigi_tail`: the tail lobe's sweep and the wake, 4 frames, from `render_leave`. The approved image is the last
    frame;
  - `gigi_tooth`: the card icon (see the rulings above).

**Interfaces:**
- Produces the textures and JSON above, read with `Art.Texture` and `Art.Json`, and the three sound clips.

- [ ] **Step 1: Write the failing test.** In `SiGigiBatuTest`, `HisLayersAndSoundsAreExported`:
  - for each of `fin`, `shadow`, `rise`, `eye` and `tail`, `Art.HasJson("fish/gigi_<layer>")` holds and the texture's
    width is `frames * w`;
  - the eye is `w == 320 && h == 180` with at least 4 frames;
  - `rise`'s JSON has `corner`;
  - `Art.Texture("fish/gigi_tooth")` exists;
  - the three clips load from `Art/sound/`.
- [ ] **Step 2: Run it and see it fail.** Expected: an assertion failure, because there are no files yet.
- [ ] **Step 3: Run `neon_layers.py`.** Expected: six `layer-*.png` files. Check that Neon's approved composites still
  rebuild byte for byte (`cmp` after rerunning his two scripts).
- [ ] **Step 4: Port the beats one at a time.** For each beat:
  - export it;
  - diff the exported rest frame against `layer-<beat>.png`, with a few lines of PIL in the scratchpad;
  - fix the port until the only differences are the pixels Neon took from the base capture (float, line, repainted
    sea). Ledger each beat's count of differing pixels.
- [ ] **Step 5: Synthesize the three sounds.** Export with `python3 ArtSource/export.py sound` and listen to each.
- [ ] **Step 6: Run `SiGigiBatuTest` and see it pass.** Check that `git status` shows no other art changed. Then do
  the test hygiene.
- [ ] **Step 7: Commit.** The message: `feat(postgame): Si Gigi Batu's layers and sounds, ported from Neon's drawing`.

### Task 5: The scene draws him

**Files:**
- Modify: `game/Assets/Scripts/Fishing/FishingScene.cs`:
  - on `Shot`, add `public (string Layer, int Frame, Vector2Int At)? Gigi;`, cleared in `Clear()`;
  - a `Gigi(Shot, FishLight, float t)` that draws frame `Frame` of `fish/gigi_<Layer>` at its JSON `(x, y) + At`.
- Test: `SiGigiBatuTest`.

**Interfaces:**
- Consumes Task 4's layers.
- Produces `Shot.Gigi`. The layer names Task 6 sets are `"fin"`, `"shadow"`, `"rise"`, `"eye"` and `"tail"`.

How each layer is drawn:
- `shadow`, `fin`, `rise` and `tail` are drawn in `Surface` where `King` is, before `screen.Over(props)`, so the jetty
  and the lamp's glow are in front.
- While `rise` is up, the taut line runs from the rod tip to `corner + (x, y) + At`, and `hook_small` sits there. This
  is the same `Hook` drawing that Raja Muara's lip uses.
- `eye` is drawn last, after the bar and the panel and before the wave. It covers the whole frame.

- [ ] **Step 1: Write the failing tests.**
  - `TheEyeFillsTheFrame`: with `Gigi = ("eye", 0, zero)`, every pixel of the drawn frame equals frame 0 of the eye
    texture. Remember that the scene is drawn top row first.
  - `TheJettyStandsInFrontOfHim`:
    - draw a night with and without `Gigi = ("rise", 0, zero)`;
    - pick a pixel of the end post that `rise`'s box covers;
    - it is unchanged;
    - and some pixels inside the box did change.
- [ ] **Step 2: Run them and see them fail.** Expected: a compile failure, because `Shot.Gigi` does not exist.
- [ ] **Step 3: Implement it.**
- [ ] **Step 4: Run `SiGigiBatuTest` and `RajaMuaraTest` and see them pass.** Then do the test hygiene.
- [ ] **Step 5: Commit.** The message: `feat(postgame): the fishing scene draws Si Gigi Batu's layers, the jetty in front`.

### Task 6: The encounter

**Files:**
- Modify: `game/Assets/Scripts/UI/FishingView.cs`.
- Modify: `game/Assets/Tests/PlayMode/RajaMuaraTest.cs`: make `Unreel` `internal static`.
- Test: `game/Assets/Tests/PlayMode/SiGigiBatuTest.cs`.

**Interfaces:**
- Consumes Tasks 1 to 5.
- Produces these for tests: `public bool Gigi`, which is true from the wait until he is met or gone, and
  `public float Calm`.

The flow:
- **The constants:** `GigiFin = 6, GigiBreath = 3, GigiBite = 3, GigiMet = 10, GigiDive = 2.5f, CalmBack = 2`.
- **The wait.** When the wait starts, `gigi = SiGigiBatu.Rises(dozing)`. If true, `wait = Mathf.Max(wait, GigiFin +
  GigiBreath + 1)`. The twitches are dropped, so nothing touches the float.
- **The fin.** At `tau >= wait - GigiBreath - GigiFin`, ask `Rises` again. If it is still true:
  - the fin starts: `Sound.Play("gigi_thrum")`, and `Speak(SiGigiBatu.Fin)` if Arlo is here;
  - `Gigi = ("fin", frame, At)` travels from the right edge toward the float over `GigiFin`, with `shadow` under it.
- **The held breath.** At `tau >= wait - GigiBreath`, ask `Rises` again. If it is still true:
  - set `breath`, `Sound.Hush` and `Sound.Still`;
  - `calm` rises to 1 over .5 s;
  - set `Lightning.Held`;
  - the float is pulled under;
  - the shadow passes left under the jetty;
  - `Speak(SiGigiBatu.Breath)` if Arlo is here.
  - If a re-ask is false, `gigi = false` and the cast goes on as an ordinary one.
- **The bite.** Run the `GigiEncounter()` path, as `Encounter()` does:
  - first `Catches.Keep(null)`, so the fish is eaten;
  - then `rumble` and a `GigiBite` window;
  - a miss, or `!await Fight(ReelKind.Deep)`, goes to `GigiAway()`.
- **The met sequence.** `Beat.Rising` for `GigiMet` s, with no input. Timings are the builder's, near these:
  - 0 to 3.4 s: `rise`, open, slides up out of the water with `gigi_surge`; (c) at .6 s; the line runs to the jaw
    corner with the brass hook;
  - 3.4 to 6 s: the eye cut. It fades in; the membrane frames step 0 to 4 from 4.4 s; it fades out;
  - 6 to 10 s: `rise` closing with `gigi_jaws`, then sinking; then `tail` sweeping and slipping under with `dive`. The
    hook hangs free on the slack line; (d) at 6.4 s.
- **After the sequence:**
  - `Catches.Meet(SiGigiBatu.Id, Game.Day)`;
  - `ShowGift("fish/gigi_tooth", MetCard…)`;
  - then `calm` falls to 0 over `CalmBack`, and only when it reaches 0 are `Hush`, `Still` and `Held` cleared;
  - then `Ready`.
- **The escape (`GigiAway`).** `Beat.Diving` for `GigiDive`, then:
  - `dive`, a ring and a splash, and the `kecewa` panel;
  - no `Speak`;
  - `Catches.Escape(Game.Day)`;
  - the calm falls back as above;
  - `lost = true`, then `Ready`.
- **Stow and OnDisable.** They clear `gigi`, `calm`, `Hush`, `Still` and `Held` at once.
- **Poses.** `GigiPose(Shot s)` sets `s.Gigi`, `s.Calm`, `s.Dip` and `s.Under`. Arlo keeps to his place, in `talk`
  while he speaks: he does not haul in this pull.

- [ ] **Step 1: Write the failing tests.**
  - First write the helper `StormAtHighTide(test, phase = Phase.Night)`:
    - built on `FishingTest.Run`, with `Main.Auto = false`;
    - `Game.Day` is set to a high-tide day;
    - `Game.Seed` is the first seed with `Almanac.WeatherOn(seed, Game.Day) == Weather.Storm`;
    - `GiveRod` and `FitHook` on `Game.Day - 1`, `Catches.TellTale()`, `Keep("belanak")` and `Bait = Bait.Ikan`;
    - after a frame, assert `Sky.Stormy` and `Almanac.HighTide(Game.Day)`.
  - `AStormAtHighTideBringsTheFinThenTheHeldBreath`:
    - the fin's line is seen (`Line == SiGigiBatu.Fin`);
    - then `Breath`, with `Calm` reaching 1, `Sound.Hush`, `Sound.Still`, `Lightning.Held` and `Line ==
      SiGigiBatu.Breath`;
    - then the bite, with `Gigi` true and `Catches.Kept == null`;
    - Space, then the bar's kind is `ReelKind.Deep`.
  - `AFullMeterMeetsHimWithoutACatch`:
    - `FishingTest.Reel`, then `Beat.Rising`;
    - the gift's title is `"Si Gigi Batu"`;
    - `Catches.Met(SiGigiBatu.Id)?.MetDay == Game.Day`;
    - `Catches.Get(SiGigiBatu.Id) == null`;
    - Space, then `Ready`;
    - `Calm` reaches 0 within 3 s, and then `Sound.Hush`, `Sound.Still` and `Lightning.Held` are false.
  - `AnEmptyMeterLetsHimGo`:
    - `RajaMuaraTest.Unreel`, then `Beat.Diving`;
    - `EscapedDay == Game.Day`;
    - `Line` is not `RajaMuara.Laugh` and is still `SiGigiBatu.Breath`;
    - `Kept == null`;
    - `Ready`, then `Calm` reaches 0;
    - the next cast is an ordinary bite (`!Gigi`).
  - `AMissedBiteIsAnEscape`: the bite is not answered; then `Diving`, `EscapedDay == Game.Day` and `Kept == null`.
  - `WormsBringAnOrdinaryFish`: with `Bait = Bait.Cacing`, a bite comes and `Gigi` was never true, nor was `Line ==
    SiGigiBatu.Fin`.
  - `AStormThatPassesBeforeTheBreathBringsAFish`:
    - once `Line == SiGigiBatu.Fin`, set `Game.Seed` to a seed whose day is clear;
    - then a bite with `!Gigi`;
    - `Breath` was never set;
    - `Kept` is still `"belanak"`.
  - `LeavingTheHeldBreathPutsTheStormBack`:
    - during `Breath`, Esc, then the view closes;
    - `Calm == 0`; `Sound.Hush`, `Sound.Still` and `Lightning.Held` are all false;
    - `Kept` is still `"belanak"` and `EscapedDay == 0`.
- [ ] **Step 2: Run them and see them fail.** Expected: a compile failure, because `Gigi` and `Calm` do not exist on
  the view.
- [ ] **Step 3: Implement the flow above.**
- [ ] **Step 4: Run `SiGigiBatuTest`, `RajaMuaraTest`, `FishingTest` and `ReelBarTest` and see them pass.** Then do the
  test hygiene.
- [ ] **Step 5: Capture each beat and judge it against its approved image.**
  - Use a temporary `MuaraStillsTest` method, in Bahasa: the fin, the held breath, the jaws rising, the eye and the
    membrane, the leaving, and the met card.
  - Judge each against `neon-fin`, `neon-breath`, `neon-rise-2`, `neon-gaze` / `neon-gaze-lid` and `neon-leave`.
  - Fix anything that reads wrong, and ledger what changed.
- [ ] **Step 6: Commit.** The message: `feat(postgame): Si Gigi Batu comes in a storm at high tide, and is met or gets
  away`.

### Task 7: Docs, the whole suite and the PR

- [ ] **The devlog.** Write `docs/devlog/116-si-gigi-batu-datang.md` in Bahasa, with captures in
  `docs/devlog/img/116/`. Do not update the README index.
- [ ] **The decision.** Add a `GAME-CONTEXT.md` decision, "Part C's third slice, Si Gigi Batu comes, as built", with
  this plan's rulings.
- [ ] **The full PlayMode suite.** Move the temporary tests out first, and back afterwards. Expected: every test
  passes.
- [ ] **Commit, review, push and open the PR.**
  - Commit `docs(postgame): Si Gigi Batu comes, devlog 116 and its decision`.
  - One Opus reviewer reads the whole branch.
  - Push, and open the PR with `mcp__t3-code__pull_request_create`, its body written with the `pr` skill.
