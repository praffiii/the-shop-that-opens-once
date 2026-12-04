# Villager Jobs Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Carrying villagers do a job that ends (a shrinking pile, loads landing on their own spots, then one activity
for the phase); idle villagers stop mirror-flipping; walking legs run at the sheet's pace.

**Architecture:** Data on `Person` and `Stop` (`Laps`, `Then`, `Pile`, `Drops`); `Villager` walks the laps, lays the
pile and the drops through a generalised `Ant.SetDown`, and keeps progress per place, person, chapter and phase in a
static map. `Ant.Strolls` makes a walk's speed its gait pose's `stride × fps × Pace`.

**Tech Stack:** Unity 6.6, C#, NUnit PlayMode tests run through Unity MCP (the editor is open).

**Spec:** `docs/superpowers/specs/2026-12-04-villager-jobs-design.md`

## Global Constraints

- Satria's walk and `Ant.Speed` 56 / `RunSpeed` 104 are unchanged; only villagers stroll.
- Patrol rounds (no `Laps`) stay endless.
- No new poses; a load sprite (`Art/chars/loads/<id>`) stacked on itself is the pile unless it does not read.
- Never commit `ProjectSettings.asset`'s `runInBackground` change, `InitTestScene*.unity`, `NpcCaptureTest.cs`,
  `MockStillsTest.cs`.
- Devlog in Bahasa Indonesia (`docs/devlog/102-...`), decision recorded in `GAME-CONTEXT.md` with its date.

## Review Focus

- Talking to a villager mid-job (`Talk`/`Done`) resumes the job from the nearest stop without losing or doubling a load.
- A story scene cueing a job villager (`Cue`) and the chapter moving them: their pile and drops stay where they are.
- Entering the place again after the job ended: no pile, all drops, the villager at `Then`.
- A drop spot whose height lifts it onto a stall: drawn in front of or behind the villager correctly by its feet line.
- The title screen's cast (`Main.cs:328` calls `Villager.Add` on `TitleCast`) has no jobs and must not break.

---

### Task 1: Legs at the sheet's pace

**Files:** Modify `game/Assets/Scripts/Actors/Ant.cs`, `game/Assets/Scripts/Actors/Villager.cs`;
Test `game/Assets/Tests/PlayMode/VillagerMotionTest.cs` (new).

**Interfaces:** Produces `public bool Ant.Strolls { get; set; }`.

- [ ] Write `AStrollingAntTakesItsSheetsFramesASecond`: an `Ant` (`"mia"`) with `Strolls = true`, `Pace = 1`, walking a
  straight 200 px path; over 1 s of frames its walk frame advances `fps` (10) ± 1 times, and it covers `stride × fps`
  (30) ± 2 px. Same ant with `Strolls = false` covers 56 ± 2 px.
- [ ] Run it: fails on the distance (56 not 30).
- [ ] In `Ant.Update`, the walk speed is `Strolls ? stride × fps of the gait pose : (Running ? RunSpeed : Speed)`, times
  `Pace`. `Villager.Add` sets `ant.Strolls = true`.
- [ ] Run it: passes. Commit `fix(villagers): villagers walk at their sheet's own pace`.

### Task 2: No idle mirror flips

**Files:** Modify `Villager.cs` (`Beat`, `Aside`); Test `VillagerMotionTest.cs`.

- [ ] Write `AVillagerAloneNeverTurnsAround`: in the post-game, go to the station at Midday, take a villager keeping a
  pose with no company and the courier far away; sample `Facing` every frame for 30 s at `timeScale` 8; it never
  changes.
- [ ] Run it: fails (it flips within a few beats).
- [ ] The breath and the glance keep the current facing (`Aside(pose, ant.Feet.x + ant.Facing * 8, ...)`); turning stays
  only in `Notice`, `Watch`, company talk and `Resume`.
- [ ] Run it: passes. Commit `fix(villagers): villagers keeping a pose no longer flip round on every beat`.

### Task 3: Jobs that end

**Files:** Modify `game/Assets/Scripts/Core/PlaceDef.cs` (`Person.Laps`, `Person.Then`, `Stop.Pile`, `Stop.Drops`),
`Ant.cs` (`SetDown`), `Villager.cs`; Test `game/Assets/Tests/PlayMode/VillagerJobsTest.cs` (new).

**Interfaces:**
- `public int Person.Laps` (0 = endless); `public Stop Person.Then`;
- `public Vector3[] Stop.Pile`, `public Vector3[] Stop.Drops` (`x, y` art px feet, `z` height in art px);
- `public GameObject Ant.SetDown(int side, Vector3 spot)` (the old `SetDown(int side)` becomes `SetDown(side, new
  Vector3(feet.x, feet.y, 0))`);
- `public int Villager.LapsDone`, `public int Villager.Piled` (loads left on the pile), `public int Villager.Dropped`;
- `internal static void Villager.Forget()` clears the progress map (tests, new game).

- [ ] Write `VillagerJobsTest` against a job built in the test (a `Person` with 2 laps on the square's walk map, pile and
  drop spots on walkable ground), added with `Villager.Add` to the post-game square at `timeScale` 8:
  - `AJobEndsAfterItsLaps`: after the laps, `LapsDone == 2`, the ant keeps `Then`'s pose at `Then.At`, and it stays
    there 20 s.
  - `ThePileShrinksAndTheDropsFill`: after each lap, `Piled == Laps - LapsDone`, `Dropped == LapsDone`, and the dropped
    load's position is `Art.World(spot, stand + spot.z)` for its spot.
  - `AJobRemembersItsPhase`: leave and re-enter the square in the same phase: `LapsDone`, `Piled`, `Dropped` are kept;
    change the phase and enter: all reset.
  - `TalkingMidJobKeepsTheLoads`: `Talk` then `Done` while carrying: total loads (pile + carried + dropped) is still
    `Laps`.
- [ ] Run them: fail (no `Laps`).
- [ ] Implement: `Villager.Add` reads progress `Progress[$"{place.Def.Id}/{def.Id}/{Game.Chapter}/{Game.Phase}"]`, lays
  `Pile.Length - done` loads and `done` drops, and with the laps done goes straight to `Then`. Leaving a `Carry` stop
  that has a pile destroys its top load object; leaving the drop stop lays the next drop (or nothing when `Drops` is
  null) and counts a lap; after `Laps` laps `Go` walks to `Then` and `Keep` holds it like a held pose.
- [ ] Run `VillagerJobsTest` and `VillagersTest`: pass. Commit `feat(villagers): carrying villagers work a job that
  ends, from a shrinking pile to their own drop spots`.

### Task 4: The eleven jobs

**Files:** Modify `game/Assets/Scripts/Core/Places.cs`; Test `VillagersTest.cs` (new `EveryJobAddsUp`).

- [ ] Write `EveryJobAddsUp`: for every person with `Laps > 0`: the round has a `Carry` stop with `Pile.Length == Laps`
  or no pile (Pip, the shopper), the drop stop's `Drops` is null or has `Laps` entries, every pile and drop spot's
  `(x, y)` is within the place's art, and `Then.At` is reachable (`Reaches`).
- [ ] Run it: fails only if a job is authored wrongly (it passes vacuously before any job: check it fails by giving
  Mia `Laps = 3` with no pile first).
- [ ] Author the jobs per the spec's table (Mia, porter, Baker at night, Baker in the bakery, fisher, salt worker,
  flower seller at dusk, farmhand, aphid herder, Pip, shopper); the flower seller's morning `lift` stop becomes
  `water`. Read each spot off a capture (temporary capture test, never committed): every drop sits on what it belongs
  on, no load floats or sinks.
- [ ] Run `VillagersTest` and the full PlayMode suite: all pass. Commit `feat(villagers): eleven villagers carry their
  loads where they belong and then settle`.

### Task 5: Record it

- [ ] `GAME-CONTEXT.md`: a decision (2026-12-04) for jobs, the pace and no idle flips.
- [ ] `docs/devlog/102-villager-kerja-selesai.md` (Bahasa) with before/after stills in `docs/devlog/img/102/`.
- [ ] Commit `docs(devlog): villagers work jobs that end`, push, PR with the `pr` skill.
