# Raja Muara rises (slice 2) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** On a clear post-game night, with Father's rod and Arlo on the jetty, Raja Muara bites after a held breath,
Satria and Arlo pull together on the mythic bar, and a full meter brings him up to give Father's brass hook back; an
empty meter lets him go till another clear night.

**Architecture:** `Catches` keeps the met mythics and the night he got away. `RajaMuara.Rises` answers whether he is
the next bite. `FishingView.Cast` checks it when each wait starts and branches into the encounter (held breath, bite,
fight, then the met sequence or the escape), reusing the bar, the gift card and Arlo's subtitle bubble. `FishingScene`
draws him from an exported strip, tinted where he is under the water, and stills the sea for the held breath.

**Tech Stack:** Unity 6.6, C#, NUnit PlayMode tests; art and sound in `game/ArtSource/` (JS, exported with
`python3 ArtSource/export.py <part>`).

**Spec:** `docs/superpowers/specs/2026-12-05-raja-muara-design.md` (slice 2 of "Built in slices"). Mock B:
`docs/superpowers/specs/2026-12-05-raja-muara-mock.html` (section 3, `makeKing`, `drawKing`, `frameAt`).

## Global Constraints

- Every asset is drawn or synthesized in code in `game/ArtSource/`, never AI-generated. `ART.md`: whole pixels, the kit's outlines.
- English in code, Bahasa in `Resources/Lang/id.json` (no trailing newline). Lines are the approved script, verbatim.
- Raja Muara is never a catch: no `Catches.Add`, no record, no size.
- No UI states his conditions.
- The hook goes into the bag in slice 3 ("whenever the post-game begins with Raja Muara met and no `hook` in the bag,
  the hook is put back" covers everyone who met him before slice 3).
- Tests are focused; the full PlayMode suite runs before the PR.

## Review Focus

1. Leaving (Esc) during the held breath must bring the music back and unfreeze the sea.
2. A condition failing during the wait (night turns to morning, Satria dozes) gives an ordinary bite, and the night is not spent.
3. The met sequence takes no input and cannot be left; the card waits for its own press.
4. A second cast after he got away bites an ordinary fish; the next clear night he rises again.
5. Dozing during the held breath must not land him as an AFK catch.

---

### Task 1: State and rules

**Files:** Modify `game/Assets/Scripts/Fishing/Catches.cs`, `game/Assets/Scripts/Fishing/RajaMuara.cs`,
`game/Assets/Resources/Lang/id.json`. Test: `CatchesTest.cs`, `RajaMuaraTest.cs`.

**Produces:**
- `public sealed class Mythic { public int MetDay; public int SeenAgain; }`
- `Catches.Met(string id) -> Mythic` (null if never met), `Catches.Meet(string id, int day)`,
  `Catches.EscapedDay -> int`, `Catches.Escape(int day)`. `State` gains `Dictionary<string, Mythic> Mythics`, `int EscapedDay`.
- `RajaMuara.Id = "raja_muara"`, `RajaMuara.Clear(WeatherMix) -> bool` (overcast, rain and fog all ~0),
  `RajaMuara.Rises(bool arloHere, bool dozing) -> bool`, `RajaMuara.Hush, Haul, Gaze, Kept, Laugh` (lines a-e),
  `RajaMuara.HookCard` (title, line, footer).

- [ ] Tests first:
  - `CatchesTest.AMythicMetAndANightEscapedAreKept`: `Meet("raja_muara", 12)`, `Escape(11)`, `Reload()` → `Met(..).MetDay == 12`, `EscapedDay == 11`.
  - `CatchesTest.AnOldKeyHasNoMemoriesAndNoRod` also asserts `Met("raja_muara") == null` and `EscapedDay == 0`.
  - `RajaMuaraTest.HeRisesOnlyWhenEveryConditionHolds`: with all held (post-game, Night, rod given yesterday and chosen,
    clear sky, Arlo, awake) `Rises` is true; then each one broken alone makes it false: chapter 7, Dusk, bambu chosen,
    rod given today, cloud, Arlo away, dozing, met, escaped tonight. Escaped yesterday: true again.
  - `RajaMuaraTest.AClearNightIsTheSkySeen`: `Clear(default)` true; `Clear(new WeatherMix(0,0,0,.2f))` false (fog);
    `Clear(new WeatherMix(.1f,0,0,0))` false (cloud rolling in).
  - `EveryMemoryLineHasItsIndonesian` extends to the five encounter lines and the hook card.
- [ ] Run them: fail (no such members).
- [ ] Implement. `Rises` reads `Sky.Now`.
- [ ] Run: pass. Commit `feat(postgame): the fishing journal keeps the mythics met and the night Raja Muara got away`.

### Task 2: Art and sound

**Files:** `game/ArtSource/fishing-view.js` (Raja Muara strip, the hook icon), `game/ArtSource/chars.js` (Arlo's `haul`),
`game/ArtSource/audio.js` + `export-sound.js` (`rumble`, `dive`; the hook's flight reuses `ting`). Exports under
`game/Assets/Resources/Art/`. Test: `RajaMuaraTest.cs`.

**Produces:**
- `fish/raja_muara.png`: 24 frames of `makeKing` laid in a row, frame = swim (0-3) + 4·eye (0 ahead, 1 at Satria, 2 shut)
  + 12·(hook gone). `fish/view.json` gains `"king": { "w", "h", "mouth": [x, y] }` (the brass hook's point, frame-local, top row 0).
- `fish/hook.png`: the mock's `HOOK` (11 x 14).
- `chars/arlo` pose `haul`: 2 frames, leaning forward, both hands out on the rod (the mock's `arloS` frames 0-1).
- `sound/rumble.ogg`, `sound/dive.ogg`.

- [ ] Test first: `RajaMuaraTest.HisArtAndArlosHaulAreExported`: the strip loads and is 24 frames wide by the JSON's
  size; `Ant.Cast["chars"]["arlo"]["poses"]["haul"]["frames"] == 2`; `Resources.Load<AudioClip>("Art/sound/rumble")` and `dive` exist.
- [ ] Run: fail. Port `makeKing` (verbatim colours `KC`, sizes `KL 84`, `KH 17`), add the pose and sounds, export
  (`fishing`, `cast`, `sound`). Run: pass. Commit `feat(postgame): Raja Muara, Father's brass hook, Arlo's haul and the deep sounds, drawn in code`.

### Task 3: The scene draws him

**Files:** `game/Assets/Scripts/Fishing/FishingScene.cs`. Test: `RajaMuaraTest.cs`.

**Produces (Shot fields):** `Vector2Int? King` (dx, top: his sprite's top row, mouth anchored at x 214 + dx, as the
mock's `MOUTH`), `int KingEye`, `bool KingHook`, `float? HookFly` (0-1, lip to hand), `bool HookHeld`, `bool Still`,
`bool LampOut`, `int? ArloX`.

- Under row 133 (`Water`) his pixels mix with the sea's colour, 0.76 / 0.86 on alternate rows (`drawKing`); foam where
  his body breaks the surface; the line runs from the tip to his mouth while the rod is bent.
- `Still`: the scene's clock and dt stop (the swell, ripples, plankton, striders, the dragonfly).
- `LampOut`: the lantern dark, no glow, no streak.
- The bar for `ReelKind.Mythic`: a 20 px dark silhouette (`#1f3550`) with a gold eye, head the way he swims; while
  `Warn`, the end he lunges for flashes.
- The hook flies on an arc 26 px high from his mouth to Satria's hand; held, it shows in his hand.

- [ ] Tests first (scene drawn directly, no view):
  - `StillHoldsTheSea`: two draws 0.5 s apart with `Still` give the same pixels; without it they differ.
  - `HeIsTheSeasColourUnderTheWater`: drawn with `King = (0, 114)` at night, a pixel of his above row 133 is his own
    colour and one below is not.
- [ ] Run: fail. Implement. Run: pass. Commit `feat(postgame): the fishing scene draws Raja Muara half under the water and holds the sea still`.

### Task 4: The encounter

**Files:** `game/Assets/Scripts/UI/FishingView.cs`, `game/Assets/Scripts/Core/Sound.cs` (`Hush`). Test: `RajaMuaraTest.cs`.

**Produces:** `Beat.Rising`, `Beat.Diving`; `FishingView.King -> bool` (he is the fish now); `Sound.Hush`.

- When the wait starts: `king = RajaMuara.Rises(arlo, dozing)`. The wait is drawn as usual; 3 s before the bite,
  `Rises` is asked again: false → an ordinary fish; true → the held breath: `Still`, `Sound.Hush`, the lamp flickers
  (`(int)(tau*6) % 5 == 0`), subtitle (a), no twitches, no LongWait line, idle held at 0.
- Bite: "!", a deep splash, the startled panel, `rumble`; a 3 s window; missed → escape.
- Fight: `ReelBar(ReelKind.Mythic)`; Arlo `haul` at x 158; subtitle (b).
- Met (9 s, no input): rise 0-1.6, gaze with (c) at 1.6, look at Satria from 1.9, blinks 2.8-3.0 and 3.4-3.6, the lip
  sparkles 4.0-4.4, the hook flies 4.4-5.3 with `ting`, Satria `inspect`, Arlo back at his place, he sinks from 5.6
  over 2.2 s with `dive` and (d). Then the gift card (`fish/hook`, `HookCard`), `Catches.Meet(Id, Game.Day)`.
- Escape (2.5 s): a heavy ring and `dive`, the line slack, Arlo `talk` with (e), `Catches.Escape(Game.Day)`.
- `Sound.Hush` off after the card or the escape, and whenever the view leaves Waiting for Ready or closes.

- [ ] Tests first (seed 4's first day clear today and tomorrow, Night, rod given yesterday):
  - `AClearNightRaisesHimAfterAHeldBreath`: the bite's fish is him on a mythic bar; before it, the scene is still,
    the music hushed and Arlo's whisper is (a).
  - `AFullMeterGivesFathersHookBack`: reeled in → `Rising`, then the card "Father's brass hook"; `Met` has today;
    no catch record; music back after the card.
  - `AnEmptyMeterLetsHimGoTillAnotherNight`: not reeled → `Diving`, `EscapedDay == Day`; the next cast's bite is ordinary.
  - `NightfallRaisesHimWithoutLeaving`: at dusk an ordinary bite (let go), then `Game.Phase = Night`, the next cast is him.
  - `LeavingTheHeldBreathBringsTheMusicBack`: Esc in the held breath → `Sound.Hush` false and the view closes.
- [ ] Run: fail. Implement. Run `RajaMuaraTest`: pass. Commit `feat(postgame): Raja Muara rises on a clear night and gives Father's brass hook back`.

### Task 5: Captures, docs, suite, PR

- [ ] Captures with a temporary test (not committed): the held breath, the pull with Arlo, the gaze, the hook in hand,
  the card, the escape; judged against mock B's frames.
- [ ] `GAME-CONTEXT.md` decision with the date; devlog 110 in Bahasa with the images in `docs/devlog/img/110/`.
- [ ] Full PlayMode suite; name every failure with its message.
- [ ] Push, PR with the `pr` skill (no review loop), link it.
