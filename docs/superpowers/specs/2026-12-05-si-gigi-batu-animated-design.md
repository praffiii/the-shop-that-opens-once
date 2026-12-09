# Si Gigi Batu, animated: every beat moves, and Satria and Arlo answer him

Date: 2026-12-09. Follows slice 3 of `2026-12-05-si-gigi-batu-design.md` (PR #22, "Si Gigi Batu comes"), and is built
on the branch `feat/postgame-gigi-animated`, stacked on it.

Approved by Praffi from the mock `docs/superpowers/specs/2026-12-05-si-gigi-batu-animated-mock-v6.html`, polished by
Neon (Antigravity Gemini 4 Neon) over six rounds. The mock is the reference for every beat: where this document and
the mock disagree, the mock wins, unless a line below says otherwise.

## Why

Praffi played slice 3 and found Si Gigi Batu stiff. He "suddenly appears", and nothing moves while he is there:

- the fin slides in with three wake frames and vanishes in one frame;
- the shadow slides in a straight line;
- the head jumps up, the jaws swap to their shut frame, and the tail plays four frames;
- the card pops in and out;
- Satria and Arlo stand still beside a megalodon.

A creature this large has to move like one, and the people on the jetty have to feel it. The mock rounds set the
standard:

- v2: overall polish;
- v3: the shadow and the card;
- v4: Satria and Arlo react to every beat;
- v5: Arlo's `startled` and `shield`;
- v6: Satria's `knocked`, `rise` and `shield`.

## Goals

Every beat plays as it does in mock v6, on the met path and on the away ("Lepas") path.

| Beat | Si Gigi Batu | Satria | Arlo (when there) |
|------|--------------|--------|-------------------|
| Fin (6 s) | The fin bobs on the swell and sinks smoothly, with its wake; an organic fish shadow swims under it | Leans forward and stares | `startled`, one step back, antennae up |
| Held breath (3 s) | The shadow swims on through the calm sea under the jetty; the float is nibbled, then pulled under | Freezes, slightly squashed | `talk`, then eases back wary |
| Bite | A splash as the float goes under | Jerked forward toward the sea | `startled`, then walks to the rod and hauls (`haul`) |
| Fight | The shadow lunges with the bar's fish | Dragged and digging in (`reel`), dust and sweat | Hauls behind Satria |
| Rise | The sea heaves, then bursts into a foam curtain; the head breaches diagonally, overshoots and settles, gills breathing, water dripping | Thrown back (`slip`), lands `knocked` | `startled`, far back |
| Eye | A dip through dark; the pupil narrows in 8 steps, the membrane rolls in 14; water runs down the brow; the frame breathes | | |
| Jaws | The jaws brace, then snap shut, with screen shake, a foam blast and gill mist | Jolts in `knocked` | Jolts in `startled` |
| Sink | The head dives diagonally; Father's hook comes free and swings on the line | `knocked`, `rise`, `idle`, the rod held clear | `talk` |
| Tail | The crescent tail swings up and slaps the sea: plumes, a thump shake, foam rings, spray over the jetty | `shield` | `shield` |
| Card | The card fades in and rises into place; the storm returns | `tired`, panting | Finishes talking, then calm |
| Lepas (away) | The line jerks hard and goes slack, Father's hook still on it; the shadow dives away | Recoils (`slip`), then `tired` | Brief `startled`, then silent and still |

## Non-goals

- No change to the rules: when he comes, the bite window, the Deep bar's numbers, `Catches`, the bait and the
  journal stay as slice 3 built them.
- No new subtitles or lines. Arlo's lines stay in his speech bubble, as in slice 3, not as the mock's subtitles.
- The tooth and the journal's gold page stay in slice 4.
- Raja Muara and ordinary fish are not re-animated. Their beats keep `shocked` and their current reactions.

## Anti-goals

- **Art made outside `ArtSource`.** Everything he is drawn from is exported from `game/ArtSource/`, never painted at
  runtime from scratch, and never AI-generated.
- **Hard cuts where the mock is smooth.** That includes a layer appearing or disappearing in one frame, a pose
  snapping without a spring, or the card popping.
- **A dark palette** (`ART.md`).
- **Breaking the scene's budget.** The fishing view must still hold its frame rate; the scene is drawn on the CPU.

## Constraints

- Unity 6.6, C#. `FishingScene` draws a 320 × 180 frame on the CPU, from a `Shot` that `FishingView` fills each
  frame.
- Art comes from `game/ArtSource/si-gigi-batu.js` (the creature) and `game/ArtSource/chars.js` (the cast). Both are
  exported with `python3 ArtSource/export.py <part>`, run from `game/`.
- `GAME-CONTEXT.md` records the decision, with its date. A devlog in Bahasa goes in `docs/devlog/`.
- The approved creature drawing (`2026-12-05-si-gigi-batu-art/`) stays the source of his look. The mock's `art.js` is
  Neon's extension of `si-gigi-batu.js`, with the same palette and shapes, now taking parameters.

## Approaches (considered)

**A. Bake every motion into frame strips.** `ArtSource` would export every motion as frames, and C# would only play
them, as now.
- For: the pipeline stays the same, and the C# stays small.
- Against: continuous motion (the swimming shadow, the fin sinking under a moving waterline, the tail's angle, the
  collar and wake) would need dozens of frames each and would still step. It could not match the mock.

**B. Hybrid: Praffi picked this.** The painted parts stay baked in `ArtSource`. The motion is computed in C# each
frame, as the mock computes it.
- Baked: the head and jaws, the eye, the fin's body, the tail lobe and the cast's poses.
- Computed in C#: position, sway, the waterline clip, the shadow field, foam, splashes and shake.
- For: it can match the mock exactly, because it runs the same functions.
- Against: more C#. The mock's shadow field, fin clip, collar and wake functions must be ported.

**C. Port the whole mock drawing to C#.** Rejected. Painting the creature at runtime breaks the rule that art is
drawn and exported in `ArtSource`.

## The design

### Reference kept in the repo

The mock's sources are copied from the scratchpad into `docs/superpowers/specs/2026-12-05-si-gigi-batu-animated-art/`,
so the port can be checked after the scratchpad is gone:

- `art.js`: the creature functions;
- `cast-new.js`: the new poses;
- `mock.src.html`: the timeline, springs, effects and poses per beat;
- `build.py`;
- the backdrops it uses.

The built `-v6.html` is committed as the approved mock. Earlier versions (v1 to v5) stay uncommitted.

### What is baked (ArtSource)

`si-gigi-batu.js` gains the mock's parameterised drawing from `art.js`, exported under `fish/` as strips. Each strip
is a row of equal frames with `{ w, h, frames, x, y }`, plus a `steps` array where frames stand for values:

- **`gigi_rise`:** the tall head, one frame per jaw value in the mock's shut steps
  `[-0.08, 0, 0.04, 0.14, 0.28, 0.45, 0.64, 0.82, 0.94, 1]`. Shut values 0, 0.04 and 1 also take each gill value in
  `[0, 0.35, 0.7, 1]`. `corner` (the line's end at the jaw) is listed per frame.
- **`gigi_collar`:** the wave wall the head breaches through, by boil step.
- **`gigi_fin`:** the shaded fin body, unclipped. The scene clips it at the live waterline as it sinks.
- **`gigi_eye`:** the eye, at pupil steps `[-0.06, 0, 0.12, 0.28, 0.48, 0.68, 0.85, 1]`, and then 14 membrane steps.
  The brow runnels are drawn by the scene.
- **`gigi_tail`:** the crescent lobe, at the angles the sink and slap pass through (the builder picks the count, so
  that a turn never steps more than about 1 px at the tip).
- **`gigi_wake`:** the leaving wake, by swell step.
- `gigi_shadow` goes. The shadow is computed (below).

`chars.js` gains:

- the v6 poses: Arlo's `startled` and `shield`, and Satria's `knocked`, `rise` and `shield`, with their frames, fps
  and `hand` points as in `cast-new.js`;
- the rig additions the poses need: `TORSO_RECLINE`, the optional part offsets in `rig()`, the `thick` and `hi` arm
  flags, `EYE.wideUp` and `EYE.squeeze`, and the `up` antennae.

Every addition is off by default, so every existing pose exports unchanged. That is checked by diffing the exported
sheets.

### What is computed (FishingScene)

These are ported from `art.js` and `mock.src.html`, as pure functions of time and the `Shot`:

- **The fish shadow field.** The curved swimming spine, swept pectorals and crescent tail come from
  `fishShadowField`. While he leaves, it is `leaveShadowField`. It is drawn with the mock's 4 × 4 Bayer dither, its
  edges fading with depth, and the sea's highlights and the lamp's reflections pass over it. It never reaches under
  the jetty's boards (y < 108).
- **The swim phase.** It must be continuous as his speed changes (`swimPhase`), so the wave never jumps.
- **The fin.** It is clipped at the moving waterline as it sinks, and its wake collapses with it.
- **The rise.** The pre-breach heave, the breach curtain, and the head's path from `headOffset`: a diagonal breach,
  an overshoot, a settle, a sway, the snap recoil and a diagonal sink. The collar boils and hands off to the wake.
  Drips fall from the snout. The gills vent after the snap.
- **The tail.** It pivots, clipped at the wavy waterline, then slaps: twin plumes, foam rings and spray mist across
  the jetty.
- **The eye cut.** It dips through dark (0.11 s to dark, 0.02 s held, 0.11 s out, and the same back), so the two
  frames never double-expose. The frame bobs about 1.6 px.
- **Screen shake.** On the jaw snap and the tail slap, through the shake `FishingView` already passes to
  `layers.Show`.
- **The line and the hook.** The line ends at the jaw corner while he is risen. The hook comes free at the sink
  without jumping, and swings on the slack line.

`Shot` replaces `Gigi (Layer, Frame, At)` with the values these functions need: his beat, its time, the fight's
offset and the calm. The builder shapes the fields.

### The beats (FishingView)

- **One time source.** `GigiPose` is driven by the time since each beat began, like the mock's `t`. The mock's
  timings are kept:
  - fin 0–6 s and breath 6–9 s, as now;
  - the met sequence's beats, from the rise: burst at 0.48, up at 2.05, eye in at 3.45 and out at 6.05, the brace at
    6.25, the snap from 6.45 to 6.69, the sink from 7.18 to 8.38, the tail from 8.20 (top at 9.15, down at 9.55, end
    at 10.22), the fade ending at 11.25, and the card at 11.35.
  - `GigiMet` becomes 12.15 s, up from 10 s: the coil (below) and then the mock's 11.35 s.
- **The win hands off through the coil.** The mock's fight ends with a 0.8 s coil (13.2 to 14 s): his swim slows
  from 7.6 to 4.2, the line dips 2 px and Satria strains hard. In the game the fight ends when the bar fills, at no
  set time, so the coil plays after the win, as the first 0.8 s of the Rising beat, and the rise's timings above are
  counted from its end. With it, the met sequence runs 12.15 s before the card. The swim phase is summed frame by
  frame from the beat's speed, not read from the mock's table of times, so it stays continuous whatever the fight's
  length. The bulge starts from wherever the lunge is when the bar fills.
- **The fight follows the player.** The mock scripts the fight (`fightPos`). In the game the shadow's lunge follows
  the bar's fish, as Raja Muara's drift does, with the mock's swim wave on top. Satria's "hard" pull comes from the
  bar being out of the zone.
- **Satria and Arlo.** Their poses come from the mock's `castPoses`, and their spring targets (lean, squash, step,
  Arlo's x, the rod's tension and angle) from its `castTargets`. These take over from `React` while Si Gigi Batu is
  the fish. The springs keep their current constants, as the mock baked them with `Spring.Step`.
  - Arlo walks to `HaulX` (158) at the bite and hauls through the fight. This replaces slice 3's call that Arlo does
    not haul: the approved mock shows him hauling.
  - Arlo's squash is new. `Shot` gains `ArloSquash`, defaulting to 1.
  - Without Arlo, only Satria plays.
- **The away path.** It plays the mock's "Lepas" when the fish gets away from the bar: the line jerks, the shadow
  dives away, Satria recoils (`slip`) and pants (`tired`), and Arlo is briefly startled, then silent. When the bite is
  missed, nothing was hooked: the float bobs back up on a slack line, the shadow dives away, Satria lets his rod down
  (`tired`, no recoil), and Arlo, wherever he got to, stops and stands silent. Both last the mock's Lepas length
  (about 2 s), and the storm then comes back over 2 s, as now. `GigiDive` stays 2.5 s.
  - **The line never snaps** (Praffi, 2026-12-09). The mock's snap becomes a hard jerk, then the line goes slack with
    Father's hook still on it, as `GAME-CONTEXT.md` keeps it fitted and he can come again.
- **The card.** It already fades in over 0.4 s and rises 4 px. It now also fades out over 0.4 s when dismissed, and
  still waits for Space or a click. The storm returns under it, as now.

### The sounds

The existing sounds play at their new times: `gigi_thrum` at the fin, `gigi_surge` at the breach, `gigi_jaws` at the
snap, and `dive` at the sink. There is one new sound: `gigi_slap`, the tail hitting the sea, synthesized in
`audio.js`.

## What is checked

- **EditMode/PlayMode tests in `SiGigiBatuTest`:**
  - at chosen times on the met path, the `Shot` has the mock's poses: `knocked` at 1.2 s and 7.0 s, `rise` at 8.0 s (counted from the coil's end),
    `shield` at 10.5 s and `tired` at 12 s; Arlo `haul` in the fight;
  - the away path ends with Satria `tired`;
  - the shadow field draws nothing above y = 108, and draws something when he is in the sea;
  - `GigiMet` runs 12.15 s before the card, and the rise's times are counted from the coil's end;
  - a missed bite plays the slack version, with no `slip`.
- **Export checks:**
  - each new strip's JSON has the frame count its steps imply;
  - the existing poses in `chars.png` are byte-identical before and after the port.
- **Captures against the mock.** A temporary PlayMode capture (never committed) is compared with the mock's frames at
  the same times, for each beat on both paths.
- **Frame time.** It is measured over the met sequence: the scene's draw stays within the current budget, or the
  shadow field is cached per frame of swim phase.
- **The full PlayMode suite.**

## Left to the builder

- The `Shot` fields, and how the ported functions are split between `FishingScene` and a new helper file, if it
  grows large.
- The tail's angle count and the collar's boil steps.
- Whether drips and spray reuse `FishingScene`'s particles or get their own.
- `gigi_slap`'s synthesis.
- How the fight's lunge maps from the bar.

## Calls I made (Praffi to check)

- **Arlo hauls in Si Gigi Batu's fight.** The approved mock shows it, so it overrides slice 3's call.
- **`startled` replaces `shocked` only in his beats.** Raja Muara's and ★ fish bites keep `shocked`. Swapping it
  everywhere would be a separate change.
- **His met sequence grows from 10 s to 12.15 s,** to fit the mock's timings, with its fight coil played after the
  win.
- **A missed bite plays a slack version of Lepas,** with no recoil, because nothing was hooked. The mock only shows
  a fish lost mid-fight.
- **Arlo's lines stay in his bubble,** not as the mock's subtitles, as the rest of the fishing view does.
- **The card still waits for a press,** and only gains a fade-out. The mock's card leaves on its own after about
  2.2 s, but every other card in the game waits for the player.
- **The mock's sources and the v6 HTML are committed** as reference, like slice 3's art folder.
