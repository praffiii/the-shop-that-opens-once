# Fishing reel: the catch bar, Satria's face and a jetty that reacts

Date: 2026-12-03. Status: draft for approval.
Builds on `2026-12-03-jetty-fishing-core-design.md` and the `Fishing at Arlo's jetty` decisions in `GAME-CONTEXT.md`.
Reference mock: `docs/superpowers/specs/2026-12-03-fishing-reel-mock.html` (open it in a browser; the chips pick the time, the fish and each panel).

## Why

Praffi played the jetty and found the reel boring whenever they are not AFK: a common fish is one press of Space, a ★ fish is
holding and letting go with little to watch. Fishing is the game's chill side activity, so the fix is not difficulty. It
is something to do with your hands while a fish fights, and a scene that answers it: Satria's face when the float goes
under, the fish alive on the line, Satria and Arlo moving with the pull. AFK stays exactly as it is.

## Goals

- Every fish Praffi answers is reeled with a vertical catch bar, as in the fishing games they had in mind.
- Commons stay easy: most are landed on the first try with no skill.
- ★ fish ask for attention but stay fair: a quick, darting fish, a smaller zone.
- A comic panel of Satria's face marks the moments that matter, and only those.
- The fish, Satria and the company move: nothing stands frozen while a fish fights.
- The bar is built so the mythics (project 3) plug into it with their own settings and their own encounter.

## Non-goals

- No change to AFK fishing: dozing still answers the bite by itself and lands commons with no bar.
- No change to casting, waiting, the bite window, the tag or the line after a catch, release, K to keep, or the journal.
- No rewards, upgrades, rod stats or difficulty settings. Rod and float stay cosmetic.
- The mythics' encounters themselves (Si Gigi Batu's breach, the wave, the gaze) are not built here; they come with
  project 3. This document fixes how the bar treats them so project 3 does not have to change it.

## Anti-goals

- Fishing turning into work: a common fish that needs skill, or a ★ fish lost so often it stops being fun.
- Screen spam: a panel on every catch, panels stacking, or the bar crowding the scene.
- Stiffness: a fish that slides as a rigid sprite, or Satria and Arlo standing still while something huge pulls.

## Approaches considered

1. **A vertical catch bar (picked by Praffi).** A column beside the scene with a zone Satria controls (hold to raise it,
   let go and it sinks) and the fish moving in it; the catch meter fills while the fish is in the zone and drains while
   it is out. It is the familiar fishing-game shape, works with the single key the game already uses, and scales from
   an easy common to a mythic by settings alone.
2. **Keep the hold-and-let-go tug-of-war and dress it up.** Least work, but the play stays the same and the play was the
   complaint.
3. **Timed presses (a ring closing on a mark).** Active, but it turns fishing into a rhythm test, which fights the calm.

Praffi chose 1 and approved it in the mock after six rounds of changes (easier, fewer panels, a living fish, reacting
characters, a bigger mythic, the shark's slanted gaze).

## The bar

Drawn in the fishing view's own 320x180 art pixels (the view and the mock share that size), on the right of the scene
clear of Satria and the float: a frame at x 238, y 22, 21x76, with the fish column (10x68) and the catch meter (3x68)
inside it. It slides in when the fight starts and out when it ends.

- **Control.** Holding Space, or the mouse button, pushes the zone up; letting go lets it sink. It has weight: velocity
  `+150 px/s²` while holding, `-120 px/s²` while not, damped by `exp(-2.5·dt)`, capped at `±60 px/s`; it stops dead on
  the floor and bounces back a little off the top (`-0.2×` velocity). This is the same `Holding` the
  view already reads.
- **The fish in the column.** It picks a new target every `every` seconds, within `reach` px of where it is, and eases
  toward it at `rate`. A darting fish (chance `dart` per pick) jumps for the top or the floor instead. The fish drawn in
  the column is the mock's 9x5 fish icon, grey-blue for a common and red for a ★ fish, facing the way it moves (a
  species' own sprite is too wide for the 10 px column).
- **The catch meter.** Starts at 45%. While the fish's middle is inside the zone it fills by `dt / fill`; outside it
  drains by `dt / drain`. Full lands the fish; empty loses it.

| | zone (px of 68) | fill (s to full) | drain (s to empty) | rate | reach (px) | dart | new target every (s) |
|---|---|---|---|---|---|---|---|
| Common | 34 | 1.3 | 9 | 0.9 | 14 | 0 | 1.2–2.2 |
| ★ fish | 24 | 2.4 | 5 | 2.2 | 30 | 0.25 | 0.7–1.5 |
| Mythic (project 3) | 30 | 5 | 10 | 1.1 | 16 | 0 | 1.2–2.2, plus a lunge every 2.6–4.2 s |

A mythic's lunge is warned 0.8 s ahead: an arrow on the column and a red blink on its frame show which way it will
throw itself, then it rushes four times as fast for 0.9 s. In the column a mythic is a plain silhouette, never its
sprite.

What a lost fish costs is unchanged: nothing. A common that slips away goes quietly (no panel, no line from Arlo); a ★
fish lost gets the disappointed panel and Arlo's existing joke (`JettyMoment.LostRare`).

This revises the decision "The reel is mixed": a common is no longer one press that never gets away. With the settings
above it lands in under two seconds if kept in the zone, and slipping away takes at least four seconds with the
fish out of the zone the whole time (the meter starts at 45% and drains over nine).

## Satria's face: the comic panels

A burst panel (104x76 art pixels, a jagged comic outline in the mood's two tones, Satria's face up close inside it),
its tail pointing down at Satria's cap. It pops in (scale 0.5 → 1.15 → 1), holds, and shrinks out.

| Panel | When | Shown for |
|---|---|---|
| Kaget (startled) | every bite while Satria is awake, the moment the float goes under | 1.4 s, shaking for the first 0.4 s, with two sweat drops |
| Senang (glad) | the first catch of a species | 1.8 s, bobbing |
| Takjub (amazed) | every ★ catch | 1.8 s, bobbing |
| Kecewa (let down) | a ★ fish (or a mythic) lost | 1.8 s |

Never more than one panel at a time; a new one replaces the old. None while Satria dozes. A plain repeat catch of a
common gets no panel, only its rising line, so a long session stays quiet. The panels draw no words (the world draws
only English text, and a face needs none). The faces are drawn from scratch in `game/ArtSource/` like every sprite,
four moods for Satria.

## A living fish

- **During the fight** the fish is seen under the water near the float as a dark silhouette that swims: its body bends
  in a wave from head to tail, it faces the way it moves, and it follows the bar's fish (up the column is toward the
  jetty). Every few seconds it leaps clear of the water along its path and falls back with a splash.
- **Lifted out**, it hangs from the line by its mouth and swings like a pendulum, pushed by every jerk of the rod, and
  kicks in bursts that curl its body.
- **Held up** with its tag, it flops in Satria's hand now and then instead of lying still.

All three draw the species' existing sprite bent or rotated per pixel, so no new fish art is needed.

## Satria and the company react

Satria, and Arlo when he is the company, are moved by springs (lean, squash and a step forward or back) rather than set
in place, so every pull reads in their bodies, and they use poses that already exist where they can.

| Moment | Satria | Arlo |
|---|---|---|
| Bite | jolts forward a little | a ★ bite: `shocked`, leaning back |
| Fight | leans back, rocks with each pull, steps forward when the fish runs; strain ticks and sweat | watches; leans with Satria |
| Landing | the rod snaps up, Satria rocks back | a ★ catch: `cheer` |
| Tag | `inspect`, the fish flopping in his hand | `cheer` |
| Lost | `tired` for a moment, then idle | idle |

Dust puffs from Satria's feet when he steps hard. A visitor other than Arlo keeps their idle; only Arlo reacts.

**Poses.** Satria (`courier`) already has every pose this needs. Arlo needs `shocked` added to his list in
`game/ArtSource/chars.js` (the pose itself is drawn for any body) and his frames exported again. Project 3 adds Arlo's
`run`, `reel` and `crouch` the same way for the mythics.

## The mythic, for project 3

The bar above is final for the mythics; their encounters are built in project 3 from the mock, which shows Si Gigi
Batu end to end: a held breath before the bite (the rain stops, the sea goes still), the fight with warned lunges and
Arlo running in to pull with Satria, then the breach (the water bulges, he launches, hangs at the top in slow motion,
crashes down with a flash, a wall of water and a wave that sweeps the jetty and knocks both of them down), the gaze
(he lifts his head beside the jetty at a slant, snout toward Satria, his body diving away under the water, the eye
panel open), and he leaves with Daniel's hook still in his jaw. Satria uses `slip`, `tumble`, `balance`, `crouch`,
`sit` and `moved` through it. Lore stays as decided: Si Gigi Batu comes only to Daniel's brass hook on Daniel's rod, in
a storm at high tide; mythics are met, never landed.

## Constraints

- All art and sound are made in code under `game/ArtSource/` and exported into `game/Assets/Resources/Art/`; no AI art.
- Pixel art at the view's 320x180 art pixels, under `ART.md` (no dark palette for scary).
- Fishing never calls `MovePhase`, never marks a flag and never saves a checkpoint.
- UI text goes through `Lang` and `id.json`; the bar and panels draw no text.
- The existing fishing tests keep passing, updated where they drove the old tug-of-war.

## Left to the builder

- Where the bar's step lives (a small plain class the view calls each frame is the natural seam, so a test can drive it
  without the scene) and how the per-pixel bend and rotation are drawn into `FishingScene`'s screen.
- Which existing sounds mark the fight (the mock suggests `reel` while the fish is in the zone, `reel_fast` on a dart,
  `snap` on a loss) and whether a new one is needed.
- The panel faces' drawing, matched to the mock's.
- The spring constants, tuned by eye against the mock.

## Calls made in this document (not asked)

- The mythic encounters are designed here but built in project 3, as `GAME-CONTEXT.md` already places them.
- A common can now slip away, quietly, as it does in the mock Praffi approved.
- The mock is kept beside this document so the plan and the build can be checked against it.
