# Si Gigi Batu slice 1 · The hook fitted Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task.
> Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The first time a cast's float lands with Father's rod chosen and the brass hook in the bag, the fitting card
shows and Arlo says the line. From then on, Father's rod carries the hook in the tackle box.

**Architecture:**
- `Catches` keeps `HookDay`, the day the hook was fitted (0 while it is not).
- A new static class `Fishing/SiGigiBatu.cs` holds the rule `FitDue` and the copy, as `RajaMuara.cs` does for part B.
- `FishingView.Cast` plays the fitting where the memory step plays, after the plop and before `Tell()`. It is skipped
  in the session in which Raja Muara gave the hook back.
- `Tackle` puts `fish/hook_small` over Father's rod slot and changes its label once the hook is fitted.

**Tech Stack:** Unity 6.6, C#, NUnit PlayMode tests through the Unity MCP.

**Spec:** `docs/superpowers/specs/2026-12-05-si-gigi-batu-design.md`: "The hook fitted (mock A)", "State",
`FitDue`, "The fitting", the lines table, and calls 1 and 2. The mock is
`docs/superpowers/specs/2026-12-05-deep-sea-hook-mock.html`, option A.

## Global Constraints

**Copy.** English is the key in code, and the Bahasa goes into `game/Assets/Resources/Lang/id.json`:

| Text | English | Bahasa |
|---|---|---|
| Card title | Brass hook fitted | Kail kuningan dipasang |
| Card line | Tied back on Father's old rod, as it used to be. | Diikat lagi di joran tua Ayah, seperti dulu. |
| Card footer | Father's rod reaches the deep sea now | Joran Ayah kini bisa ke laut dalam |
| Arlo | There, now it's whole. With that hook your father used to reach the deep sea. | Nah, sekarang lengkap. Dengan kail itu ayahmu dulu sampai ke laut dalam. |
| Tackle label | Father's rod · brass hook | Joran Ayah · kail kuningan |

**The fitting.**
- The card's icon is `fish/hook`.
- Arlo speaks (`Speak`) only when he is there (`arlo`), and his line starts as the card rises.
- `HookDay` is written before the card, so quitting the game on the card still counts the hook as fitted.
- It plays once, ever, and is kept across New Game, as `RodDay` is.

**Staging.**
- Stage named files only.
- Never stage these:
  - `docs/The_Shop_That_Opens_Once_*.pdf` and `docs/laporan-*.pdf`;
  - devlogs 89–91;
  - `docs/superpowers/specs/2026-12-03-fishing-25d-mock.html`;
  - `game/Assets/Tests/PlayMode/MuaraStillsTest.cs`, `MuaraSceneTest.cs` and their `.meta` files;
  - `.superpowers/` and `.playwright-mcp/`.

**Test hygiene.**
- After every test run:
  `git checkout game/ProjectSettings/ProjectSettings.asset; rm -rf game/Assets/InitTestScene*`.
- Never edit Unity files while a test job runs.
- Move the temp capture tests out of `Tests/PlayMode` before a full suite run, and back afterwards.

**Branch.** `feat/postgame-hook-fitted`, cut from local `main`, which holds the design commit `43fe3af`.

## Review Focus

- **The hook given back tonight.** In the session where Raja Muara gives the hook back, later casts show no fitting
  card. The next session shows it. This is pinned in Task 2 by extending `AFullMeterGivesFathersHookBack`.
- **Another rod chosen.** If Satria fishes with the bamboo rod while the hook is in the bag, nothing is fitted. The
  first session on Father's rod fits it. This is pinned in Task 2 by `AnotherRodFitsNothing`.
- **A quit on the card.** `HookDay` is already saved, so a retry of the session shows no second card. This is pinned in
  Task 2 by `TheHookIsFittedOnlyOnce`, which starts with `HookDay` set.
- **The longest label in Bahasa.** "Joran Ayah · kail kuningan" fits the tackle card. This is pinned in Task 3 by
  `EveryWordFitsTheBoxInBothLanguages`, with the hook fitted in its setup.
- **A save written by an older build.** It has no `HookDay`, so it reads as 0: not fitted. Newtonsoft's default needs
  no code, so nothing new is tested.

---

### Task 1: The rule and the state

**Files:**
- Create: `game/Assets/Scripts/Fishing/SiGigiBatu.cs`
- Modify: `game/Assets/Scripts/Fishing/Catches.cs`: add `HookDay` to `State`, and `HookDay` / `FitHook(int day)`
  beside `RodDay` / `GiveRod`.
- Modify: `game/Assets/Resources/Lang/id.json`: the five lines above.
- Create: `game/Assets/Tests/PlayMode/SiGigiBatuTest.cs`
- Modify: `game/Assets/Tests/PlayMode/RajaMuaraTest.cs`: make `Saved(Action)` and `Through(Main)` `internal static`, so
  that `SiGigiBatuTest` can use them.

**Interfaces:**
- Produces:
  - `Catches.HookDay` (int: 0 while not fitted);
  - `Catches.FitHook(int day)` (sets it and writes);
  - `SiGigiBatu.FitDue` (bool);
  - `SiGigiBatu.FitCard`: `(string Title, string Line, string Footer)` =
    `("Brass hook fitted", "Tied back on Father's old rod, as it used to be.", "Father's rod reaches the deep sea now")`;
  - `SiGigiBatu.Fitted` = Arlo's line;
  - `SiGigiBatu.HookedRod` = `"Father's rod · brass hook"`.

- [ ] **Step 1: Write the failing tests** in `SiGigiBatuTest`.
  - `TheHookIsFittedOnceOnFathersRod`, a `[Test]` wrapped in `RajaMuaraTest.Saved`.
    - `Ready()` does four things:
      - `Catches.Raw = null`;
      - `Game.StartChapter(Game.PostGame, Phase.Night)`;
      - `Catches.GiveRod(Game.Day - 1)`;
      - `Game.Bag.Add(RajaMuara.Hook)`.
    - Then `Assert.IsTrue(SiGigiBatu.FitDue)`.
    - Then `Breaks(what, change)`: `Ready()`, then `change()`, then `Assert.IsFalse(SiGigiBatu.FitDue, what)`, for:
      - "only in the post-game": `Game.StartChapter(7, Phase.Night)`;
      - "only on Father's rod": `Catches.Rod = "bambu"`;
      - "only with the hook": `Game.Bag.Remove(RajaMuara.Hook)`;
      - "only once": `Catches.FitHook(Game.Day - 1)`.
  - `EveryHookLineHasItsIndonesian`, as `EveryMemoryLineHasItsIndonesian` does it:
    - set `Lang.Current = 1` and clear `Lang.Missing`;
    - call `Lang.T` on the three `FitCard` parts, `Fitted` and `HookedRod`;
    - `CollectionAssert.IsEmpty(Lang.Missing)`.

- [ ] **Step 2: Run them and see them fail.**
  - Run `run_tests` (PlayMode) filtered to `SiGigiBatuTest`.
  - Expected: a compile failure, because `SiGigiBatu` and `Catches.FitHook` do not exist yet.

- [ ] **Step 3: Implement.**
  - `FitDue` holds when all of these hold:
    - `Game.Chapter == Game.PostGame`;
    - `Catches.Rod == FishData.FathersRod`;
    - `Game.Bag.Contains(RajaMuara.Hook)`;
    - `Catches.HookDay == 0`.
  - Give each member of `SiGigiBatu` a doc comment in the voice of `RajaMuara.cs`.
  - Add the five `id.json` entries beside the part B ones.

- [ ] **Step 4: Run them and see them pass.**
  - Run the same filter.
  - Expected: 2/2 pass.
  - Then do the test hygiene.

- [ ] **Step 5: Commit.**

  ```bash
  git add game/Assets/Scripts/Fishing/SiGigiBatu.cs game/Assets/Scripts/Fishing/SiGigiBatu.cs.meta \
    game/Assets/Scripts/Fishing/Catches.cs game/Assets/Resources/Lang/id.json \
    game/Assets/Tests/PlayMode/SiGigiBatuTest.cs game/Assets/Tests/PlayMode/SiGigiBatuTest.cs.meta \
    game/Assets/Tests/PlayMode/RajaMuaraTest.cs
  git commit -m "feat(postgame): the fishing journal keeps the day Father's brass hook is fitted"
  ```

  The commit message ends with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.

### Task 2: The fitting moment

**Files:**
- Modify: `game/Assets/Scripts/UI/FishingView.cs`:
  - a session field `bool gaveHook`, reset in `Show`;
  - `Encounter()` sets it right after `RajaMuara.KeepHook()`;
  - a new `async Awaitable Fit()` beside `Tell()`;
  - in `Cast`, `if (!gaveHook && SiGigiBatu.FitDue) await Fit();` goes just before
    `if (RajaMuara.MemoryDue(arlo, dozing)) await Tell();`.
- Modify: `game/Assets/Tests/PlayMode/SiGigiBatuTest.cs` and `RajaMuaraTest.cs`, for the extension below.

**Interfaces:**
- Consumes the members of Task 1.
- Produces `FishingView.Fit()` (private).
- `Fit()` does these, in order:
  1. `Enter(Beat.Telling)`, so no fish comes and Esc waits;
  2. `Catches.FitHook(Game.Day)`;
  3. `if (arlo) Speak(SiGigiBatu.Fitted)`;
  4. `await ShowGift("fish/hook", title, line, footer)`.
- `Cast` then goes on as now: to the memory step, then the wait.

- [ ] **Step 1: Write the failing tests** in `SiGigiBatuTest`. Each is `FishingTest.Run(..., memory: true)`. A shared
  `Hooked()` setup does three things:
  - `Catches.GiveRod(Game.Day - 1)`;
  - `Catches.Meet(RajaMuara.Id, Game.Day - 1)`;
  - `RajaMuara.KeepHook()`.

  The tests:
  - `TheFirstCastFitsTheHook` (`Main.Auto = false`):
    - `Hooked()`, then `FishingTest.Open(main)`;
    - `Until(() => main.Fishing.Gift == "Brass hook fitted")`;
    - `Assert.AreEqual(Game.Day, Catches.HookDay)`, because it is written before the card;
    - `Assert.AreEqual(SiGigiBatu.Fitted, main.Fishing.Line)`, because Arlo is there in `FishingTest`;
    - `Assert.AreEqual(FishingView.Beat.Telling, main.Fishing.State)`;
    - `Press(Key.Space)`, then `Until` the state is `Waiting`.
  - `TheHookIsFittedOnlyOnce`:
    - `Hooked()`, then `Catches.FitHook(Game.Day - 1)`, then open;
    - count frames with `main.Fishing.Gift != null` until `Waiting`;
    - `Assert.AreEqual(0, gifts)`;
    - `Assert.AreEqual(Game.Day - 1, Catches.HookDay)`.
  - `AnotherRodFitsNothing`:
    - `Hooked()`, then `Catches.Rod = "bambu"`, then open;
    - until `Waiting`, with no gift;
    - `Assert.AreEqual(0, Catches.HookDay)`.
  - Extend `RajaMuaraTest.AFullMeterGivesFathersHookBack`:
    - after the hook card is pressed away, press Space for another cast;
    - wait until `Waiting`, with `main.Fishing.Gift` never `"Brass hook fitted"` on the way;
    - `Assert.AreEqual(0, Catches.HookDay, "fitted next session, not tonight")`.

- [ ] **Step 2: Run them and see them fail.**
  - Run the `SiGigiBatuTest` and `RajaMuaraTest.AFullMeterGivesFathersHookBack` filters.
  - Expected: `TheFirstCastFitsTheHook` fails, timing out on its `Until`, because no card ever shows.
  - `TheHookIsFittedOnlyOnce`, `AnotherRodFitsNothing` and the extended test pass already. They guard against what
    the change could break.
  - Then do the test hygiene.

- [ ] **Step 3: Implement `Fit()` and the two hooks into `Cast` and `Encounter` as described in the Interfaces.**

- [ ] **Step 4: Run them, and the whole of `RajaMuaraTest`, and see them pass.** Then do the test hygiene.

- [ ] **Step 5: Capture and check the result.**
  - Use the temp `MuaraStillsTest` (never committed) to capture the fitting card over the fishing view at dusk, with
    Arlo's bubble.
  - Compare it with mock A's moment image. Judge it by the mock.

- [ ] **Step 6: Commit.**
  - The files: `FishingView.cs`, `SiGigiBatuTest.cs` and `RajaMuaraTest.cs`.
  - The message: `feat(postgame): Father's brass hook is tied back on his rod the first time Satria fishes with both`.

### Task 3: The hook on the tackle slot

**Files:**
- Modify: `game/Assets/Scripts/UI/Tackle.cs`, in `Refresh`:
  - while `Catches.HookDay > 0` and the slot is the Rods row's `FishData.FathersRod`, add a `Look.Picture("hook", slot,
    Art.Sprite(Art.Texture("fish/hook_small")))`, placed where mock A's `a-after-crop` shows it;
  - the picked label for that rod reads `SiGigiBatu.HookedRod` instead of `Names["ayah"]`.
- Modify: `game/Assets/Tests/PlayMode/TackleTest.cs`.

**Interfaces:**
- Consumes `Catches.HookDay` and `SiGigiBatu.HookedRod` from Task 1.

- [ ] **Step 1: Write the failing tests** in `TackleTest`.
  - `FathersRodCarriesTheHookOnceFitted`:
    - `Catches.GiveRod(Game.Day)`, then open the tackle box;
    - `Assert.IsNull` on a child named `"hook"`;
    - Esc;
    - `Catches.FitHook(Game.Day)`, then reopen and wait one frame;
    - exactly one child named `"hook"`, whose sprite's texture name is `hook_small`;
    - one `Text` reads `"Father's rod · brass hook"`;
    - Esc.
  - In `EveryWordFitsTheBoxInBothLanguages`, add `Catches.FitHook(Game.Day)` after its `GiveRod`, so the longest label
    is the hooked one.

- [ ] **Step 2: Run `TackleTest` and see the new test fail.**
  - Expected: no `"hook"` child.
  - The fit test fails if the Bahasa label is too wide; otherwise it passes.

- [ ] **Step 3: Implement.**
  - If the fit test fails, give the label its room by moving it, never by shortening the approved copy.

- [ ] **Step 4: Run `TackleTest` and see it pass.** Then capture the tackle box and compare it with mock A's "after"
  image. Then do the test hygiene.

- [ ] **Step 5: Commit.**
  - The files: `Tackle.cs` and `TackleTest.cs`.
  - The message: `feat(postgame): the tackle box shows Father's rod carrying the brass hook`.

### Task 4: Docs, the whole suite and the PR

- [ ] **The devlog.** Write `docs/devlog/114-kail-dipasang.md` in Bahasa, in the shape of devlog 112, with captures
  in `docs/devlog/img/114/`. Do not update the README index.
- [ ] **The decision.** Add a `GAME-CONTEXT.md` decision, "Part C's first slice, the hook fitted, as built", before
  "**Carried over from the Godot build**".
- [ ] **The full PlayMode suite.**
  - Move the temp tests out first and back afterwards.
  - Expected: every test passes. Write the count in the devlog.
  - Then do the test hygiene.
- [ ] **Commit and open the PR.**
  - Commit `docs(postgame): the hook fitted, devlog 114 and its decision`.
  - Push `feat/postgame-hook-fitted`.
  - Open the PR with `mcp__t3-code__pull_request_create`, its body written with the `pr` skill, as for slices 1–4 of
    Raja Muara.
