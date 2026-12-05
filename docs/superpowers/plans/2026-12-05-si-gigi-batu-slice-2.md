# Si Gigi Batu slice 2 · The tale and the bait Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task.
> Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:**
- On a day after the hook was fitted, Arlo tells Si Gigi Batu's tale once, after the first cast.
- While a fish is kept, the tackle box offers it as a sixth bait, "Whole fish".

**Architecture:**
- `Catches` keeps `ToldGigi`.
- `SiGigiBatu` gains the tale's lines and `TaleDue(arloHere, dozing)`.
- `FishingView.Cast` tells the tale where the memories are told, through a `TellTale()` modelled on `Tell()`.
- `Bait` gains `Ikan`, last in the enum:
  - `Catches.Bait` reads it as `Cacing` while no fish is kept;
  - the tackle box lists it only while a fish is kept;
  - `FishTable.Pool` treats it as `Cacing`;
  - its icon is drawn in `fishing-view.js`.

**Tech Stack:** Unity 6.6, C#, JS pixel art (`game/ArtSource`), NUnit PlayMode tests through the Unity MCP.

**Spec:** `docs/superpowers/specs/2026-12-05-si-gigi-batu-design.md`. The parts this slice builds:
- "Arlo's tale" and "The bait";
- "State" (`ToldGigi`, `Bait.Ikan`), `TaleDue`, "The tale";
- the lines table;
- the call on ordinary fish on a whole fish.

## Global Constraints

**The tale.** It is two talk-box lines. English is the key in code, and the Bahasa goes into `id.json`:
1. "Old fishermen say Si Gigi Batu only passes when the sea is angry and the tide runs highest, from dusk into the
   night." / "Kata nelayan tua, Si Gigi Batu cuma lewat kalau laut sedang marah dan air naik paling tinggi, dari
   senja sampai malam."
2. "Worms won't do for him. He wants a whole fish." / "Cacing tidak cukup buatnya. Dia mau ikan utuh."

**When the tale is due.** All of these hold:
- the post-game;
- Arlo here and Satria awake;
- `HookDay > 0` and `HookDay != Game.Day`;
- `!ToldGigi`.

It counts as told only after its last line, as the memories do, and Esc waits for it.

**The bait.**
- Its label is "Whole fish" / "Ikan utuh", without the kind. The spec's "Whole fish · {0}" does not fit: with six
  baits the label starts at x 240 and has 78 px. The approved mock's row says only "Ikan utuh". Praffi is told this
  at hand-over.
- `Bait.Ikan` is enum value 5 and comes last, so saved baits keep their numbers.
- For ordinary bites `FishTable` reads it as `Cacing`, and an ordinary bite never uses the kept fish up.

**Art.**
- The icon is `fish/tackle_ikan`, a 12×12 `grid` in `BAITS` in `game/ArtSource/fishing-view.js`, drawn in the `BC`
  palette.
- It is a small whole fish facing left, with an ink outline and an eye, in the style of the other bait icons.
- Export it with `python3 ArtSource/export.py fishing`, run from `game/`.

**Also in this branch.** Fix the order in the spec's list under "The fitting": `HookDay` is written first, then the
card and Arlo's line. This is a deferred minor from slice 1.

**Staging, test hygiene and the branch.**
- Staging and test hygiene are as in slice 1's plan. Never stage the temp capture tests.
- The branch is `feat/postgame-gigi-tale-bait`, cut from `main` (`9520536`).

## Review Focus

- **A kept fish is gone while "Whole fish" is chosen.** In slice 3 his bite eats it. The bait must read `Cacing`,
  never a choice that is not listed. Task 2 pins it in `CatchesTest.AWholeFishWithoutAKeptFishIsWorms`.
- **A saved bait from an older build.** Values 0–4 keep their meaning. This is pinned by the enum order and by the
  existing `GearPersists`.
- **The tackle box opened with "Whole fish" chosen.** The row's current slot must be the sixth, not an index off the
  end. Task 2 pins it in `TackleTest.TheWholeFishIsABaitWhileAFishIsKept`.
- **The journal's first-bait line for a fish first caught on a whole fish.** `Book` looks up
  `Tackle.Names["ikan"]`, so the name must exist. Task 2 pins it in
  `TheWholeFishIsABaitWhileAFishIsKept` by asserting `Tackle.Names` has `"ikan"`.
- **The tale and a memory on one day.** This cannot happen: memory 5 comes before the rod, the rod before Raja Muara,
  and he gives the hook. Nothing new is tested for it.

---

### Task 1: Arlo's tale

**Files:**
- Modify: `game/Assets/Scripts/Fishing/Catches.cs`: add `ToldGigi` to `State`, and the
  `public static bool ToldGigi` / `TellTale()` pair beside `Told` / `Tell`.
- Modify: `game/Assets/Scripts/Fishing/SiGigiBatu.cs`: add `public static readonly string[] Tale` with the two
  lines, and `public static bool TaleDue(bool arloHere, bool dozing)`.
- Modify: `game/Assets/Scripts/UI/FishingView.cs`: add `async Awaitable TellTale()` beside `Tell()`. In `Cast`, call
  `if (SiGigiBatu.TaleDue(arlo, dozing)) await TellTale();` right after the memory line.
- Modify: `game/Assets/Resources/Lang/id.json`, for the two lines.
- Test: `game/Assets/Tests/PlayMode/SiGigiBatuTest.cs`

**Interfaces:**
- Produces:
  - `Catches.ToldGigi`;
  - `Catches.TellTale()`;
  - `SiGigiBatu.Tale`;
  - `SiGigiBatu.TaleDue(bool, bool)`.
- `TellTale()` does these, in order:
  1. `Enter(Beat.Telling)`;
  2. `await talk.Say("Arlo", "arlo", line)` for each line;
  3. `talk.Close()`;
  4. `Catches.TellTale()`.

- [ ] **Step 1: Write the failing tests.**
  - `TheTaleIsDueTheDayAfterTheFitting`, a `[Test]` wrapped in `RajaMuaraTest.Saved`:
    - start the post-game at dusk, then `Catches.FitHook(Game.Day - 1)`;
    - `Assert.IsTrue(TaleDue(true, false))`;
    - each of these makes it false:
      - "not without Arlo": `(false, false)`;
      - "not while dozing": `(true, true)`;
      - "not on the fitting day": `FitHook(Game.Day)` on a fresh journal;
      - "not before the hook": `HookDay` 0;
      - "only in the post-game": `StartChapter(7, …)`;
      - "once": after `Catches.TellTale()`.
  - `TheTaleIsToldAfterTheFirstCast`, a `FishingTest.Run` with `Main.Auto = false`:
    - `Hooked()` and `Catches.FitHook(Game.Day - 1)`;
    - open, then `Until` the view is `Telling` with the talk box open;
    - `RajaMuaraTest.Through(main)`;
    - `CollectionAssert.AreEqual(SiGigiBatu.Tale, said)`, collected through `main.Talk.Said` as in
      `TheDaysFirstCastTellsAMemoryAndNothingBites`;
    - `Assert.IsTrue(Catches.ToldGigi)`;
    - `Until` the view is `Waiting`.
  - `TheTaleIsToldOnce`:
    - `Hooked()`, `FitHook(Game.Day - 1)` and `Catches.TellTale()`;
    - from the open until `Waiting`, the view never enters `Telling`.
  - `TheTaleFitsTheTalkBox`: as `EveryMemoryLineFitsTheTalkBox`, over `SiGigiBatu.Tale` in both languages.
  - Extend `EveryHookLineHasItsIndonesian` with the tale's lines.

- [ ] **Step 2: Run them and see them fail.**
  - Run `SiGigiBatuTest`.
  - Expected: a compile failure, because `TaleDue`, `Tale` and `TellTale` do not exist.

- [ ] **Step 3: Implement as in the Interfaces.**

- [ ] **Step 4: Run `SiGigiBatuTest` and `RajaMuaraTest` and see them pass.** Then do the test hygiene.

- [ ] **Step 5: Capture and check the result.**
  - Capture the tale's first talk box over the fishing view, in Bahasa.
  - Compare it with the talk box of a memory: same box, same pose.

- [ ] **Step 6: Commit.**
  - The message: `feat(postgame): Arlo tells the tale of Si Gigi Batu the day after the hook is fitted`.
  - The commit message ends with the `Co-Authored-By` line.

### Task 2: The whole fish as bait

**Files:**
- Modify: `game/Assets/Scripts/Fishing/FishData.cs`: `enum Bait { Cacing, Udang, Roti, Nasi, Lumut, Ikan }`.
- Modify: `game/Assets/Scripts/Fishing/Catches.cs`: the `Bait` getter returns `Bait.Cacing` while
  `S.Bait == Bait.Ikan && S.Kept == null`.
- Modify: `game/Assets/Scripts/Fishing/FishTable.cs`: `Pool` matches baits against `bait == Bait.Ikan ? Bait.Cacing
  : bait`.
- Modify: `game/Assets/Scripts/UI/Tackle.cs`:
  - `Choices(Baits)` is the five baits, plus `"ikan"` while `Catches.Kept != null`;
  - add `Names["ikan"] = "Whole fish"`.
  - `Current` and `Choose` keep working by enum index, because `Ikan` is last.
- Modify: `game/ArtSource/fishing-view.js`: add `BAITS.ikan`, plus `BC` keys for its colours if needed. Export it,
  which writes `game/Assets/Resources/Art/fish/tackle_ikan.png` and its `.meta`.
- Modify: `game/Assets/Resources/Lang/id.json`, for "Whole fish".
- Test: `game/Assets/Tests/PlayMode/CatchesTest.cs`, `FishTableTest.cs` and `TackleTest.cs`.

**Interfaces:**
- Produces `Bait.Ikan` and `Tackle.Names["ikan"]`. Slice 3 consumes `Catches.Bait == Bait.Ikan && Catches.Kept !=
  null`.

- [ ] **Step 1: Write the failing tests.**
  - `CatchesTest.AWholeFishWithoutAKeptFishIsWorms` (in `Fresh`):
    - `Keep("belanak")`, then `Bait = Bait.Ikan`, then `Assert.AreEqual(Bait.Ikan, Catches.Bait)`;
    - `Keep(null)`, then `Assert.AreEqual(Bait.Cacing, Catches.Bait)`;
    - `Reload()` with a key saved as Ikan with no kept fish gives `Cacing`.
  - `FishTableTest.AWholeFishDrawsAsWorms`: for every phase, rain or not, and afk or not,
    `CollectionAssert.AreEqual(Pool(Cacing, …), Pool(Ikan, …))`.
  - `TackleTest.TheWholeFishIsABaitWhileAFishIsKept`:
    - with no kept fish, the box shows 5 bait slots;
    - Esc, then `Catches.Keep("belanak")`, then reopen;
    - 6 bait slots;
    - `Catches.Bait = Bait.Ikan` before the reopen gives a picked label of `Lang.T("Whole fish")`;
    - `Assert.IsTrue(Tackle.Names.ContainsKey("ikan"))`.
  - In `EveryWordFitsTheBoxInBothLanguages`, add `Catches.Keep("belanak")` and `Catches.Bait = Bait.Ikan`, so the
    longest bait row is checked.

- [ ] **Step 2: Run them and see them fail.**
  - Run `CatchesTest`, `FishTableTest` and `TackleTest`.
  - Expected: a compile failure, because `Bait.Ikan` does not exist.

- [ ] **Step 3: Draw the icon and export.**
  - Draw it, then run `python3 ArtSource/export.py fishing` from `game/`.
  - Expected: `tackle_ikan.png` written, and `git status` shows no other art changed. If other art changed, restore it
    and find out why.

- [ ] **Step 4: Implement the C# as described in Files.**

- [ ] **Step 5: Run `CatchesTest`, `FishTableTest`, `TackleTest` and `FishingTest` and see them pass.** Then do the
  test hygiene.

- [ ] **Step 6: Capture and check the result.**
  - Capture the tackle box with a kept fish and "Whole fish" chosen, in Bahasa.
  - Judge it against the mock's bait wording and the other icons' style.

- [ ] **Step 7: Commit.**
  - The message: `feat(postgame): a kept fish is offered as a whole-fish bait in the tackle box`.

### Task 3: Docs, the whole suite and the PR

- [ ] **The spec fix.** Correct the order in the list under "The fitting" in
  `2026-12-05-si-gigi-batu-design.md`.
- [ ] **The devlog.** Write `docs/devlog/115-kisah-dan-umpan.md` in Bahasa, with captures in `docs/devlog/img/115/`.
  Do not update the README index.
- [ ] **The decision.** Add a `GAME-CONTEXT.md` decision, "Part C's second slice, the tale and the bait, as built",
  which also records the label without the kind.
- [ ] **The full PlayMode suite.** Move the temp tests out first and back afterwards.
  - Expected: every test passes.
- [ ] **Commit, push and open the PR.**
  - Commit `docs(postgame): the tale and the bait, devlog 115 and its decision`.
  - Push.
  - Review the whole branch with one Opus reviewer.
  - Open the PR with `mcp__t3-code__pull_request_create`, its body written with the `pr` skill.
