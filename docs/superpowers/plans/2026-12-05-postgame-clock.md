# The post-game clock (part A, slice 1) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** In the post-game the day runs by itself:

- 6 real minutes a phase;
- the light blends over each phase's last minute;
- the dial's hand creeps;
- villagers walk between phases;
- night rolls into the next day;
- resting picks today or tomorrow.

**Architecture:**

- A small static `Clock` (pure time maths, plus the seconds into the day) in `Core/`.
- `Main` ticks it in `Update` when the post-game is on and nothing holds the courier (or the fishing view is open). On
  a turn, `Main` applies the light, the music and the place's new people.
- `Place.Turn` sends the old phase's villagers off through the nearest way out and brings the new phase's in from it.
- `Game.Day` counts the post-game's days and is saved.

**Tech Stack:** Unity 6.6, C#, NUnit PlayMode tests through Unity MCP.

**Spec:** `docs/superpowers/specs/2026-12-04-living-postgame-design.md` (sections "The world clock", "The jetty bench"'s
resting rule, and "Built in slices", slice 1).

## Global Constraints

- Post-game (chapter 9) only. The story chapters keep their story-moved clock. `Game.Day` equals the chapter there.
- 360 s a phase, 60 s light blend at a phase's end, 1440 s a day. The dial hand moves one of its 16 drawn steps every
  90 s.
- The clock stops while anything holds the courier, except inside the fishing view, where it stops only for the talk
  box, the tackle box, the journal or the bag.
- After the night comes the morning of `Day + 1`, by itself.
- Resting to a phase not later than now is that phase tomorrow.
- "Back to Bellwood" wakes on the morning of the day after the last one saved. A save made at the Epilogue gives day 9.
- New UI text gets its Indonesian in `Assets/Resources/Lang/id.json`.
- No digital clock on screen.
- Code and comments in English, with the repo's comment style (what and why, full sentences).

## Review Focus

1. A test or a scene sets `Game.Phase` directly, or the developer F5 key moves it. The clock must follow, not snap
   back.
2. A villager is talked to across a turn. That cannot happen, because talk pauses the clock. Check that nothing else
   (a scene's `Cue`) leaves one stranded.
3. A villager who is leaving is still visible but no longer talkable. Its hotspot must not linger at (0, 0).
4. A job villager in both phases (the porter, the fisher). The pile must not reappear at the turn.
5. Existing post-game tests (fishing, villagers) run up to 60 s real at timeScale 8. With the clock on they would
   cross a phase. `PostGameTest.Run` freezes the clock unless a test speeds it.

---

### Task 1: The clock's maths and the day count

**Files:** Create `game/Assets/Scripts/Core/Clock.cs`. Modify `game/Assets/Scripts/Core/Game.cs` (`Day`, save and load
`"day"`, `StartChapter`). Test: create `game/Assets/Tests/PlayMode/ClockTest.cs`.

**Interfaces (produces):**

```csharp
public static class Clock
{
    public const float PhaseSeconds = 360f, TurnSeconds = 60f, DaySeconds = 4 * PhaseSeconds;
    public static float Seconds;       // into the day, 0..DaySeconds
    public static float Speed = 1f;    // tests freeze (0) or hurry it
    public static Phase PhaseOf(float seconds);
    public static float Start(Phase p);              // p * PhaseSeconds
    public static Phase Next(Phase p);               // Night -> Morning
    public static float Turning(float seconds);      // 0 before a phase's last TurnSeconds, then 0..1
    public static int StepOf(Phase p);               // the dial's step at a phase's start (moved from Dial)
    public static int Step(float seconds);           // StepOf(phase) + whole 90 s gone, mod 16
    public static bool Tomorrow(Phase now, Phase to) => to <= now;
}
// Game
public static int Day { get; set; }  // StartChapter(n): n, or for the post-game Max(Day + 1, PostGame)
```

- [ ] Write `ClockTest`:
  - `APhaseIsSixMinutes`: `PhaseOf(0)`, `PhaseOf(359.9f)` are Morning; `PhaseOf(360)` is Midday; `PhaseOf(1439)` is
    Night.
  - `TheLightTurnsInThePhasesLastMinute`: `Turning(299) == 0`, `Turning(330) == .5f ± .01f`, `Turning(359.9f) > .99f`.
  - `TheHandCreeps`:
    - `Step(0) == 12` and `Step(90) == 13`;
    - `Step(360) == 0` (midday at the top);
    - `Step(1350) == 11` (night starts at 8, three steps on).
  - `RestingIsTodayOrTomorrow`:
    - `Tomorrow(Dusk, Morning)` and `Tomorrow(Dusk, Dusk)` are true;
    - `Tomorrow(Dusk, Night)` is false.
  - `TheDaysCountOnAcrossVisits`:
    - `NewGame`, `StartChapter(9)` gives `Day == 9`;
    - `Save`, `Load`, `StartChapter(9)` gives 10;
    - `StartChapter(3)` gives 3;
    - the Epilogue save string from `PostGameTest.OldSaveOffersBackToBellwood` (no `"day"`), then `Load` and
      `StartChapter(9)`, gives 9.

    Restore `Game.Raw` after.
- [ ] Run `ClockTest`. Expected: compile error (no `Clock`) or failures.
- [ ] Implement `Clock` and `Game.Day`. `Dial.StepOf` moves to `Clock.StepOf`, and `Dial` calls it. `Game.Save` writes
  `"day"`. `Game.Load` reads it when present, after `StartChapter`.
- [ ] Run `ClockTest`. Expected: 5/5 pass. Commit `feat(postgame): a clock and a day count for the post-game`.

### Task 2: The day runs by itself

**Files:**

- Modify `game/Assets/Scripts/Core/Main.cs`: `ClockRuns`, `TickClock`, `Turn`, called from `Update`.
- Modify `game/Assets/Scripts/UI/Dial.cs`: the hand follows `Clock.Step`; the tag shows `Game.Day`; the post-game tip.
- Modify `game/Assets/Resources/Lang/id.json`.
- Modify `game/Assets/Tests/PlayMode/PostGameTest.cs`: `Run` sets `Clock.Speed = 0` and restores 1.
- Test: create `game/Assets/Tests/PlayMode/PostGameClockTest.cs`.

**Interfaces:**

- Consumes `Clock` and `Game.Day`.
- Produces `public bool ClockRuns` on `Main`. Task 3 hooks into `void Turn(Phase to)`, which calls `Place.Turn()`.

`TickClock(dt)`, in order:

1. If `Clock.PhaseOf(Clock.Seconds) != Game.Phase` (moved by a rest, a test or F5), set
   `Clock.Seconds = Clock.Start(Game.Phase)`.
2. Add `dt * Clock.Speed`.
3. Past `DaySeconds`: wrap, `Game.Day++`, and remember to save.
4. If the phase changed, `Turn(to)`: set `Game.Phase`, then `Place.Show()`, the view's background
   (`Grade.Of(Place.World.Bg)`) and `Sound.Mood`, as `MovePhase`'s watched path ends. Otherwise, if `Turning > 0`,
   call `Grade.Blend(Game.Phase, Clock.Next(Game.Phase), closed room, SmoothStep(turning))`.
5. Save after a day roll's turn.

`ClockRuns => held == 0 || Fishing.Open && !Talk.Open && !Tackle.Open && !Book.Open && !Bag.Open`. Tick only when
`Story is PostGame && Place && ClockRuns`.

The tip reads "{0}, Day {1}. The day goes on by itself." in the post-game. Its Indonesian is "{0}, Hari {1}. Hari
berjalan dengan sendirinya."

- [ ] Write `PostGameClockTest` (all through `PostGameTest.Run`):
  - `TheDayTurnsByItself`:
    - `Clock.Speed = 60`, at home;
    - wait (timeout 30 s real) until `Game.Day == 10`;
    - on the way, `Game.Phase` passes Midday, Dusk and Night in order;
    - it ends on `Phase.Morning`;
    - `Game.Raw` contains `"day":10`.
  - `TheLightBlendsBeforeATurn`:
    - on the square (out of doors), `Clock.Seconds = 340` (Morning, in the blend), `Speed = 0`;
    - after a frame, `Shader.GetGlobalFloat("_Clouds")` lies strictly between morning's 0.8 and midday's 1.
  - `TalkStopsTheClock`:
    - `Speed = 60`;
    - start `Use(main, "radio")` without awaiting;
    - while `main.Talk.Open`, `Clock.Seconds` stays the value it had when the box opened.
  - `FishingKeepsTheClock`:
    - `Speed = 60`, at the coast;
    - open the fishing view the way `FishingTest` does;
    - 1 s after `Fishing.Open`, `Clock.Seconds` has grown;
    - leave the view.
  - `TheHandFollowsTheClock`: `Clock.Seconds = 90`, and after a few frames the dial shows step 13. Add an internal
    `Dial.Shown` if needed.
- [ ] Run. Expected: failures (nothing ticks).
- [ ] Implement as above. Then run `PostGameTest`, `PostGameClockTest` and the fishing tests. Expected: all pass.
  Commit `feat(postgame): the day runs by itself, the light turning over each phase's last minute`.

### Task 3: Villagers walk between phases

**Files:**

- Modify `game/Assets/Scripts/Core/Place.cs`: `Turn()`; a shared `Join(Person)` used by `Build` and `Turn`;
  `WayOut(Vector2)`; `Gone(Ant)`.
- Modify `game/Assets/Scripts/Actors/Villager.cs`: `Arrive`, `Leave`, `Become`; the job key by day in the post-game.
- Modify `game/Assets/Scripts/Core/Main.cs`: `Turn` calls `Place.Turn()`.
- Tests: `PostGameClockTest`, and `VillagerJobsTest.AJobRemembersItsPhase` becomes `AJobLastsTheDay`.

**Interfaces:**

```csharp
// Place
public void Turn();                     // diff here[] against Def.People for the new Game.Phase
Vector2 WayOut(Vector2 near);           // nearest exit hotspot's At + Spot
public void Gone(Ant ant);              // a leaver reached the way out: removed and destroyed
// Villager
public void Arrive(Vector2 from);       // walks in from a way out to what they do now
public void Leave(Vector2 exit);        // walks off, then place.Gone(ant); no more rounds or beats
public void Become(Person next);        // the same villager, the new phase's activity; the job is kept
```

`Turn` handles three cases:

- **Leaving** (in `here`, not applying now): drop it from `here` and its hotspot now, then `Leave(WayOut(feet))`.
- **In both:** update `here` and the hotspot's label, area and spot, then `Become`.
- **Arriving:** `Join(p)`, then `Arrive(WayOut(ant.Feet))`.

`Gone` removes `people[id]` only if it is that ant.

The job key is `"{place}/{id}/{Game.Day}"` in the post-game, and as now in the story chapters. `Become` keeps `pile`,
`drops` and `done`, and calls `Lay()` only if the new def has a job and none was laid.

- [ ] Write the tests:
  - `PostGameClockTest.VillagersWalkInAndOutByTheWaysOut`:
    - the square, `Clock.Seconds = 350`, `Speed = 1`, until `Game.Phase == Midday` plus 20 s;
    - every frame, track the set of `Place.People`;
    - each ant's first seen feet, if it appeared after the turn, and each ant's last seen feet, if it vanished, are
      within 12 px of a way out (`At + Spot` of an exit hotspot);
    - Mia's ant is the same object before and after, and reaches (562, 568).
  - `PostGameClockTest.AJobCarriesOverTheTurn`:
    - the station, `Clock.Seconds = 350`;
    - wait until the porter has `LapsDone >= 1`;
    - note `(LapsDone, Piled)` and let the turn happen;
    - right after the turn they are unchanged;
    - the porter's villager is the same object.
  - `VillagerJobsTest.AJobLastsTheDay` (replacing `AJobRemembersItsPhase`):
    - same day, another phase, re-entered: the job where it was;
    - `Game.Day++` and re-entered: the job anew.
- [ ] Run. Expected: the new tests fail (no turn, nobody walks; the job resets with the phase).
- [ ] Implement. Run `VillagerJobsTest`, `VillagersTest`, `VillagerMotionTest` and `PostGameClockTest`. Expected: all
  pass. Commit `feat(postgame): villagers walk off and on through the ways out as the day turns`.

### Task 4: Resting to today or tomorrow

**Files:**

- Modify `game/Assets/Scripts/Core/Main.cs`: `Rest(Phase to)`. The fade-and-rebuild part of `MovePhase` moves into a
  shared helper both use.
- Modify `game/Assets/Scripts/Core/Chapter.cs`: a `Rest` passthrough.
- Modify `game/Assets/Scripts/Chapters/PostGame.cs`: the bed uses `Rest`.
- Test: `PostGameClockTest`.

**Interfaces:** `public async Awaitable Rest(Phase to)`:

- if `Clock.Tomorrow(Game.Phase, to)`, `Game.Day++`;
- set `Game.Phase = to` and `Clock.Seconds = Clock.Start(to)`;
- fade, rebuild the place where the courier stands, fade back;
- `Game.Save()`.

"Not yet" does nothing.

- [ ] Write `PostGameClockTest.RestingWakesTodayOrTomorrow`:
  - at home, `Game.Phase = Dusk`;
  - pick "Night" on the bed: Night, day 9;
  - pick "Morning": Morning, day 10, and `Clock.Seconds == 0`.
- [ ] Run. Expected: fails (the bed's `MovePhase` keeps day 9).
- [ ] Implement. Run `PostGameTest` and `PostGameClockTest`. Expected: pass. Commit
  `feat(postgame): resting to a phase already gone wakes tomorrow`.

### Task 5: Record and ship

- [ ] Run the full PlayMode suite. Expected: all pass. Restore the runner's artifacts:
  `git checkout game/ProjectSettings/ProjectSettings.asset` and `rm -f game/Assets/InitTestScene*`.
- [ ] Capture the square at a turn (light mid-blend, villagers walking in and out) with a temporary capture test that
  is not committed, for the devlog.
- [ ] Add a decision line dated 2026-12-05 to `GAME-CONTEXT.md` for the rules this slice settles. Add
  `docs/devlog/103-jam-post-game.md` in Bahasa Indonesia, covering the part A design and this slice, with its stills in
  `docs/devlog/img/103/`.
- [ ] Commit `docs(postgame): the clock's decisions and devlog 103`. Push, then open the PR with the `pr` skill
  (no review loop, as Praffi asked).
