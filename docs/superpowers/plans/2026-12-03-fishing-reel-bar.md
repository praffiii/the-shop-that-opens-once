# Fishing Reel Bar Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Every fish the player answers is reeled on a vertical catch bar, with Satria's comic face panels, a fish that
swims, swings and flops, and Satria and Arlo moving with the pull. AFK is unchanged.

**Architecture:** The bar's rules are a plain class, `ReelBar`, stepped by `FishingView` each frame and drawn by
`FishingScene` from the `Shot`. Panels are sprites exported from `game/ArtSource/fishing-view.js`. The fish's bending
and turning is one inverse-mapped blit on `Pixmap`. The pendulum and the characters' springs are two small structs.
The mock `docs/superpowers/specs/2026-12-03-fishing-reel-mock.html` is the reference for every look and timing the
plan does not pin; its functions are named where they apply.

**Tech Stack:** Unity 6.6, C#, NUnit PlayMode tests (`Shop.Tests`); art in JavaScript under `game/ArtSource/`,
exported with `python3 ArtSource/export.py <part>` from `game/`.

**Spec:** `docs/superpowers/specs/2026-12-03-fishing-reel-bar-design.md`

## Global Constraints

- All art is drawn in code under `game/ArtSource/` and exported into `game/Assets/Resources/Art/`; no AI-made art or audio.
- The fishing view is 320x180 art pixels; the bar frame sits at x 238, y 22, 21x76, column 10x68, meter 3x68.
- Bar settings, exactly: Common zone 34, fill 1.3, drain 9, rate 0.9, reach 14, dart 0, every 1.2–2.2; Star zone 24,
  fill 2.4, drain 5, rate 2.2, reach 30, dart 0.25, every 0.7–1.5; Mythic zone 30, fill 5, drain 10, rate 1.1, reach 16,
  dart 0, every 1.2–2.2, lunge every 2.6–4.2, warned 0.8 s ahead, 4× speed for 0.9 s. Meter starts at 0.45.
- Zone physics: `+150` px/s² holding, `-120` not, damped `exp(-2.5·dt)`, capped `±60` px/s, stops on the floor,
  `-0.2×` off the top.
- Panels: 104x76; kaget 1.4 s on every bite while awake; senang 1.8 s on a new species; takjub 1.8 s on every ★ catch;
  kecewa 1.8 s when a ★ fish is lost. One at a time, none while dozing, no words drawn.
- Dozing answers bites by itself and skips the bar, as now.
- Fishing never calls `MovePhase`, never marks a flag, never saves a checkpoint.
- UI text goes through `Lang` and `id.json`; the bar and panels draw no text.
- Never edit files in the Unity project while a test job runs. `git add` named files only.
- Commit titles: conventional, present tense, ending with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.

## Review Focus

1. A frame hitch (a 0.5 s `deltaTime` after a load) must not land or lose a fish in one step: `ReelBar.Step` clamps
   `dt` to 0.05 s. Test in Task 1.
2. Leaving the view and coming back must not show a stale bar or panel: `Show` clears `Bar` and `Panel`. Test in Task 3.
3. The bar runs on the player's own time, not the 100× `Main.Auto` clock, or tests and AFK pacing would land fish
   instantly. Test in Task 2.
4. Satria dozing must never see the bar or a panel. Test in Task 2 (bar) and Task 3 (panel).
5. The bar must read in all six lights (night and rain darken the scene, not the bar). Test in Task 2.

---

### Task 1: The bar's rules

**Files:**
- Create: `game/Assets/Scripts/Fishing/ReelBar.cs`
- Test: `game/Assets/Tests/PlayMode/ReelBarTest.cs`

**Interfaces:**
- Produces:
  ```csharp
  public enum ReelKind { Common, Star, Mythic }
  public sealed class ReelBar
  {
      public const int Column = 68;                 // px, floor 0 to top 68
      public const float StartMeter = .45f, MaxStep = .05f;
      public ReelBar(ReelKind kind, System.Random rng);
      public static ReelKind KindOf(Species fish);   // Star > 0 → Star, else Common
      public ReelKind Kind { get; }
      public int Zone { get; }            // the zone's height in px
      public int FishHeight { get; }      // 5 for Common and Star (the icon), 20 for Mythic (the silhouette)
      public float ZoneY { get; }         // the zone's bottom, px up from the floor, 0..Column-Zone; starts 18
      public float FishY { get; }         // the fish's bottom, px up from the floor; starts 30
      public int Facing { get; }          // +1 moving up, -1 moving down
      public float Meter { get; }         // 0..1
      public bool InZone { get; }         // the fish's middle inside the zone
      public bool Landed { get; }         // Meter reached 1
      public bool Lost { get; }           // Meter reached 0
      public bool Warn { get; }           // Mythic only: a lunge is coming
      public float? LungeTo { get; }      // Mythic only: where it will throw itself (3 or Column-FishHeight-3)
      public bool Darted { get; }         // true on the step a dart or a lunge starts
      public void Step(float dt, bool holding);   // no-op once Landed or Lost
  }
  ```

The rules are the mock's `fightStep` (in the mock HTML), with the column measured from the floor up and these exact
details: a new target picks `clamp(FishY ± reach, 2, Column - FishHeight - 3)`, a dart picks `2` or
`Column - FishHeight - 3`; the fish eases with `FishY += (target - FishY) * (1 - exp(-rate * (fast ? 4 : 1) * dt))`;
the Mythic's lunge counter starts at 3 s, `Warn` is true while it is under 0.8 s, `LungeTo` is the far end from the
fish (`FishY > (Column - FishHeight) / 2 ? 3 : Column - FishHeight - 3`), and at 0 the fish targets it at 4× for 0.9 s,
the next pick waits 1.4 s and the counter rerolls in 2.6–4.2 s.

- [ ] **Step 1: Write the failing tests**

```csharp
// one ReelBar per seed; Attentive(b) = b.ZoneY + b.Zone / 2f < b.FishY + b.FishHeight / 2f
[Test] public void HoldingRaisesTheZoneAndLettingGoSinksIt()
{   // Common, seed 1: 5 steps of .1 s holding → ZoneY > 18; then 40 steps of .1 s not → ZoneY == 0
}
[Test] public void TheZoneNeverMovesFasterThanSixtyPixelsASecond()
{   // hold 3 s at dt .02: every step |ΔZoneY| <= 60 * .02 + 1e-4
}
[Test] public void TheMeterFillsAndDrainsAtTheKindsRates()
{   // each kind, seed 7, 600 steps of dt .02 with holding = (i / 40) % 2 == 0:
    // when 0 < Meter < 1 before and after: ΔMeter == (InZone ? .02f / fill : -.02f / drain) within 1e-5
    // fill/drain: Common 1.3/9, Star 2.4/5, Mythic 5/10
}
[Test] public void AHitchCannotLandOrLoseAFishInOneStep()
{   // Common, seed 3: Step(.5f, true) → |Meter - .45| <= .05 / 1.3 + 1e-5, !Landed, !Lost
}
[Test] public void ANeglectedCommonIsNotLostWithinFourSeconds()
{   // seeds 0..49, 200 steps of dt .02, never holding → !Lost
}
[Test] public void AnAttentivePlayerLandsEveryCommonQuickly()
{   // seeds 0..49, dt .02, holding = Attentive(b) → Landed within 3 s, for every seed
}
[Test] public void AnAttentivePlayerLandsMostStarFish()
{   // seeds 0..49, dt .02, holding = Attentive(b), up to 12 s → at least 40 Landed
}
[Test] public void AMythicWarnsBeforeItLunges()
{   // Mythic, seed 5, dt .02, holding = Attentive(b): step until Warn; LungeTo is 3 or 68 - 20 - 3;
    // Warn stays true for .8 s (±.02) and Darted is true on the step it clears;
    // within the next .9 s |FishY - LungeTo| shrinks to under half of what it was when Warn cleared
}
[Test] public void LandedAndLostAreFinal()
{   // Common, seed 2, attentive until Landed; 50 more steps → Meter stays 1, ZoneY unchanged
}
```

- [ ] **Step 2: Run the tests and watch them fail**

Run (Unity MCP `run_tests`, mode PlayMode, filter `Shop.Tests.ReelBarTest`).
Expected: compile error, `ReelBar` does not exist.

- [ ] **Step 3: Implement `ReelBar` in `game/Assets/Scripts/Fishing/ReelBar.cs`**

Settings as a private record per kind with the Global Constraints values. `Step` clamps `dt` to `MaxStep` first.

- [ ] **Step 4: Run the tests and watch them pass**

Run: the same filter. Expected: 9 passed.

- [ ] **Step 5: Commit**

```bash
git add game/Assets/Scripts/Fishing/ReelBar.cs game/Assets/Scripts/Fishing/ReelBar.cs.meta game/Assets/Tests/PlayMode/ReelBarTest.cs game/Assets/Tests/PlayMode/ReelBarTest.cs.meta
git commit -m "feat(fishing): a catch bar's rules for commons, ★ fish and mythics"
```

### Task 2: The bar in the fishing view

**Files:**
- Modify: `game/Assets/Scripts/UI/FishingView.cs` (the tug-of-war: constants at 22–29, fields 62–63, `Fight` 258–287,
  the call at 210–217, `Pose` case `Beat.Fighting` 381–386, the class summary)
- Modify: `game/Assets/Scripts/Fishing/FishingScene.cs` (`Shot` fields `Flash`, `Tension`, `Holds`; `Tension()` and
  `Arc`; the taut line at the `s.Under` line draw)
- Test: `game/Assets/Tests/PlayMode/FishingTest.cs`

**Interfaces:**
- Consumes: `ReelBar`, `ReelKind` from Task 1.
- Produces:
  - `FishingView.Bar` — `public ReelBar Bar { get; private set; }`, non-null only while `State == Beat.Fighting`.
  - `Shot.Bar` (`ReelBar`) and `Shot.BarIn` (`float`, 0 hidden … 1 in place) replace `Flash`, `Tension`, `Holds`.
  - `FishingView.Holds` and the tug-of-war constants are deleted.
  - Test helpers in `FishingTest`: `internal static async Awaitable Reel(Main main)` (holds Space while
    `Bar.ZoneY + Bar.Zone / 2f < Bar.FishY + Bar.FishHeight / 2f`, until the state leaves `Fighting`) and
    `internal static void Hold(bool down)`.

- [ ] **Step 1: Write the failing tests and move the old ones onto the bar**

```csharp
[UnityTest, Timeout(120000)] public IEnumerator EveryAnsweredFishIsReeledOnTheBar() => Run(async main =>
{   // Main.Auto = false; NextBite "belanak"; cast; answer → State == Fighting, Bar.Kind == ReelKind.Common;
    // await Reel(main) → State == Card
});
[UnityTest, Timeout(120000)] public IEnumerator TheBarRunsOnThePlayersOwnTime() => Run(async main =>
{   // Main.Auto = true (100x for waits that are not the player's); NextBite "belanak"; cast; answer the bite as soon as
    // it comes (it comes before the 0.3 s scaled doze); hold nothing for 1 s of real time → State still Fighting
});
```
In `FishingLeavesTheStoryAlone` and `OnlyANewFishGetsATag`, after the press that answers the bite add `await Reel(main);`.
In `AfkLandsOnlyCommons`, watch every frame and assert `main.Fishing.State != FishingView.Beat.Fighting` throughout.
In `EveryLightPaintsTheWholeScene`, set `shot.Bar = new ReelBar(ReelKind.Common, new System.Random(1))` and
`shot.BarIn = 1`, and assert for every light that the pixel at the column's middle (x 241, y 60) differs from the same
pixel drawn without the bar.

- [ ] **Step 2: Run and watch them fail**

Run: filter `Shop.Tests.FishingTest`. Expected: compile error on `Bar`, `ReelKind`, `Shot.Bar`.

- [ ] **Step 3: Implement**

- `FishingView`: replace `Fight()` with `async Awaitable<bool> Fight(Species fish)`: `Bar = new ReelBar(ReelBar.KindOf(fish), rng)`,
  each frame `Bar.Step(Time.deltaTime, Holding)` (real time, not `Speed`), `Sound.Play("reel_fast")` when `Bar.Darted`;
  slide the bar in over 0.25 s at the start and out over 0.25 s at the end; return `Bar.Landed`; set `Bar = null` after.
- The call: every fish goes through `Fight` unless `dozing`. A Mythic never bites before project 3, so its drawing
  (silhouette, warning arrow, red blink) is built there. On a loss: a ★ fish keeps `snap`, the ring and
  `Say(JettyMoment.LostRare)`; a common gets only the ring.
- `Pose` for `Beat.Fighting`: `s.Bar = Bar`, `s.BarIn` from the slide; `s.Under` stays `Under(tau)` for now (Task 4
  moves it).
- `FishingScene`: delete `Tension()` and `Arc`; add `void Bar(Shot s)` drawn last before `Bloom`, as the mock's
  `drawBar` draws it (frame, column bands and rising bubbles, the zone brighter while `InZone`, the meter filling from
  the bottom, the 9x5 icon grey-blue `#9fb4d8`/`#e6eef8` for Common and red `#f2545b`/`#ffb0b8` for Star, mirrored by
  `Facing`), offset right by `Pix.Round((1 - BarIn) * 40)` px while sliding. Mythic drawing comes with project 3.
- The taut line flashes the `Pull` colour while `!s.Bar.InZone`.

- [ ] **Step 4: Run and watch them pass**

Run: filter `Shop.Tests.FishingTest`, then `Shop.Tests.FishingSoundTest`. Expected: all passed.

- [ ] **Step 5: Commit**

```bash
git add game/Assets/Scripts/UI/FishingView.cs game/Assets/Scripts/Fishing/FishingScene.cs game/Assets/Tests/PlayMode/FishingTest.cs
git commit -m "feat(fishing): every answered fish is reeled on a catch bar instead of a tug-of-war"
```

### Task 3: Satria's face panels

**Files:**
- Modify: `game/ArtSource/fishing-view.js` (export four panels)
- Create (exported): `game/Assets/Resources/Art/fish/panel_kaget.png`, `panel_senang.png`, `panel_takjub.png`, `panel_kecewa.png`
- Modify: `game/Assets/Scripts/UI/FishingView.cs`, `game/Assets/Scripts/Fishing/FishingScene.cs`
- Test: `game/Assets/Tests/PlayMode/FishingTest.cs`, `game/Assets/Tests/PlayMode/FishArtTest.cs`

**Interfaces:**
- Produces:
  - `FishingView.Panel` — `public string Panel { get; private set; }`: `"kaget"`, `"senang"`, `"takjub"`, `"kecewa"` or null.
  - `Shot.Panel` (`string`), `Shot.PanelAge` and `Shot.PanelLife` (`float`, seconds).

- [ ] **Step 1: Write the failing tests**

```csharp
// FishArtTest
[Test] public void FourFacesForTheComicPanel()
{   // for kaget, senang, takjub, kecewa: Art.Texture("fish/panel_" + m) is 104 x 76
}
// FishingTest, all with Main.Auto = false so Satria stays awake
[UnityTest, Timeout(120000)] public IEnumerator ABiteStartlesSatria()       // NextBite "belanak": on Bite, Panel == "kaget"
[UnityTest, Timeout(120000)] public IEnumerator ANewSpeciesGladdensHimAndARepeatIsQuiet()
{   // belanak twice through Reel: first Card → Panel == "senang"; second Card → Panel == null
}
[UnityTest, Timeout(120000)] public IEnumerator AStarCatchAmazesHim()       // NextBite "duri", Reel → on Card, Panel == "takjub"
[UnityTest, Timeout(120000)] public IEnumerator LeavingClearsThePanel()
{   // on Bite (Panel "kaget"): Reel, release, Esc out, open again → Panel == null and Bar == null
}
```
In `AfkLandsOnlyCommons` also assert `main.Fishing.Panel == null` every frame.

- [ ] **Step 2: Run and watch them fail**

Run: filters `Shop.Tests.FishArtTest` and `Shop.Tests.FishingTest`. Expected: compile error on `Panel`; the textures missing.

- [ ] **Step 3: Draw and export the panels**

Port the mock's `MOODS`, `burstPts`, `makePanel` and the helpers they call (`poly`, `ell`, `disc`, `bres`, `stamp`,
`STAR`, `spark`) into `fishing-view.js`, writing `fish/panel_<mood>.png` at 104x76 in `PARTS.fishing`. From `game/`:
`python3 ArtSource/export.py fishing`. Expected: the four PNGs exist and Unity imports them.

- [ ] **Step 4: Show them**

- `FishingView`: `void ShowPanel(string mood, float life)` does nothing while `dozing`; it replaces any panel. Call it:
  on `Beat.Bite` (`kaget`, 1.4), on `Beat.Card` (`takjub`, 1.8 for a ★ fish; else `senang`, 1.8 when `isNew`), and on a
  lost ★ fish (`kecewa`, 1.8). Age it with real time in `Step`; clear it when its life runs out. `Show` clears `Panel`
  and `Bar`.
- `Pose` copies it into `Shot`. `s.Excl` is set on `Beat.Bite` only while dozing (the panel replaces the "!").
- `FishingScene`: `void Panel(Shot s)` draws last before the bar, as the mock's `drawPanel`: the tail's tip (52, 72)
  at (`CourierX`, 86), scale 0.5 → 1.15 → 1 on the way in and 0.85 → 0.55 on the way out, a ±1 px shake for the first
  0.4 s of kaget with its two sweat drops, a 4-step bob for senang and takjub. Add a nearest-neighbour
  `Blit(Pixmap to, Texture2D tex, RectInt dest)` for the scaled frames.

- [ ] **Step 5: Run and watch them pass**

Run: both filters. Expected: all passed.

- [ ] **Step 6: Commit**

```bash
git add game/ArtSource/fishing-view.js game/Assets/Resources/Art/fish/panel_*.png game/Assets/Resources/Art/fish/panel_*.png.meta game/Assets/Scripts/UI/FishingView.cs game/Assets/Scripts/Fishing/FishingScene.cs game/Assets/Tests/PlayMode/FishingTest.cs game/Assets/Tests/PlayMode/FishArtTest.cs
git commit -m "feat(fishing): a comic panel of Satria's face marks the bite, a new fish, a ★ catch and a ★ lost"
```

### Task 4: A living fish

**Files:**
- Modify: `game/Assets/Scripts/Fishing/Pixmap.cs` (the turned, bent blit)
- Create: `game/Assets/Scripts/Fishing/Swing.cs` (the fish hanging on the line)
- Modify: `game/Assets/Scripts/Fishing/FishingScene.cs` (`Fight`, `Lift`, the held fish in `Props`)
- Modify: `game/Assets/Scripts/UI/FishingView.cs` (`Under` from the bar, leaps, flops)
- Test: `game/Assets/Tests/PlayMode/LivingFishTest.cs`

**Interfaces:**
- Produces:
  ```csharp
  // Pixmap: draws src (w x h, row 0 at the top) turned by angle (radians, y down) about pivot (src px),
  // the pivot landing at `at`; bend(u) shifts column u across the body; mono paints every pixel one colour.
  public void Turned(Color32[] src, int w, int h, Vector2 at, Vector2 pivot, float angle, Func<float, float> bend = null, Color32? mono = null);

  public sealed class Swing   // a fish hanging from the line by its mouth
  {
      public float Angle { get; }                               // radians from straight down
      public void Step(Vector2 hook, float dt, float kick);     // kick 0..1: how often it fights in bursts
  }
  ```
  `Shot.Leap` (`float?`, 0–1 of a leap), `Shot.LeapFrom` (`Vector2Int`), `Shot.LeapBy` (`Vector2`, dx and height),
  `Shot.Facing` (`int`), `Shot.Flop` (`float`, radians the held fish is curled).

- [ ] **Step 1: Write the failing tests**

```csharp
[Test] public void AnUnturnedSpriteIsCopiedPixelForPixel()
{   // a 6x3 source with distinct colours; Turned(src, 6, 3, at (10, 10), pivot (0, 0), 0) puts each src pixel at
    // (10 + x, 10 + y) and nothing else changes
}
[Test] public void TurningHalfWayRoundMirrorsBothWays()
{   // same source, pivot (3, 1.5), angle π, at (20, 20): src (x, y) lands at (20 + 2 - x, 20 + 1 - y) for every pixel
}
[Test] public void ABendShiftsTheTailNotTheHead()
{   // a 10x1 line, bend u => u >= 5 ? 2 : 0, angle 0: columns 0..4 on row 0, columns 5..9 on row 2
}
[Test] public void AHangingFishComesToRest()
{   // Swing: hook moves 40 px right over .2 s then stays; kick 0; after 6 s |Angle| < .05, never NaN
}
```

- [ ] **Step 2: Run and watch them fail**

Run: filter `Shop.Tests.LivingFishTest`. Expected: compile error on `Turned` and `Swing`.

- [ ] **Step 3: Implement `Pixmap.Turned` and `Swing`**

`Turned` maps each destination pixel back into the source, as the mock's `drawRot`:
`u = (dx·cos + dy·sin) + pivot.x`, `v = (−dx·sin + dy·cos) + pivot.y − bend(u)`, scanning only the turned bounds.
`Swing` is the mock's `swing` (gravity 420, damping 1.4, three substeps, the hook's acceleration clamped to ±2600,
bursts that add `±(5 + 5·kick)` rad/s).

- [ ] **Step 4: Run and watch them pass**

Run: the same filter. Expected: 4 passed.

- [ ] **Step 5: Put the fish to life in the scene**

- During the fight `Under` follows the bar: `x = Land.x + 8 − Round(FishY / (Column − FishHeight) · 36)`,
  `y = Land.y + 4 + Round(sin(t·3.7)·2)`; up the column is toward the jetty. `Fight` draws the species sprite as a
  `L.Lo` silhouette with `Turned`, facing `Facing`, its body bending `bend(u) = 1.5·sin(t·9 − u·.35)·(u / w)²`.
- Leaps, from `FishingView` with its `rng`: a common every 2.4–4.6 s, a ★ fish every 1.3–2.8 s after the first at
  0.9 s; height 17 / 28 px, length 0.56 / 0.72 s, sideways 10–24 px either way. The leaping fish is drawn in colour,
  turned along its velocity, with `Splash` where it leaves and where it falls back.
- `Lift` hangs the fish from the line's end with `Swing` (kick 0.6 while rising) instead of tumbling it in quarter turns.
- The held fish flops every 1.2–2.2 s: `Flop` eases to ±0.5 rad and back over 0.3 s, drawn with `Turned` about its
  middle and curled with a bend.
- Check by eye against the mock with Praffi's game running (the Unity Game view): the fish never slides rigid.

- [ ] **Step 6: Run the fishing tests**

Run: filters `Shop.Tests.LivingFishTest` and `Shop.Tests.FishingTest`. Expected: all passed.

- [ ] **Step 7: Commit**

```bash
git add game/Assets/Scripts/Fishing/Pixmap.cs game/Assets/Scripts/Fishing/Swing.cs game/Assets/Scripts/Fishing/Swing.cs.meta game/Assets/Scripts/Fishing/FishingScene.cs game/Assets/Scripts/UI/FishingView.cs game/Assets/Tests/PlayMode/LivingFishTest.cs game/Assets/Tests/PlayMode/LivingFishTest.cs.meta
git commit -m "feat(fishing): the fish swims, leaps, swings on the line and flops in Satria's hand"
```

### Task 5: Satria and Arlo react

**Files:**
- Create: `game/Assets/Scripts/Fishing/Spring.cs`
- Modify: `game/ArtSource/chars.js` (Arlo's pose list), exported `game/Assets/Resources/Art/chars/arlo.png` and `chars.json`
- Modify: `game/Assets/Scripts/Fishing/FishingScene.cs` (`Ant` leans and squashes; dust)
- Modify: `game/Assets/Scripts/UI/FishingView.cs` (spring targets per beat)
- Test: `game/Assets/Tests/PlayMode/LivingFishTest.cs`, `game/Assets/Tests/PlayMode/FishingTest.cs`

**Interfaces:**
- Produces:
  ```csharp
  public struct Spring
  {
      public float Value, Velocity;
      public void Step(float target, float stiff, float damp, float dt);   // semi-implicit, as the mock's spring()
  }
  ```
  `Shot.CourierLean`, `Shot.CourierSquash` (1 = none), `Shot.CourierStep` (px), `Shot.ArloLean`, `Shot.ArloSquash`.

- [ ] **Step 1: Write the failing tests**

```csharp
[Test] public void ASpringSettlesOnItsTarget()
{   // new Spring(); Step(6, 130, 11, .02f) for 3 s → |Value - 6| < .05; Value never NaN on the first step
}
[Test] public void ArloCanLookShocked()
{   // Ant.Cast["chars"]["arlo"]["poses"] has "shocked"
}
[Test] public void ALeaningAntKeepsItsFeetAndTipsItsHead()
{   // FishingScene draws the courier with CourierLean 0 and then 8: the feet row (Feet - 1) is unchanged;
    // the topmost drawn row's left edge moves right by 6..8 px
}
```

- [ ] **Step 2: Run and watch them fail**

Run: filter `Shop.Tests.LivingFishTest`. Expected: compile error on `Spring` and the `Shot` fields; `shocked` missing.

- [ ] **Step 3: Arlo's pose**

In `chars.js` add `'shocked'` to `if (id === 'arlo') s.push('fish', 'tend', 'sit')`. From `game/`:
`python3 ArtSource/export.py cast`. Expected: `chars.json` lists `shocked` for arlo; no other sheet changes.

- [ ] **Step 4: Implement**

- `Spring` as specified. `Ant` takes `lean` and `squash`: sprite row `r` above the feet shifts by
  `Round(lean · r / 32)` px and rows are sampled `squash`-scaled about the feet, as the mock's `charDraw`/`leanAt`.
- `FishingView` keeps a `Spring` per value and steps it each frame with real time: lean stiff 130, damp 11; squash
  stiff 240, damp 12; step stiff 90, damp 12. Targets per beat are the mock's `frame` for the states `gigit`, `tarik`,
  `angkat`, `pamer` and `lepas` (`cL`, `cT`, `aL`, the squash on each pull), with Arlo `shocked` on a ★ bite and `cheer`
  on a ★ landing and the tag; a visitor other than Arlo is left still.
- Dust: two grey pixels rising and fading over 0.4 s at Satria's feet whenever the step spring's velocity exceeds
  10 px/s. Strain ticks and sweat during the fight as the mock draws them.

- [ ] **Step 5: Run and watch them pass**

Run: filters `Shop.Tests.LivingFishTest` and `Shop.Tests.FishingTest`. Expected: all passed.

- [ ] **Step 6: Commit**

```bash
git add game/Assets/Scripts/Fishing/Spring.cs game/Assets/Scripts/Fishing/Spring.cs.meta game/ArtSource/chars.js game/Assets/Resources/Art/chars/arlo.png game/Assets/Resources/Art/chars/chars.json game/Assets/Scripts/Fishing/FishingScene.cs game/Assets/Scripts/UI/FishingView.cs game/Assets/Tests/PlayMode/LivingFishTest.cs game/Assets/Tests/PlayMode/FishingTest.cs
git commit -m "feat(fishing): Satria and Arlo lean, stagger and cheer with the fish"
```

### Task 6: Proof and the dev log

**Files:**
- Create: `docs/devlog/<next number>-reel-bar-memancing.md` (Bahasa Indonesia, as `docs/devlog/README.md` says)

- [ ] **Step 1: Run the whole suite**

Run: all PlayMode tests. Expected: all passed; any failure is named in the report.

- [ ] **Step 2: Live evidence**

Play the jetty in the editor at dusk, at night and in the rain: reel a common, a ★ fish and lose one ★ fish; let
Satria doze through three bites. Capture a still of the bar mid-fight, of each panel and of the held fish; compare them
with the mock.

- [ ] **Step 3: Write the dev log** (what changed, why, the stills, what is left for project 3)

- [ ] **Step 4: Commit**

```bash
git add docs/devlog/<next number>-reel-bar-memancing.md
git commit -m "docs(devlog): the catch bar, Satria's face panels and a living fish"
```
