# Raja Muara slice 1: Arlo's memories and Father's rod — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** In the post-game, Arlo tells Satria five memories of Daniel in the fishing view, one per day, and the fifth gives him Father's old rod, which joins the tackle box and his hand.

**Architecture:**
- **State.** `Catches` gains the memory and rod progress. It is kept across New Game, like the journal.
- **Rules.** A pure static class `RajaMuara` holds the rule `MemoryDue` and the five scripts.
- **The memory step.** `FishingView.Cast` gains a `Telling` beat after the float lands. Arlo's lines go through the existing talk box (`Main.Talk.Say`). The `*` in the fifth memory shows a gift card, which slice 2 reuses for the hook.
- **The rod's look.** Father's rod is a fourth entry in `RODS`, so the scene, the world rod and the tackle icon all draw it from one place.

**Tech Stack:** Unity 6.6, C#, NUnit PlayMode tests run through Unity MCP; pixel art in `game/ArtSource/*.js`, exported with `python3 ArtSource/export.py fishing`.

**Spec:** `docs/superpowers/specs/2026-12-05-raja-muara-design.md` (slice 1 of "Built in slices"; approved by Praffi 2026-12-05).

## Global Constraints

- **Language.** Code, comments, commits and the PR are English. The devlog is Bahasa Indonesia, in `docs/devlog/`.
- **Lines.** Every on-screen line is English in code, and its Bahasa goes in `game/Assets/Resources/Lang/id.json`.
- **Text is verbatim.** Use the spec's "Arlo's lines" and the "Cards" table exactly as written, EN and ID.
- **Assets.** Every asset is drawn in code in `game/ArtSource/` and exported into `game/Assets/Resources/Art/`, never AI-generated. `ART.md` rules apply: whole pixels, the kit's outlines, no dark palette.
- **Colours** (from the mock's `TEAK` and `BRASS`):
  - Father's rod: cane `#6b4128`, rings (nodes) `#f7cf6a`, reel `#c9952f`.
  - The gift card's footer: gold `#a8732f`.
- **The rod's id** is `ayah`. On screen it is always "Father's old rod" / "Joran tua Ayah".
- **Scope.** Only slice 1:
  - `Catches` gains `Told`, `ToldDay` and `RodDay`;
  - `Mythics` and `EscapedDay` come with slice 2, the slice that uses them.
- **The compile and test loop** (Unity MCP):
  1. `execute_code` running `AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport); CompilationPipeline.RequestScriptCompilation();`
  2. Wait for the mtime of `game/Library/ScriptAssemblies/Shop.dll` (runtime code) or `Shop.Tests.dll` (tests) to change.
  3. `run_tests` (PlayMode, `test_names`), then `get_test_job` with `wait_timeout` 280.
  4. Never edit Unity files while a test job runs.
- **After every test run:** `git checkout game/ProjectSettings/ProjectSettings.asset`, then in zsh `setopt nullglob; rm -rf game/Assets/InitTestScene*`.
- **Staging.**
  - Stage named files only.
  - Never stage Praffi's untracked files: the PDFs in `docs/`, devlogs 89–91, and `docs/superpowers/specs/2026-12-03-fishing-25d-mock.html`.
  - Never stage the temporary capture tests (`MuaraStillsTest.cs`, `MuaraSceneTest.cs` and their `.meta` files).
- **Commits** use conventional titles and end with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.

## Review Focus

1. **The press that closes the last talk line also acts in the view**, skipping the gift card or starting something. A reasonable player expects each card to wait for its own press. Pinned in Task 5: `TheRodCardWaitsForItsOwnPress`.
2. **Existing fishing sessions and tests now open on memory 1.** The harness starts every test with an empty journal, so the first cast tells a memory. Tests that run with `Main.Auto = false` would hang on the talk box. Task 4 makes "today's memory already told" the harness default and runs the whole suite.
3. **Quitting mid-memory.**
   - `Told` must not move, so the memory is told whole next time.
   - Quitting after the `*` must not give the rod twice.
   - Pinned in Task 4 (`AMemoryLeftUnfinishedIsToldAgain`) and Task 5 (`AnOwnedRodIsNotGivenTwice`).
4. **An old `fishing` key.**
   - Missing fields read as 0.
   - A saved `Rod: "ayah"` without `RodDay` falls back to bamboo.
   - Pinned in Task 1.
5. **A Bahasa line too long for the two-line talk box.** Pinned in Task 2: `EveryMemoryLineFitsTheTalkBox`.

---

### Task 1: The progress and the rule

**Files:**
- Modify: `game/Assets/Scripts/Fishing/Catches.cs` (`State`, `Known`, new members)
- Modify: `game/Assets/Scripts/Fishing/FishData.cs` (`Rods`)
- Modify: `game/Assets/Scripts/UI/Tackle.cs:89-100` (the rods row reads the owned rods)
- Create: `game/Assets/Scripts/Fishing/RajaMuara.cs`
- Test: `game/Assets/Tests/PlayMode/CatchesTest.cs`, `game/Assets/Tests/PlayMode/RajaMuaraTest.cs` (new)

**Interfaces:**
- Produces:
  - **The rod's id.** `FishData.Rods = { "bambu", "kayu", "merah", "ayah" }` and `public const string FathersRod = "ayah"` on `FishData`.
  - **`Catches.Told`** (`int`, get) is the number of memories told, 0–5. **`Catches.ToldDay`** (`int`, get) is the `Game.Day` of the last one.
  - **`Catches.Tell(int day)`** does `Told++` and `ToldDay = day`, then writes.
  - **`Catches.RodDay`** (`int`, get) is 0 while the rod is not given.
  - **`Catches.GiveRod(int day)`** sets `RodDay = day` and `Rod = "ayah"`, then writes.
  - **`Catches.Owns(string rod)`** returns `rod != FishData.FathersRod || RodDay > 0`. **`Catches.Rods`** (`string[]`) is `FishData.Rods` filtered by `Owns`, in order.
  - **`RajaMuara.MemoryCount = 5`.**
  - **`RajaMuara.MemoryDue(bool arloHere, bool dozing)`** is true when all of these hold: `Game.Chapter == Game.PostGame`, `arloHere`, `!dozing`, `Catches.Told < MemoryCount` and `Catches.ToldDay != Game.Day`.

- [ ] **Step 1: Write the failing tests**

In `CatchesTest.cs` (inside `Fresh`):

```csharp
[Test]
public void FathersRodIsGivenAndChosen() => Fresh(() =>
{
    CollectionAssert.AreEqual(new[] { "bambu", "kayu", "merah" }, Catches.Rods);
    Catches.GiveRod(12);
    Catches.Reload();
    Assert.AreEqual(12, Catches.RodDay);
    Assert.AreEqual("ayah", Catches.Rod);
    CollectionAssert.AreEqual(new[] { "bambu", "kayu", "merah", "ayah" }, Catches.Rods);
});

[Test]
public void AnOldKeyHasNoMemoriesAndNoRod() => Fresh(() =>
{
    Catches.Raw = "{\"Fish\":{},\"Rod\":\"ayah\"}"; // a key from before the memories, or a rod chosen it never got
    Assert.AreEqual(0, Catches.Told);
    Assert.AreEqual(0, Catches.ToldDay);
    Assert.AreEqual(0, Catches.RodDay);
    Assert.AreEqual("bambu", Catches.Rod);
});

[Test]
public void TellingCountsAndKeepsTheDay() => Fresh(() =>
{
    Catches.Tell(10);
    Catches.Tell(11);
    Catches.Reload();
    Assert.AreEqual(2, Catches.Told);
    Assert.AreEqual(11, Catches.ToldDay);
});
```

In the new `RajaMuaraTest.cs`, write a `static void Saved(Action test)` helper. It:
- keeps `Game.Raw` and `Catches.Raw`;
- sets `Catches.Raw = null`;
- runs the test;
- puts both back in a `finally`, then calls `Game.NewGame()`, as `AlmanacTest.TheSeedIsMadeOnceAndKept` does.

```csharp

[Test]
public void AMemoryIsDueOncePerDayWithArloAwake() => Saved(() =>
{
    Game.StartChapter(Game.PostGame, Phase.Dusk);
    Assert.IsTrue(RajaMuara.MemoryDue(true, false));
    Assert.IsFalse(RajaMuara.MemoryDue(false, false), "not without Arlo");
    Assert.IsFalse(RajaMuara.MemoryDue(true, true), "not while Satria dozes");
    Catches.Tell(Game.Day);
    Assert.IsFalse(RajaMuara.MemoryDue(true, false), "one a day");
    Game.Day++;
    Assert.IsTrue(RajaMuara.MemoryDue(true, false), "the next day, the next memory");
    for (var i = 1; i < RajaMuara.MemoryCount; i++) Catches.Tell(Game.Day - 1);
    Assert.AreEqual(5, Catches.Told);
    Assert.IsFalse(RajaMuara.MemoryDue(true, false), "five, then no more");
    Catches.Raw = null;
    Game.StartChapter(7, Phase.Dusk);
    Assert.IsFalse(RajaMuara.MemoryDue(true, false), "only in the post-game");
});
```

- [ ] **Step 2: Run them to see them fail**

Run: `run_tests` with `CatchesTest.FathersRodIsGivenAndChosen`, `CatchesTest.AnOldKeyHasNoMemoriesAndNoRod`, `CatchesTest.TellingCountsAndKeepsTheDay`, `RajaMuaraTest.AMemoryIsDueOncePerDayWithArloAwake`.
Expected: compile errors for `Catches.Rods`, `GiveRod`, `Tell` and `RajaMuara`. Then add empty stubs that return defaults, and see the assertions fail.

- [ ] **Step 3: Implement**

- In `Catches.State`, add `public int Told, ToldDay, RodDay;`. Then add the members listed in Interfaces.
- In `Known`, replace the rod line with `if (!FishData.Rods.Contains(read.Rod) || read.Rod == FishData.FathersRod && read.RodDay <= 0) read.Rod = FishData.Rods[0];`.
- Clamp `read.Told` to 0–5.
- In `Tackle`, change `Choices(Rods)`, `Current(Rods)` and `Choose(Rods, i)` to use `Catches.Rods` in place of `FishData.Rods`.
- Create `RajaMuara.cs` with a doc comment saying what it answers. Add `MemoryCount` and `MemoryDue` only; the scripts come in Task 2.

- [ ] **Step 4: Run the tests to see them pass**

Same tests, plus all of `CatchesTest` and `TackleTest`. Expected: all pass.

- [ ] **Step 5: Commit**

```bash
git add game/Assets/Scripts/Fishing/Catches.cs game/Assets/Scripts/Fishing/FishData.cs game/Assets/Scripts/UI/Tackle.cs \
  game/Assets/Scripts/Fishing/RajaMuara.cs game/Assets/Scripts/Fishing/RajaMuara.cs.meta \
  game/Assets/Tests/PlayMode/CatchesTest.cs game/Assets/Tests/PlayMode/RajaMuaraTest.cs game/Assets/Tests/PlayMode/RajaMuaraTest.cs.meta
git commit -m "feat(postgame): the fishing journal keeps Arlo's memories told and Father's rod"
```

---

### Task 2: Arlo's five memories

**Files:**
- Modify: `game/Assets/Scripts/Fishing/RajaMuara.cs`
- Modify: `game/Assets/Resources/Lang/id.json`
- Test: `game/Assets/Tests/PlayMode/RajaMuaraTest.cs`

**Interfaces:**
- Consumes: `RajaMuara.MemoryCount` (Task 1).
- Produces:
  - **`RajaMuara.Gift = "*"`**, the gift's place in a script.
  - **`RajaMuara.Memories`**: a `string[][]` of 5 scripts, in the spec's order.
    - Memory 5 holds `Gift` as its fifth entry.
  - **`RajaMuara.RodCard`**, the rod card's three lines, as a `(string Title, string Line, string Footer)` tuple:
    - Title: "Father's old rod";
    - Line: "Dark teak, brass rings, a D on its grip.";
    - Footer: "Into Arlo's tackle box".

- [ ] **Step 1: Write the failing tests**

```csharp
[Test]
public void EveryMemoryLineHasItsIndonesian()
{
    var language = Lang.Current;
    try
    {
        Lang.Current = 1;
        Lang.Missing.Clear();
        foreach (var line in RajaMuara.Memories.SelectMany(m => m).Where(l => l != RajaMuara.Gift)) Lang.T(line);
        var (title, line2, footer) = RajaMuara.RodCard;
        Lang.T(title); Lang.T(line2); Lang.T(footer);
        CollectionAssert.IsEmpty(Lang.Missing);
        Assert.AreEqual(RajaMuara.MemoryCount, RajaMuara.Memories.Length);
        Assert.AreEqual(1, RajaMuara.Memories.SelectMany(m => m).Count(l => l == RajaMuara.Gift), "one gift, in the fifth");
        CollectionAssert.Contains(RajaMuara.Memories[4], RajaMuara.Gift);
    }
    finally { Lang.Current = language; }
}

[UnityTest, Timeout(120000)]
public IEnumerator EveryMemoryLineFitsTheTalkBox() => FishingTest.Run(async main =>
{
    var language = Lang.Current;
    try
    {
        await main.Talk.Say("Arlo", "arlo", "Hm."); // Main.Auto: each Say returns after a frame
        var twoLines = main.Talk.BoxRect.height; // the box's least height holds two lines
        foreach (var lang in new[] { 0, 1 })
        {
            Lang.Current = lang;
            foreach (var line in RajaMuara.Memories.SelectMany(m => m).Where(l => l != RajaMuara.Gift))
            {
                await main.Talk.Say("Arlo", "arlo", line);
                Assert.AreEqual(twoLines, main.Talk.BoxRect.height, $"{Lang.Names[lang]}: \"{Lang.T(line)}\" needs a third line");
            }
        }
        main.Talk.Close();
    }
    finally { Lang.Current = language; }
});
```

- [ ] **Step 2: Run them to see them fail**

Expected: a compile error on `Memories`, `Gift` and `RodCard`. With empty arrays added, the count assertion fails.

- [ ] **Step 3: Implement**

- Add `Gift`, `Memories` and `RodCard` to `RajaMuara.cs`, with the English exactly as in the spec's "Arlo's lines" and "Cards" table.
- Add one `id.json` entry for every memory line and for the three card lines, with the spec's Bahasa verbatim. Memory 5's fourth line uses the shortened Bahasa that is in the spec.
- Keep `id.json` valid JSON. A line that is already a key, if any, is not added twice.

- [ ] **Step 4: Run the tests to see them pass**

Expected: both pass.
- If a line fails the fit test, do not edit it on your own. The script is approved text, so stop and bring the line to Praffi.
- Also run `JettyTalkTest` and `PlaythroughTest`'s language test.

- [ ] **Step 5: Commit**

```bash
git add game/Assets/Scripts/Fishing/RajaMuara.cs game/Assets/Resources/Lang/id.json game/Assets/Tests/PlayMode/RajaMuaraTest.cs
git commit -m "feat(postgame): Arlo's five memories of Daniel, in English and Bahasa"
```

---

### Task 3: Father's rod in the tackle box, the scene and Satria's hand

**Files:**
- Modify: `game/ArtSource/fishing-view.js:121` (`RODS`), `:146-153` (`rodIcon`), `:253` (the export loop)
- Modify: `game/Assets/Scripts/Fishing/FishingScene.cs:350-365` (the rod's colours, the reel), `RodLine`/`RodBent`
- Modify: `game/Assets/Scripts/Fishing/WorldRod.cs` (the reel)
- Modify: `game/Assets/Scripts/UI/Tackle.cs` (`Names`, the picked label's x)
- Regenerate: `game/Assets/Resources/Art/fish/view.json`, `game/Assets/Resources/Art/fish/tackle_rod_ayah.png` (+ `.meta`)
- Test: `game/Assets/Tests/PlayMode/TackleTest.cs`

**Interfaces:**
- Consumes: `Catches.GiveRod`, `Catches.Rods` (Task 1).
- Produces:
  - **`view.json`.** `rods.ayah = ["#6b4128", "#f7cf6a", "#c9952f"]`. A third colour is the reel, and only Father's rod has one.
  - **The name.** `Tackle.Names["ayah"] = "Father's old rod"`.

- [ ] **Step 1: Write the failing test**

```csharp
[UnityTest, Timeout(120000)]
public IEnumerator FathersRodJoinsTheRodsRowOnceGiven() => Run(async main =>
{
    int Slots() => main.Tackle.GetComponentsInChildren<RectTransform>().Count(r => r.name is "slot" or "choice");
    Assert.IsTrue(await main.Place.WalkAndUse("tackle"), "Could not reach the tackle box");
    await Until(() => main.Tackle.Open, "the tackle box");
    Assert.AreEqual(3 + 5 + 3, Slots(), "no fourth rod before it is given");
    await Press(Key.Escape);
    await Until(() => !main.Tackle.Open && main.Place.Controls, "the jetty again");
    Catches.GiveRod(Game.Day);
    Assert.IsTrue(await main.Place.WalkAndUse("tackle"), "Could not reach the tackle box again");
    await Until(() => main.Tackle.Open, "the tackle box again");
    Assert.AreEqual(4 + 5 + 3, Slots());
    var name = main.Tackle.GetComponentsInChildren<Text>().First(t => t.text == "Father's old rod").rectTransform;
    var rodSlots = main.Tackle.GetComponentsInChildren<RectTransform>()
        .Where(r => r.name is "slot" or "choice" && Mathf.Abs(r.anchoredPosition.y - name.anchoredPosition.y) <= 6); // its own row; the next is 34 px away
    Assert.AreEqual(4, rodSlots.Count());
    Assert.GreaterOrEqual(name.anchoredPosition.x, rodSlots.Max(r => r.anchoredPosition.x + r.rect.width), "its name sits right of the fourth slot");
    await Press(Key.Escape);
});
```

Also extend `EveryWordFitsTheBoxInBothLanguages`: call `Catches.GiveRod(Game.Day)` before opening the box, so the four-rod row and "Joran tua Ayah" are checked too.

- [ ] **Step 2: Run it to see it fail**

Expected: fails, because `view.json` has no `ayah` entry, or the name label still sits at the three-rod x.

- [ ] **Step 3: Implement**

- **The art.**
  - Add `ayah: ['#6b4128', '#f7cf6a', '#c9952f']` to `RODS`. `rodIcon([cane, node, reel])` draws the reel as a 2×2 block near the grip when `reel` is given, with the kit's outline where it touches the cane.
  - Run `python3 ArtSource/export.py fishing` from `game/`. Commit the new icon and the changed `view.json`.
- **The scene.** Where `FishingScene.Draw` reads `rodColours`, also read an optional third colour.
  - When it is there, `RodLine` and `RodBent` put a 2×2 reel just up the rod from `hand`, and the laid-down rod (`RodDown`) gets one near its butt.
  - `WorldRod.Sprite` does the same at the pivot.
  - Keep the reel's exact pixels whole, judged by capture against the mock's `rodBig`/`rodIcon`.
- **The tackle box.**
  - Add the name to `Tackle.Names`. The Bahasa "Joran tua Ayah" comes in with Task 2's card title, the same key.
  - In `Refresh`, move each row's picked label to `SlotX + choices.Length * Slot + 6`, in place of the x fixed in `Create`.

- [ ] **Step 4: Run the tests to see them pass**

`TackleTest` (all three), `FishArtTest`, `FishingTest.TheFloatStandsCentredOnWhereItLands`. Expected: all pass.

- [ ] **Step 5: Capture and judge against the mock**

- Use a temporary PlayMode capture test, never committed, as with `MuaraStillsTest`. Capture:
  - the tackle box with the rod chosen;
  - the fishing view with Father's rod in Satria's hand while waiting;
  - Satria on the jetty holding it.
- Save the captures to `docs/devlog/img/109/`.
- Compare them with the mock's tackle-box panel and `rodBig`. Adjust the colours or the reel only to match the mock.

- [ ] **Step 6: Commit**

```bash
git add game/ArtSource/fishing-view.js game/Assets/Resources/Art/fish/view.json game/Assets/Resources/Art/fish/tackle_rod_ayah.png \
  game/Assets/Resources/Art/fish/tackle_rod_ayah.png.meta game/Assets/Scripts/Fishing/FishingScene.cs game/Assets/Scripts/Fishing/WorldRod.cs \
  game/Assets/Scripts/UI/Tackle.cs game/Assets/Tests/PlayMode/TackleTest.cs
git commit -m "feat(postgame): Father's old rod, dark teak with brass rings, in the tackle box and Satria's hand"
```

---

### Task 4: Arlo tells the day's memory in the fishing view

**Files:**
- Modify: `game/Assets/Scripts/UI/FishingView.cs`:
  - `Beat` (line 21);
  - `Handle` (line 156);
  - `Cast` after the plop (lines 245–250);
  - `Pose` (lines 526–594).
- Modify: `game/Assets/Tests/PlayMode/FishingTest.cs` (`Run`, lines 600–629)
- Test: `game/Assets/Tests/PlayMode/RajaMuaraTest.cs`

**Interfaces:**
- Consumes: `RajaMuara.MemoryDue`, `RajaMuara.Memories`, `RajaMuara.Gift`, `Catches.Tell`, `Catches.Told` (Tasks 1–2).
- Produces:
  - **`FishingView.Beat.Telling`.** Arlo is telling a memory: the float is on the water, no wait runs, and Esc does nothing.
  - **The test harness.** `FishingTest.Run(test, phase = Phase.Dusk, bool memory = false)`. With `memory == false`, it calls `Catches.Tell(Game.Day)` once the post-game day is set, so a cast goes straight to the wait.

- [ ] **Step 1: Write the failing tests** (in `RajaMuaraTest.cs`, through `FishingTest.Run(..., memory: true)`)

```csharp
[UnityTest, Timeout(180000)]
public IEnumerator TheDaysFirstCastTellsAMemoryAndNothingBites() => FishingTest.Run(async main =>
{
    Main.Auto = false; // the talk box waits for Space
    var said = new List<string>();
    main.Talk.Said += said.Add;
    try
    {
        await FishingTest.Open(main);
        await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Telling && main.Talk.Open, "Arlo telling");
        Clock.Speed = 1;
        var clock = Clock.Seconds;
        for (var i = 0; i < 60; i++) await Awaitable.NextFrameAsync();
        Assert.AreEqual(clock, Clock.Seconds, "the clock stops while he talks");
        Clock.Speed = 0; // still again, so the rest of the test crosses no phase
        Assert.IsNull(main.Fishing.Biting, "no fish comes while he talks");
        Assert.AreEqual(FishingView.Beat.Telling, main.Fishing.State);
        await FishingTest.Press(Key.Escape);
        Assert.IsTrue(main.Fishing.Open && main.Fishing.State == FishingView.Beat.Telling, "Esc waits for the memory's end");
        await Through(main);
        CollectionAssert.AreEqual(RajaMuara.Memories[0], said);
        Assert.AreEqual(1, Catches.Told);
        Assert.AreEqual(Game.Day, Catches.ToldDay);
        Assert.IsFalse(main.Talk.Open);
        await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Waiting, "the wait after it");
    }
    finally { main.Talk.Said -= said.Add; }
}, memory: true);

[UnityTest, Timeout(120000)]
public IEnumerator ASecondCastTheSameDayTellsNothing() => FishingTest.Run(async main =>
{
    FishingView.NextBite = "belanak";
    await FishingTest.Open(main); // Main.Auto: the memory goes by a line a frame
    await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Bite, "a bite after the memory");
    await FishingTest.Press(Key.Space);
    await FishingTest.Reel(main);
    await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Ready, "ready again");
    await FishingTest.Press(Key.Space);
    var told = false;
    await FishingTest.Until(() => (told |= main.Fishing.State == FishingView.Beat.Telling) || main.Fishing.State == FishingView.Beat.Waiting, "the second wait");
    Assert.IsFalse(told, "one memory a day");
    Assert.AreEqual(1, Catches.Told);
}, memory: true);

[UnityTest, Timeout(120000)]
public IEnumerator AMemoryLeftUnfinishedIsToldAgain() => FishingTest.Run(async main =>
{
    Main.Auto = false;
    await FishingTest.Open(main);
    await FishingTest.Until(() => main.Talk.Open, "Arlo telling");
    Catches.Reload();
    Assert.AreEqual(0, Catches.Told, "nothing is kept till its last line, so a game quit here retells it whole");
}, memory: true);

// Space through the memory: the first press finishes the typing, the next moves on
static async Awaitable Through(Main main)
{
    while (main.Fishing.State == FishingView.Beat.Telling && main.Fishing.Gift == null)
        await FishingTest.Press(Key.Space);
}
```

`Fishing.Gift` comes in Task 5. For this task, write `Through` without the `Gift` check, and add the check in Task 5.

- [ ] **Step 2: Run them to see them fail**

Expected:
- `Beat.Telling` does not compile;
- once it is stubbed, `Until(... Telling ...)` times out with "Waited too long for Arlo telling".

- [ ] **Step 3: Implement**

- **The beat.** Add `Telling` to `Beat`.
- **The step in `Cast`.** After the plop's splash, before `Enter(Beat.Waiting)`, add `if (RajaMuara.MemoryDue(arlo, dozing)) await Tell();`.
- **`async Awaitable Tell()`:**
  1. `Enter(Beat.Telling)`.
  2. For each line of `RajaMuara.Memories[Catches.Told]`, `await Main.Instance.Talk.Say("Arlo", "arlo", line)`. `Gift` entries are skipped in this task.
  3. Then `Main.Instance.Talk.Close()` and `Catches.Tell(Game.Day)`.
- **Input.**
  - `Handle()` becomes `Open && !Main.Instance.Talk.Open`, so the talk box gets Space and clicks over the view.
  - Update its doc comment and the class's "While open it takes the keys" sentence to say so.
- **Pose.**
  - `Beat.Telling` draws the waiting shot after `SitSeconds`, awake, with no dip: Satria `sit`, rod `-.55f`, sag 6.
  - Arlo's pose is `talk` (the `s.Arlo` line picks `"talk"` for `Telling`).
- **What the wait does not count.** `Step()` is not called while telling, so `tau`, `idle` and the twitches do not run. The wait starts fresh with `Enter(Beat.Waiting)` after it.
- **The harness.** Add the `memory` parameter to `FishingTest.Run`. With it false, call `Catches.Tell(Game.Day)` inside the `PostGameTest.Run` lambda, after `main.Story.Wrap()`.
  - Grep `Tests/PlayMode` for every other test that opens the fishing view outside `FishingTest.Run`, and give it the same line.

- [ ] **Step 4: Run the tests to see them pass**

- The three new tests: they pass.
- Then the full PlayMode suite (about 11 minutes; redirect the summary to a file in the scratchpad). Expected: all pass, with these known exceptions:
  - the 5 temporary capture tests, which are not counted;
  - the known timing flake `TheFirstCastIsWoundUpOnTheJetty` (`Expected > 28800`). If it fails, re-run it alone; it must pass alone.

- [ ] **Step 5: Commit**

```bash
git add game/Assets/Scripts/UI/FishingView.cs game/Assets/Tests/PlayMode/FishingTest.cs game/Assets/Tests/PlayMode/RajaMuaraTest.cs
git commit -m "feat(postgame): Arlo tells the day's memory of Daniel once the float lands"
```

---

### Task 5: The fifth memory gives Father's rod

**Files:**
- Modify: `game/Assets/Scripts/UI/FishingView.cs` (the gift card: build in `Create`, layout in `Fit`, motion in `Update`, the `Gift` step in `Tell`)
- Modify: `game/Assets/Scripts/Core/Main.cs:772-781` (`GoFishing` reads the rod after the session)
- Test: `game/Assets/Tests/PlayMode/RajaMuaraTest.cs`

**Interfaces:**
- Consumes: `RajaMuara.RodCard`, `RajaMuara.Gift`, `Catches.GiveRod`, `Catches.RodDay` (Tasks 1–2), and `Beat.Telling` and `Tell()` (Task 4).
- Produces (slice 2 reuses both for the hook's card):
  - **`public string Gift { get; }`** on `FishingView`: the card's title while it shows, else null. Tests read it.
  - **`async Awaitable ShowGift(string icon, string title, string line, string footer)`.** It shows the card and returns after the player's press. Under `Main.Auto`, it returns after `TagSeconds` at `Speed`.

- [ ] **Step 1: Write the failing tests**

```csharp
// four told on an earlier day, so today's is the fifth
static void FourTold() { for (var i = 0; i < 4; i++) Catches.Tell(Game.Day - 1); }

[UnityTest, Timeout(180000)]
public IEnumerator TheRodCardWaitsForItsOwnPress() => FishingTest.Run(async main =>
{
    Main.Auto = false;
    FourTold();
    await FishingTest.Open(main);
    await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Telling, "Arlo telling");
    await Through(main);
    Assert.AreEqual("Father's old rod", main.Fishing.Gift);
    Assert.IsFalse(main.Talk.Open, "the talk box makes way for the card");
    for (var i = 0; i < 30; i++) await Awaitable.NextFrameAsync();
    Assert.IsNotNull(main.Fishing.Gift, "the card stays till it is pressed");
    Assert.AreEqual("ayah", Catches.Rod, "and the rod is his, chosen at once");
    await FishingTest.Press(Key.Space);
    await FishingTest.Until(() => main.Fishing.Gift == null && main.Talk.Open, "Arlo's last line");
    await Through(main);
    Assert.AreEqual(5, Catches.Told);
    Assert.AreEqual(Game.Day, Catches.RodDay);
}, memory: true);

[UnityTest, Timeout(120000)]
public IEnumerator SatriaCarriesFathersRodOff() => FishingTest.Run(async main =>
{
    FourTold();
    await FishingTest.Open(main); // Main.Auto: the memory and its card go by
    await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Waiting, "the wait after the fifth memory");
    var courier = main.Place.Player;
    await FishingTest.Press(Key.Escape);
    // the sprite is cached, so the same rod at the same angle is the same object; it is set as the wave goes back
    await FishingTest.Until(() => courier.Held == WorldRod.Sprite("ayah", -2.5f, courier.Facing), "Father's rod on his shoulder as he leaves");
}, memory: true);

[UnityTest, Timeout(120000)]
public IEnumerator AnOwnedRodIsNotGivenTwice() => FishingTest.Run(async main =>
{
    FourTold();
    Catches.GiveRod(Game.Day - 1); // the game quit after the card, before the memory's last line
    var gifts = 0;
    await FishingTest.Open(main);
    while (main.Fishing.State is not FishingView.Beat.Waiting)
    {
        if (main.Fishing.Gift != null) gifts++;
        await Awaitable.NextFrameAsync();
    }
    Assert.AreEqual(0, gifts);
    Assert.AreEqual(Game.Day - 1, Catches.RodDay, "kept from the day it was given");
    Assert.AreEqual(5, Catches.Told);
}, memory: true);
```

- [ ] **Step 2: Run them to see them fail**

Expected:
- `Fishing.Gift` does not compile;
- once it is stubbed, `Assert.AreEqual("Father's old rod", ...)` fails;
- the carry test fails on the old rod's sprite.

- [ ] **Step 3: Implement**

- **The gift card.**
  - **Contents.** A `Look.Panel` built in `Create`, hidden like the tag. It holds:
    - a 22×22 `slot` panel with the icon at scale 1;
    - the title in ink;
    - the line;
    - the footer in gold `#a8732f`.
  - **Layout.** As the mock's `.keep`:
    - at the top right of the scene's `area`, 3% in from the right and 5% down;
    - 38% of the area's width;
    - the text wraps inside it, and the card is as tall as its text.
  - **Motion.** It fades in and rises about 4 px over 0.4 s in `Update`.
  - **Sound.** `Sound.Play("chime")` as it shows.
  - **Waiting.** It waits on `Controls.Interact || Controls.Click` read each `Main.Frame()`, not on `Step()`, so no wait clock moves.
- **The `Gift` entry in `Tell`:**
  1. `Talk.Close()`.
  2. If `!Catches.Owns(FishData.FathersRod)`: call `Catches.GiveRod(Game.Day)` first, so a quit during the card still keeps the rod, then `await ShowGift("fish/tackle_rod_ayah", title, line, footer)` with `RajaMuara.RodCard`'s three lines, each through `Lang.T`.
  3. When the rod is already owned, skip the card.
  4. The scene reads `Catches.Rod` every frame, so Satria holds Father's rod at once.
- **`Main.GoFishing`.** After `await Fishing.Show(...)`, set `rod = Catches.Rod` before `WorldRod.Sprite(rod, ...)`.
- **`Through`.** Add the `main.Fishing.Gift == null` check back in (see Task 4).

- [ ] **Step 4: Run the tests to see them pass**

The three new tests and every `RajaMuaraTest`. Expected: all pass.

- [ ] **Step 5: Capture and judge against the mock**

- Capture the memory talk box over the fishing view, and the rod card over the scene, in Bahasa and English.
- Save the captures to `docs/devlog/img/109/`.
- Judge them against the mock's memory panel (`#say`, `#rodcard`). Adjust the card's spacing or the box's placement until they match. If `Talk` puts the box at the top because of the hidden world courier, make the box sit at the bottom as in the mock.

- [ ] **Step 6: Commit**

```bash
git add game/Assets/Scripts/UI/FishingView.cs game/Assets/Scripts/Core/Main.cs game/Assets/Tests/PlayMode/RajaMuaraTest.cs
git commit -m "feat(postgame): Arlo's fifth memory gives Satria Father's old rod"
```

---

### Task 6: The full suite, the devlog and the PR

**Files:**
- Create: `docs/devlog/109-kenangan-arlo-dan-joran-ayah.md` (Bahasa), images in `docs/devlog/img/109/`
- Modify: `GAME-CONTEXT.md`, only for decisions made while building, each dated. One example is "the rod card waits for a press".

- [ ] **Step 1: Run the full PlayMode suite**

Expected: every real test passes. Name any failure, including the known flake above, with its message.

- [ ] **Step 2: Clean up**

- Run `git checkout game/ProjectSettings/ProjectSettings.asset` and `setopt nullglob; rm -rf game/Assets/InitTestScene*`.
- Check that `git status` shows no temporary capture test staged.

- [ ] **Step 3: Write the devlog and commit it**

- The devlog follows the format of the earlier entries (see 107 and 108):
  - what changed for the player;
  - the captures;
  - the tests;
  - what is left for slice 2.
- Commit it with any `GAME-CONTEXT.md` change: `docs(postgame): Arlo's memories and Father's rod, devlog 109`.

- [ ] **Step 4: Open the PR**

- Push `feat/postgame-raja-muara`.
- Create the PR with `mcp__t3-code__pull_request_create`:
  - **Title:** `feat(postgame): Arlo tells five memories of Daniel and gives Satria Father's old rod`.
  - **Body:** written with the `pr` skill. Captures use `https://github.com/praffiii/the-shop-that-opens-once/blob/feat/postgame-raja-muara/docs/devlog/img/109/<file>?raw=true`. The body ends with "🤖 Generated with [Claude Code](https://claude.com/claude-code)".
- No review loop (Praffi: "PR tidak perlu loop").
- Link the PR.
