# The post-game's fishing sky (slice 3) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The fishing view, and with it the AFK film, follows the post-game's clock, weather and moon: its light blends
over a turn's last minute, the moon shows its day's shape, and each weather shows on the sea.

**Architecture:** `FishLight` gains a pure `Blend(a, b, f)` and a `Now(...)` that builds the frame's light from the
phase, the clock's turning, the weather mix and the moon. `FishingView` reads `Now` every frame instead of once.
`FishingSky` and `FishingScene` draw the blended light: palettes stepped, the sun and moon moving along their paths,
the night's lights faded in, the moon's shape, and the weather's deck, rain, swell, lightning and fog.

**Tech Stack:** Unity 6.6, C#, the CPU `Pixmap` renderer of the fishing view; PlayMode tests via Unity MCP.

**Spec:** `docs/superpowers/specs/2026-12-04-living-postgame-design.md` (sections "The fishing view and the AFK film",
the moon in "Goals", and slice 3).

## Global Constraints

- Everything here is for chapter 9 (the post-game) only. Story chapters keep their light picked from their phase and
  `Main.Raining`, unchanged.
- The turn is the clock's: `Clock.Turning(Clock.Seconds)` over the phase's last 60 s, only while
  `Clock.PhaseOf(Clock.Seconds) == Game.Phase` (as `Main` blends the grade).
- Moon: `Almanac.Moon(Game.Day)`, 0 new to 4 full; lit fraction `(1 - cos(k/8 · 2π)) / 2`. New moon: no disc, no
  road, the sky a step darker and more stars. Story nights keep the full moon.
- Weather per the spec: cloudy = the light's cloud deck and no sun disc or road; drizzle = the `rain`/`rain_night`
  lights; storm = the rain lights, heavier rain, a higher, rougher swell and the lightning; fog = a veil hiding the far
  sea and the horizon.
- Whole pixels, no dark palette (`ART.md`). Judged against the mock (`2026-12-04-living-postgame-mock.html`, parts 2
  and 5): the sun really sets, it does not fade.
- No light may jump at a turn: what one light has and the other lacks (clouds, streaks, the deck) dissolves.

## Review Focus

- A turn while the AFK film rolls: the film's framing reads the light's name, so a blended light must still name
  "dusk" or "night".
- The sky caches are keyed by light: a blended light must not grow them without bound over a long AFK session.
- Story Night 4's drizzle and Night 5's full moon in the fishing view stay as built.
- Random weather in the post-game tests: the fishing tests must not depend on the day's weather by chance.
- A phase turn while Satria fishes must not move Arlo out of the view he is drawn in.

---

### Task 1: The light follows the clock

**Files:**
- Modify: `game/Assets/Scripts/Fishing/FishLight.cs`, `game/Assets/Scripts/Fishing/FishingSky.cs`,
  `game/Assets/Scripts/Fishing/FishingScene.cs`, `game/Assets/Scripts/Fishing/FishingScene.Under.cs`,
  `game/Assets/Scripts/UI/FishingView.cs`
- Test: `game/Assets/Tests/PlayMode/FishingSkyTest.cs` (new), `game/Assets/Tests/PlayMode/FishingTest.cs` (Run picks
  a clear day)

**Interfaces:**
- Produces: `FishLight.Name` (the base light this one reads as: "dusk", "night", "rain"...), `float Stars, Lamp, Beam`
  (0–1, were bool), `static FishLight Blend(FishLight a, FishLight b, float f)`,
  `static FishLight Now(Phase phase, float turning, WeatherMix weather, int moon)`, `static FishLight Now()` (reads
  the game).

- [ ] Write `FishingSkyTest.HalfwayThroughATurnTheLightLiesBetween`: `Blend(dusk, night, .5f)`: every sky and sea key
  lies between the two per channel, `Stars` is between 0 and 1, and its `Name` is "night" (from half on).
- [ ] Write `TheSunSetsIntoTheSea`: the blended sun's y grows with `f` and is below `FishingScene.Horizon` by
  `f = .75`; the night moon rises from below the horizon to its place.
- [ ] Write `TheViewTurnsWithTheClock` (FishingTest.Run, dusk, view open): with `Clock.Seconds` in the dusk's last
  half minute the view's light is neither the dusk's nor the night's sky; after the turn the caption's second line
  reads the night.
- [ ] Run them: they fail (no `Blend`/`Now`).
- [ ] Implement `Blend`: palettes `Pix.Mix` at `f` stepped to sixteenths; sun and moon eased along their paths (a body
  one light lacks rises from or sets below the horizon); `Stars`, `Lamp`, `Beam` faded; bools and the land's side from
  the nearer light; cumulus, streaks and the deck of both lights kept with a dissolve weight each. Its `Id` is
  `"{a}>{b}@{step}"` for the caches, which keep only the latest blended id.
- [ ] `FishingView` takes `FishLight.Now()` every frame and rebuilds the caption when the name changes; the film's cue
  passes `light.Name`.
- [ ] `FishingTest.Run` starts on a clear day, so the fishing tests do not depend on the weather.
- [ ] Run the fishing tests and these: they pass. Commit.

### Task 2: The moon's shape

**Files:** Modify `FishLight.cs`, `FishingSky.cs`, `FishingScene.cs` (road). Test: `FishingSkyTest.cs`.

- [ ] Write `TheMoonWaxesAndWanes`: drawing the night sky for each `moon` 0–7 counts the lit moon pixels: 0 at new,
  rising to full at 4 and falling after; days 2 and 6 light the opposite halves.
- [ ] Write `ANewMoonSkyIsDarkerAndStarrier`: at moon 0 the sky's top row is darker than at 4, more star pixels show,
  and the light has no road.
- [ ] Run them: they fail.
- [ ] Implement: `FishLight.MoonPhase` set by `Now` (4 outside the post-game); the disc drawn by the mock's `lit`
  test with craters only on the lit part; halo and road width scaled by the lit fraction; at new moon no disc, no
  road, the sky's gradient a step darker (in its cache key) and more stars.
- [ ] Run: they pass. Commit.

### Task 3: Weather on the sea

**Files:** Modify `FishLight.cs`, `FishingSky.cs`, `FishingScene.cs`, `UI/Lightning.cs`. Test: `FishingSkyTest.cs`.

- [ ] Write `ACloudyDayHidesTheSun`: `Now(Dusk, 0, cloudy, 4)` has no sun and no road, has a deck, and does not rain.
- [ ] Write `AStormRainsHarderOnARougherSea`: `Now(Midday, 0, storm, 4)` rains, its `Storm` is 1 and its swell more
  than a drizzle's; a drawn frame in a lightning flash is brighter than the frame before.
- [ ] Write `FogHidesTheHorizon`: in a drawn frame on a fog morning the horizon row is within a few steps of the fog
  colour and the near sea is not.
- [ ] Run them: they fail.
- [ ] Implement: `Now` blends the phase light toward its rain light by the weather's rain (cloudy at half, deck but no
  rain or curtains, no sun); `Storm` doubles the drops and roughens the swell; `Lightning.Now` (its flash's alpha this
  frame) whitens the drawn frame; `Fog` veils the rows round the horizon.
- [ ] Run: they pass. Commit.

### Task 4: Arlo stays while Satria fishes

**Files:** Modify `game/Assets/Scripts/Core/Main.cs`. Test: `game/Assets/Tests/PlayMode/PostGameClockTest.cs`.

- [ ] Write `ArloWaitsTillSatriaStopsFishing`: fishing with Arlo in the morning, the turn to midday leaves Arlo on the
  jetty while the view is open; after leaving the view he walks off.
- [ ] Run: it fails (he walks off at the turn).
- [ ] Implement: a turn while the fishing view is open holds the place's change of people till the view closes
  (the view covers the world; one `Place.Turn` after closing compares against the phase then).
- [ ] Run: it passes. Commit.

### Task 5: Captures, docs and the PR

- [ ] A temporary capture test (not committed): the moon's 8 shapes, a dusk-to-night turn in four steps, cloudy,
  drizzle, storm with a flash, and fog. Judge them against the mock.
- [ ] `GAME-CONTEXT.md` decision with the date; devlog `docs/devlog/105-langit-memancing.md` with the stills.
- [ ] The full PlayMode suite; then the PR.
