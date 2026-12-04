# Villager jobs: carrying that ends, loads that land where they belong

Date: 2026-12-04. Approach picked by Praffi: A (jobs with an end), with fixes 1 and 2 (no idle mirror flips, legs at the
sheet's pace).

## Why

Praffi finds the villagers "very weird", and named the main problem: they pace back and forth forever, taking a thing
from A to B, going back to A for the next, and the things they put down land on the ground where they happen to stop.
A recording of the square at morning shows Mia leaving her vegetable crate on the grass under the cherry tree, far
from her stall.

How it works today (`Villager.cs`, `Places.cs`):

- A round walks its stops forever. A stop with `Carry` lifts the load and carries it to the next stop. Leaving a `lift`
  stop without `Carry` calls `Ant.SetDown`, which leaves one load lying at the villager's feet, once
  (`setDown.ContainsKey`), however many trips follow. The pile at A never shrinks.
- 11 people carry: the fisher and the salt worker (coast), the porter (station), Mia, Pip, the Baker at night, the
  flower seller and the shopper (square), the farmhand and the aphid herder (orchard), and the Baker in his bakery.

Two smaller things Praffi also picked:

1. **Idle mirror flips.** Every 3 to 8 s a villager keeping a pose "glances over the shoulder" or "takes a breath"
   looking the other way: the sprite is mirrored at once, then back 1 to 2.5 s later. Every villager does it, with no
   in-between frame, so the village twitches left and right.
2. **Legs too fast.** Walk frames advance every `stride` px (3 for `walk`), so at `Ant.Speed` 56 px/s the legs run at
   about 19 frames a second while the sheet is drawn for 10 (`fps`).

## Goals

- A carrying job has an end: a visible pile at the pickup shrinks one load a trip; each load lands on its own spot at
  the drop, where it belongs (on the stall, stacked by the crates), or goes in through a door; with the pile empty the
  villager takes up one thing to do for the rest of the phase.
- The job's progress holds for the phase: walking out and back in shows the same pile and the same drops.
- A villager keeping a pose turns only toward something: the courier, their company, or their work's side.
- Villagers walk at their sheet's pace: `stride × fps` art px a second for the gait (walk 30, carryWalk 27, run 60),
  times their `Pace`.

## Non-goals

- Patrols that are meant to loop stay as they are: Captain Bram pacing the platform, Sam walking the lamps, the
  flower seller watering. Only rounds that carry or deliver become jobs.
- Satria's walk and speed do not change.
- No new character poses. New pile or stack art only if a load sprite stacked on itself does not read.
- The flowing post-game clock (project 3 part A) is not part of this; jobs only need to read the current phase.

## Anti-goals

- A load floating above or sunk into the art it stands on, or lying across a path.
- A villager standing still at the end with nothing to do, or walking into a wall to reach a drop.

## Approaches (considered)

- **A · Jobs with an end** (picked). Finite trips, a shrinking pile, designed drop spots, then one activity for the
  rest of the phase. Costs a hand-placed spot for every load, checked against captures.
- **B · No carrying.** Every carry round becomes a still activity or one trip through a door. Simplest, but the village
  stops looking at work.
- **C · Fix only where loads land.** Keeps the endless back and forth, the main complaint.

## The design

### Data (`PlaceDef.cs`)

- `Person.Laps`: how many times the round is walked before `Then`; 0 (default) keeps the round endless, as now.
- `Person.Then`: the `Stop` they keep after the last lap, for the rest of the phase (pose, facing, watch, away).
- `Stop.Pile`: at a `Carry` stop, the spots of the loads waiting there, `(x, y, height)` in art px, one taken per lap,
  last first. Its length is `Laps`.
- `Stop.Drops`: at the stop where the load is put down, the spot each lap's load lands on, in order; `(x, y, height)`,
  the height lifting it onto a stall or a stack. Null means the load is carried in (through a door, into the crates) and
  is gone.

A test checks every job: `Pile` and `Drops` have `Laps` entries, every spot is on the place's art (a drop's foot on a
walkable pixel or a stall's top), and `Then` can be reached.

### Behaviour (`Villager.cs`, `Ant.cs`)

- On entering the place a villager with a job draws the pile's remaining loads and the drops already made, from the
  progress kept for the phase (a static map from `place/person` to laps done, cleared when the phase or the chapter
  changes).
- Leaving a `Carry` stop takes the top load off the pile (the load sprite moves to the hand, as now). Leaving the drop
  stop puts the carried load on the next drop spot (`Ant.SetDown` takes the spot and its height), or, with no drops,
  it is gone.
- After the last lap the villager walks to `Then` and keeps it for the phase, with the usual beats.
- Walking, a villager's speed is its gait pose's `stride × fps × Pace` (a new `Ant.Strolls` flag the villager sets;
  Satria keeps `Speed`).
- Beats never mirror the sprite: the breath and the glance play their pose facing the way they already face. Turning
  stays for the courier coming by (`Notice`, `Watch`), company, and a stop's own facing.

### The jobs (positions are placed in the build, checked against captures)

| Who | Where, when | Laps | Pile at | Drops | Then |
|---|---|---|---|---|---|
| Mia | square, morning | 3 | crates by her door | on her vegetable stall | behind the stall, watching (shopkeeper) |
| Porter | station, morning–midday | 4 | sack pile in the yard | stacked by Helen's crates | idle by the stack, talking with Helen if near |
| Baker | square, night | 3 | flour sacks | into the bakery door (gone) | at the bakery door, turned away |
| Baker | bakery, morning | 3 | trays by the dough table | on the bread shelves | knead at the dough table |
| Fisher | coast, morning–midday | 3 | crates at the jetty's foot | on the fish rack | idle by the rack |
| Salt worker | coast | 3 (rake, rake, carry) | the sack raked up each lap | stacked by the salt store | sweep before the store |
| Flower seller | square, dusk | 3 | pots at her stall | into her door (gone) | at her door, turned away |
| Farmhand | orchard | 3 | apples gathered under the trees | into the crates (gone) | sit under the tree |
| Aphid herder | orchard | 1 | the pail at the pen | on Nora's steps | tend the pen |
| Pip | square, morning | 1 (both doors) | letters (no load) | slipped under doors | sit on the post office steps |
| Shopper | square, morning–midday | 1 (every stall once) | basket (carried throughout) | none | look at the flowers by the stall |

The flower seller's morning `lift` at her stall (no `Carry`) leaves a stray pot today; it becomes a `water` stop.

## What is checked

- Tests (EditMode or PlayMode as each needs, written first):
  - a job walks `Laps` laps and then keeps `Then`;
  - the pile shrinks and the drops fill, one per lap, on their spots and heights;
  - progress holds when the place is left and entered again in the same phase, and resets with the phase;
  - the data test above for every job;
  - a villager walking 1 s advances about `fps` frames of its gait;
  - a villager keeping a pose with no courier and no company never changes facing over 30 s of beats.
- Captures of each job's place before and after, compared by eye: every drop sits on what it belongs on.
- The full PlayMode suite.

## Left to the builder

- Exact spot coordinates and heights, read off captures.
- Whether a load stacked on itself reads as a pile; if not, a small pile sprite per load in `ArtSource/chars.js`.
