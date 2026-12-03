# Jetty Fishing, Project 1: Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build the calm fishing activity at the end of Arlo's jetty, Satria's journal as a book opened with J, and the
post-game door that lets a finished player come back to Bellwood and fish.

**Architecture:**
- **The fishing core.** Pure data and rules (`Fishing/`: species, the bite table, rolls, the saved catches) are
  separate from the screens (`UI/FishingView`, `UI/Tackle`, `UI/Book`), so the rules are tested without a scene.
- **Screens.** Each screen is a modal `MonoBehaviour` in the existing pattern: `Create`, `Show`, `Handle`, and
  `Main.Hold`/`Release`.
- **Hotspots.** `Main.Using` handles the two jetty hotspots before the story, so no chapter changes.
- **The post-game.** It is one new story-free chapter, `PostGame` (chapter 9).

**Tech Stack:**
- Unity 6.6 (6000.6.6f1), C#, uGUI through `UI/Look.cs`, Newtonsoft JSON, Unity Test Framework (PlayMode).
- Art and sound are drawn and synthesized in JS in `game/ArtSource/` and exported by `export.py` through headless
  Chrome.

**Spec:** `docs/superpowers/specs/2026-12-03-jetty-fishing-core-design.md` (read it first). Mockups for look and feel:
`fishing-anim.html`, `fishing-rare.html`, `fishing-journal.html` (the user has seen them; the art rules in them are
the ones to port).

## Global Constraints

- **Art.** Every asset is made in code in `game/ArtSource/`, exported to `game/Assets/Resources/Art/`. Never use
  AI-generated art or audio. Follow `game/ArtSource/ART.md`:
  - no gradients, blur or anti-aliasing, and integer pixels only;
  - a 1px ink outline `#2a1b22`;
  - stepped animation at 6–12 fps;
  - deterministic at draw time;
  - a bright pastel palette.
- **Language.** Every on-screen line is English in code with its Indonesian in `Resources/Lang/id.json`, looked up
  through `Lang.T` / `Lang.F`. `Lang.Missing` stays empty.
- **Save identity.** Never change `companyName: SE.3 Kelompok 1` or `productName: The Shop That Opens Once` in
  `ProjectSettings/ProjectSettings.asset`.
- **No story impact.** Fishing never calls `MovePhase`, never marks a flag, never saves a checkpoint. Only the
  post-game bed moves the clock.
- **No pressure.** No timers on the player, no score, no fail state. A missed bite or a lost ★ fish costs nothing.
- **Frozen folders.** `presentation/` and `archive/` are untouched.
- **Commits.** Conventional, in present tense as a changelog line. End every commit with
  `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.
- **Running the tests.** From the repo root:
  `/Applications/Unity/Hub/Editor/6000.6.6f1/Unity.app/Contents/MacOS/Unity -batchmode -projectPath game -runTests -testPlatform PlayMode -testResults results.xml -testFilter <Class>`
  The run passes when `results.xml` shows `result="Passed"` with 0 failures. Close the editor first; batchmode cannot
  open a project that is already open.
- **Exporting art.** From `game/`: `python3 ArtSource/export.py <part>`.

## Review Focus

1. **A save from the old build.** It has no new keys, and with `ended` it loads. The title offers Back to Bellwood.
   (Task 1 test `OldSaveOffersBackToBellwood`.)
2. **A corrupt or empty `fishing` key.** It gives an empty journal, never an exception. (Task 3 test
   `BrokenFishingKeyIsEmpty`.)
3. **Esc or J with a fish on the line.** Both are ignored until the fish is landed or lost. (Task 6 test
   `EscWaitsForTheFish`.)
4. **A wider window.** The UI canvas grows (`Main.Size`), and the book and the fishing view stay centred at whole-pixel
   scale. (Task 9 test `BookCentresOnWideCanvas`.)
5. **Switching language with the book open.** Its text changes at once through `Look.Retranslate`. (Task 9 test
   `BookFollowsLanguage`.)

---

### Task 1: The post-game door

**Files:**
- Create: `game/Assets/Scripts/Chapters/PostGame.cs`
- Modify: `game/Assets/Scripts/Core/Game.cs` (add `PostGame`)
- Modify: `game/Assets/Scripts/Core/Main.cs:60-71` (registry), `:305-345` (title), `:354-357` (`TitleCast`)
- Modify: `game/Assets/Scripts/Core/Places.cs` (chapter sets)
- Modify: `game/Assets/Resources/Lang/id.json`
- Test: `game/Assets/Tests/PlayMode/PostGameTest.cs`

**Interfaces:**
- Produces:
  - `Game.PostGame` (`const int`, `9`).
  - `Main.TitleOptions(int saved, bool ended, bool editor) -> List<string>`, `static`, pure.
  - `Main.BackToBellwood` (`const string`, `"Back to Bellwood"`).
  - `PostGame : Chapter` with `StartPhase => Phase.Morning` and `Closed(id) => null`.

- [ ] **Step 1: Write the failing tests** in `PostGameTest.cs`:

```csharp
[Test] public void TitleOffersBackToBellwoodOnceEnded()
{
    CollectionAssert.Contains(Main.TitleOptions(Game.Epilogue, ended: true, editor: false), Main.BackToBellwood);
    CollectionAssert.DoesNotContain(Main.TitleOptions(Game.Epilogue, ended: false, editor: false), Main.BackToBellwood);
    var atPostGame = Main.TitleOptions(Game.PostGame, ended: true, editor: false);
    CollectionAssert.Contains(atPostGame, Main.BackToBellwood);
    CollectionAssert.DoesNotContain(atPostGame, "Continue"); // the same place twice would be confusing
}

[Test] public void OldSaveOffersBackToBellwood()
{
    // exactly what the build the friend played writes at the Epilogue
    var (saved, ended) = (Game.Raw, PlayerPrefs.GetInt(Main.EndedKey));
    try
    {
        Game.Raw = "{\"chapter\":8,\"phase\":\"Morning\",\"checkpoint\":\"\",\"bag\":[],\"notes\":[],\"keptNotes\":[],\"flags\":[],\"kept\":[]}";
        PlayerPrefs.SetInt(Main.EndedKey, 1);
        Assert.IsTrue(Game.Load());
        CollectionAssert.Contains(Main.TitleOptions(Game.SavedChapter(), true, false), Main.BackToBellwood);
    }
    finally { Game.Raw = saved; PlayerPrefs.SetInt(Main.EndedKey, ended); Game.NewGame(); }
}
```

Add a `[UnityTest] PostGameWakesWithEveryWayOpen` in the `NightsTest.Run` style:
- `await main.Begin(Game.PostGame)`;
- assert `Game.Chapter == 9`, `Game.Phase == Phase.Morning`, and `main.Place.Def.Id == "satria_home"`;
- assert `main.Story.Closed("to_coast") == null` and `main.Story.Closed("shop_door") == null`;
- then `Talk.Picks.Enqueue("Dusk")`, use the `bed` hotspot, and assert `Game.Phase == Phase.Dusk`.

Add a `[UnityTest] ArloFishesInThePostGame`: in the post-game at Dusk on `coast`, `main.Place.Who("arlo") != null`.

- [ ] **Step 2: Run the tests and see them fail** with `-testFilter PostGameTest`. Expected: a compile error, because
  `Game.PostGame` and `Main.TitleOptions` do not exist.

- [ ] **Step 3: Implement.**
  - **The constant.** Add `public const int PostGame = 9;` to `Game`.
  - **The registry.** Register `[Game.PostGame] = main => new PostGame(main)` in `Main.Chapters`.
  - **`TitleOptions`.** Extract it from `Title()`:
    - "Begin" always;
    - "Continue" when `saved > 0 && saved != Game.PostGame && Chapters.ContainsKey(saved)`;
    - `BackToBellwood` when `ended`;
    - then "Settings", "Quit" (not WebGL), and the editor-only options when `editor`.
  - **The new case.** `case BackToBellwood:` runs `Game.Load()` and then `await Begin(Game.PostGame)`.
  - **`TitleCast`.** `done` becomes `Game.Epilogue` when `saved >= Game.Epilogue && ended`.
  - **`PostGame.Start()`:**
    - `KnowVillage()`;
    - `Go("satria_home", "bed")`;
    - a one-line `Tip`: "Bellwood is yours. Press J for your journal.";
    - no card and no checkpoint, because `Begin` already saves chapter 9.
  - **`PostGame.Interact`.**
    - `"bed"`: `Choose("Morning", "Midday", "Dusk", "Night", "Not yet")`. Picking a phase other than the current one
      calls `MovePhase(chosen, watched: true)`.
    - Everything else falls to `Chat(id)`.
  - **`Places.cs` chapter sets.** Add 9 to every `Chapters` array that contains 8: the named sets on line 21 and every
    inline array. Check with `grep -n "Chapters =" Core/Places.cs`.
  - **`id.json`.** Add "Back to Bellwood" → "Kembali ke Bellwood", the tip, and the five bed choices.

- [ ] **Step 4: Run the tests and see them pass.** Then run the whole suite (no `-testFilter`) to prove the nights and
  the playthrough still pass.

- [ ] **Step 5: Commit.** `feat(game): a finished save offers Back to Bellwood, a story-free post-game`

---

### Task 2: The fish, the bite table and the rolls

**Files:**
- Create: `game/Assets/Scripts/Fishing/FishData.cs`, `game/Assets/Scripts/Fishing/FishTable.cs`
- Test: `game/Assets/Tests/PlayMode/FishTableTest.cs`

**Interfaces:**
- Produces:
  - `enum Bait { Cacing, Udang, Roti, Nasi, Lumut }`, `enum FishSize { Kecil, Sedang, Besar, Jumbo }`,
    `enum Morph { Normal, Albino, Emas, Bayang }`.
  - `sealed class Species`, with fields:
    - `string Id, Name`; `int Star` (0 common, 1 ★);
    - `Bait[] Baits` (null = any); `Phase[] Phases` (null = any);
    - `bool RainOnly, RainLikes`; `int Weight`; `Vector2Int Cm` (Sedang range for ★, the whole range for commons);
    - `string ArloNote, SatriaNote` (English).
  - `static class FishData`: `IReadOnlyList<Species> All`, `Species Get(string id)`, `string[] Rods`
    (`bambu`, `kayu`, `merah`), `string[] Floats` (`merahputih`, `bulu`, `labu`).
  - `static class FishTable`:
    - `Species Bite(Bait bait, Phase phase, bool raining, bool afk, System.Random rng)`;
    - `(FishSize size, int cm, Morph morph) Roll(Species s, System.Random rng)`;
    - `const float RareChance = 1f / 12f`.

The table is decided here, so the tests and the art agree:

| Id | Name | ★ | Baits | Phases | Rain | Weight | Cm |
|---|---|---|---|---|---|---|---|
| belanak | Belanak | 0 | Cacing Udang Nasi Lumut | any | | 10 | 20–32 |
| kakap | Kakap kecil | 0 | Udang Cacing | Dusk Night | | 6 | 18–26 |
| baronang | Baronang | 0 | Lumut Roti Nasi | Morning Midday Dusk | | 6 | 14–20 |
| kembung | Kembung | 0 | Udang Roti Cacing | any | | 8 | 16–24 |
| tembang | Tembang | 0 | Nasi Roti Cacing Lumut | any | | 12 | 10–15 |
| bawal | Bawal | 0 | Roti Udang | any | likes | 4 | 20–28 |
| lele | Lele laut | 0 | Cacing Lumut | Dusk Night | likes | 6 | 24–36 |
| sidat | Sidat | 0 | Cacing Udang | Night | only | 3 | 40–70 |
| kerapu | Kerapu | 0 | Udang | Dusk Night | | 3 | 26–38 |
| lentera | Ikan lentera | 0 | Nasi Lumut | Night | | 4 | 8–12 |
| sungut | Ikan sungut | 1 | Roti | Night | | 3 | 20–30 |
| taring | Ikan taring | 1 | Cacing | Night | | 3 | 22–32 |
| bening | Ikan kepala bening | 1 | Nasi | Dusk Night | | 3 | 12–18 |
| gumpal | Ikan gumpal | 1 | any | any | only | 3 | 18–26 |
| oarfish | Ikan raja-laut | 1 | Udang | Morning | only | 2 | 90–140 |
| duri | Buntal duri | 1 | any | any | | 2 | 14–22 |

**How `Bite` works:**
- It filters by bait, phase and rain (`RainOnly` needs rain; `RainLikes` doubles the weight when raining).
- When not `afk`, and at least one ★ species passes, it picks a ★ one with probability `RareChance`, weighted.
- Otherwise it picks a weighted common.

**How `Roll` works:**
- For ★: size by 25/45/22/8%, a cm uniform in `Cm` scaled by .85/1/1.2/1.45 (rounded), and morph by 55/15/15/15%.
- For commons: `Sedang`, a cm uniform in `Cm`, and `Normal`.

- [ ] **Step 1: Write the failing tests.**
  - `EveryBaitHasThreeCommonsAtEveryPhase`: for each bait × phase, dry, count the distinct commons `Bite` can return.
    Enumerate the filter through `FishTable.Pool(bait, phase, raining, afk)`, which is public and returns the
    eligible species. Assert `>= 3`.
  - `AfkNeverBringsARareFish`: 10 000 seeded bites over all baits and phases with `afk: true`, and none has
    `Star > 0`.
  - `RainOnlyNeverComesDry`: `Pool(..., raining: false, ...)` never contains `sidat`, `gumpal` or `oarfish`.
  - `RareComesAboutOnceInTwelve`: `Bait.Roti`, `Phase.Night`, dry, not AFK. Over 120 000 seeded bites, the ★ share is
    within `RareChance ± 0.01`.
  - `RollsFollowTheirWeights`: 100 000 seeded `Roll`s of `sungut`. Each size and morph share is within ±0.03 of its
    weight, and every cm lies in `round(Cm × factor)`.

- [ ] **Step 2: Run them and see them fail** (`-testFilter FishTableTest`): a compile error.

- [ ] **Step 3: Implement** `FishData` (the table above, with the two English notes per species) and `FishTable`,
  including `public static List<Species> Pool(Bait bait, Phase phase, bool raining, bool afk)`.

- [ ] **Step 4: Run them and see them pass.**

- [ ] **Step 5: Commit.** `feat(fishing): bait, phase and rain decide which fish bites`

---

### Task 3: Saved catches and gear

**Files:**
- Create: `game/Assets/Scripts/Fishing/Catches.cs`
- Test: `game/Assets/Tests/PlayMode/CatchesTest.cs`

**Interfaces:**
- Consumes: `Species`, `FishSize`, `Morph`, `Bait` (Task 2).
- Produces:
  - `sealed class Record`, with fields:
    - `int Count`; `int FirstChapter`; `Phase FirstPhase`; `Bait FirstBait`;
    - `int BestCm`; `FishSize BestSize`;
    - `HashSet<Morph> Morphs`; `string Who` (`"arlo"` or `"satria"`); `bool OnlyAfk`.
  - `static class Catches`:
    - `const string Key = "fishing"`;
    - `Record Get(string id)` (null if never caught);
    - `bool Add(Species s, FishSize size, int cm, Morph morph, Bait bait, string who, bool afk)`, which returns true
      when it is the species' first catch, for "BARU!";
    - `string Kept` (the one kept fish's species id or null) with `void Keep(string id)`;
    - `Bait Bait`, `string Rod`, `string Float` (each setter saves at once);
    - `string Raw { get; set; }` (null deletes the key), and `void Reload()`.

- [ ] **Step 1: Write the failing tests.** Each test saves and restores `Catches.Raw` in `try/finally`, like
  `SaveTest`.
  - `FirstCatchIsNewAndSaved`:
    - `Add(belanak, Sedang, 25, Normal, Cacing, "arlo", false)` returns true;
    - `Catches.Reload()`;
    - `Get("belanak").Count == 1`, `BestCm == 25`, `Who == "arlo"`, and `FirstChapter == Game.Chapter`.
  - `RecordsOnlyGrow`:
    - a second `Add` of belanak at 22 cm returns false and keeps `BestCm == 25`;
    - a third at 31 makes it 31;
    - `Count == 3`.
  - `MorphsAccumulate`: `sungut` Normal then Emas gives `Morphs` = {Normal, Emas}.
  - `AfkFlagClearsOnAnActiveCatch`: AFK then active gives `OnlyAfk == false`.
  - `NewGameKeepsTheCatches`: after `Game.NewGame()`, `Get("belanak")` is still there.
  - `BrokenFishingKeyIsEmpty`: `Catches.Raw = "{not json"`; `Reload()` does not throw, `Get("belanak") == null`, and
    `Bait == Bait.Cacing`.
  - `GearPersists`: set `Bait = Udang` and `Rod = "merah"`, `Reload()`, and both come back.

- [ ] **Step 2: Run them and see them fail** (`-testFilter CatchesTest`).

- [ ] **Step 3: Implement** `Catches` on a `JObject` in `PlayerPrefs[Key]`.
  - **Writing.** Write and `PlayerPrefs.Save()` on every `Add`, `Keep` and gear set.
  - **Reading.** `Reload` parses inside a try; on any failure it starts empty, with the defaults `Cacing`, `bambu`
    and `merahputih`.

- [ ] **Step 4: Run them and see them pass.**

- [ ] **Step 5: Commit.** `feat(fishing): every catch and the chosen tackle are kept at once, across new games`

---

### Task 4: Fish art

**Files:**
- Create: `game/ArtSource/fish.js` (the generator, ported from the mockups' `makeFish` / `makeRare` and the `KEEP`
  rule)
- Create: `game/ArtSource/export-fish.js` (`PARTS.fishing`)
- Modify: `game/ArtSource/export.html` (add both scripts), `game/ArtSource/export.py:24` (add `"fishing"` to
  `PARTS`)
- Create: `game/Assets/Scripts/Fishing/FishArt.cs`
- Output: `game/Assets/Resources/Art/fish/*.png`, `fish/keep.json`
- Test: `game/Assets/Tests/PlayMode/FishArtTest.cs`

**Interfaces:**
- Consumes: `FishData.All`, `FishSize`, `Morph`.
- Produces:
  - `FishArt.Frame(string id, FishSize size, Morph morph, int frame) -> Sprite` (frame 0–3, cached);
  - `FishArt.Ghost(string id) -> Sprite` (the pencil sketch: ink → `#8f7a58`, luminance < .55 → `#c9b48c`, else
    `#f6ead0`);
  - `FishArt.Mix(Color c, Morph m) -> Color`, the per-colour rule, public for the test.

**The export.**
- Each common gets one 4-frame strip, `fish/<id>.png`.
- Each ★ gets one strip per size, `fish/<id>_<size>.png`, drawn by the generator at that size (not scaled).
- `fish/keep.json` lists the colours a morph never changes: ink, teeth, glow.
- The morph tints and mixes are the mockup's:
  - Albino: `#fff4f2` at .62;
  - Emas: `#ffd86a` at .5, then white at .12;
  - Bayang: `#3f2a5e` at .45.

- [ ] **Step 1: Write the failing tests.**
  - `EverySpeciesHasArt`: for every species and, for ★, every size, the texture loads and its width divides into
    4 equal frames.
  - `MorphsKeepInkTeethAndGlow`: for each colour in `keep.json`, `FishArt.Mix(c, m) == c` for every morph.
  - `GhostIsPencilOnly`: every opaque pixel of `FishArt.Ghost("belanak")` is one of the three pencil colours.

- [ ] **Step 2: Run them and see them fail.**

- [ ] **Step 3: Port the generator** into `fish.js`, following `ART.md`.
  - The look must match the mockups `fishing-fish.html` and `fishing-rare.html` (the rare set uses the version with
    the fixed lure, fangs and coelacanth blotches).
  - Write `export-fish.js` and run `python3 ArtSource/export.py fishing`.
  - Then implement `FishArt`, recolouring on a readable copy of the texture and caching per `(id, size, morph)`.

- [ ] **Step 4: Run them and see them pass.** Open three strips side by side with the mockup, and fix any difference
  by eye before committing.

- [ ] **Step 5: Commit.** `feat(art): sixteen fish drawn in code, with sizes, morphs and pencil sketches`

---

### Task 5: The fishing sounds

**Files:**
- Modify: `game/ArtSource/audio.js` (add `music_fishing` and the effects), `game/ArtSource/export-sound.js` (list
  them)
- Modify: `game/Assets/Scripts/Core/Sound.cs:87-117` (an ambience override)
- Test: `game/Assets/Tests/PlayMode/FishingSoundTest.cs`

**Interfaces:**
- Produces:
  - `Sound.Mood(string mood, bool indoors, string ambience = null)`: with `ambience` set and not raining, that bed
    plays instead of `amb_<phase>`.
  - The clip names: `music_fishing`, `amb_coast` (exists), `cast`, `zip`, `plop`, `tick`, `bite`, `reel`, `reel_fast`,
    `snap`, `land`, `chime`, `book_open`, `book_close`, `page_turn`.

**The music.** It follows `GAME-CONTEXT.md:169`: 69 bpm, 3/4, a 16-bar loop, sparse plucked guitar and soft pads.

- [ ] **Step 1: Write the failing test** `EveryFishingClipExists`: each name loads as an `AudioClip` from
  `Art/sound/<name>`.
- [ ] **Step 2: Run it and see it fail.**
- [ ] **Step 3: Implement.**
  - Synthesize the clips in `audio.js` beside the existing ones, and run `python3 ArtSource/export.py sound`.
  - Add the `ambience` parameter to `Sound.Mood` and `SetMood`.
  - Existing callers pass nothing, so they are unchanged.
- [ ] **Step 4: Run it and see it pass.** Listen to `music_fishing` over `amb_coast` in the editor once.
- [ ] **Step 5: Commit.** `feat(audio): a fishing theme and the sounds of the line`

---

### Task 6: The fishing view

**Files:**
- Create: `game/Assets/Scripts/UI/FishingView.cs`
- Create: `game/ArtSource/fishing-view.js`; extend `PARTS.fishing` with the jetty end, the posts, the lantern, the
  float variants, the rod variants, the splash and crown frames, and the sky and sea band colours per phase and for
  rain, as `fish/view.json`.
- Modify: `game/Assets/Scripts/Core/Main.cs`:
  - create the screen after `Board`;
  - add `Fishing.Handle()` to the chain at `:677`, first;
  - handle `fish_spot` in `Using`;
  - add `GoFishing()`.
- Modify: `game/Assets/Scripts/Core/Places.cs` (the `fish_spot` hotspot on the coast)
- Modify: `game/Assets/Resources/Lang/id.json`
- Test: `game/Assets/Tests/PlayMode/FishingTest.cs`

**Interfaces:**
- Consumes: `FishTable.Bite`/`Roll`, `Catches.Add`/`Keep`/`Bait`/`Rod`/`Float`, `FishArt.Frame`, the Task 5 sounds,
  and `JettyTalk.Line` (Task 7). Until Task 7 lands, call it through a `Func<JettyMoment, string>` field that defaults
  to null, which means silence.
- Produces:
  - `FishingView.Create(Transform parent)`; `bool Open`; `bool Handle()`;
  - `bool Hooked` (a fish is on the line);
  - `static string NextBite` (a test seam: when set, the next bite is that species, then it clears);
  - `async Awaitable Show(bool arlo, System.Random rng)`;
  - `Main.Fishing` (property); `Main.GoFishing() -> Awaitable`.

**The hotspot.** `new Hotspot { Id = "fish_spot", At = V(500, 616), Label = "Fish", Area = R(-12, -14, 24, 16), Spot = V(0, 8), Chapters = new[] { 1, 2, 3, 4, 5, 6, 7, Game.PostGame } }`.

**The states, in order** (as the spec's "How it plays" describes):

| State | What happens |
|---|---|
| Ready | |
| Casting | Space held 0–1.2 s gives 3 cast steps |
| Waiting | The bite comes after 4–14 s; 1–2 twitches with `tick` before it |
| Bite | The answer window is 1.5 s; missing it gives a ripple, then Ready |
| Landing (common) | One press |
| Fighting (★) | The tension arc; see below |
| Card | Name, cm, the size word and morph for ★, "BARU!" when `Add` returned true. The choices are Release, and Keep while `Catches.Kept == null` |
| Ready | |

**The ★ fight.**
- Holding raises progress while the fish rests.
- Every 1.2–2.4 s the fish pulls for 0.8 s (the line flashes, `reel_fast` plays). Holding through a pull adds tension.
- Tension drains when the player lets go.
- 4 good holds land the fish. Full tension snaps the line (`snap`): back to Ready, with Arlo's joke.

**AFK.**
- **Dozing.** 30 s with no input in Waiting makes Satria doze (the `doze` pose, "z" frames).
- **What bites.** `Bite(..., afk: true)` is called, and the bite is answered by itself.
- **The catch.** It lands with `afk: true`, its card shows for 2 s and closes by itself.
- **Waking.** Any key or click wakes him.

**Leaving.**
- Esc leaves only from Ready or Waiting.
- While `Hooked`, Esc and J do nothing.

**Drawing.**
- **The scene.** It is drawn at 176×99 art px, scaled by the largest whole number that fits `Main.Size`, and centred.
- **The people.** The courier and Arlo come from their sheets (`chars/<id>`, laid out by `Ant.Cast` as `Ant.cs:51-90`
  reads them).
- **The light.** The bands come from `fish/view.json` for `Game.Phase`, and the rain set when `Main.Raining`.

**Entering and leaving.** `GoFishing()` runs:
1. `Hold()`;
2. the camera eases toward the sea for 0.6 s;
3. a 6-step wipe;
4. `Sound.Mood("fishing", false, "amb_coast")`;
5. `await Fishing.Show(Place.Who("arlo") != null, new System.Random())`;
6. the wipe back;
7. `Sound.Mood(Place.Def.Music, Place.Def.Indoors)`;
8. `Release()`.

**Waits in tests.** When `Main.Auto` is set, every wait above is divided by 100.

- [ ] **Step 1: Write the failing tests.** They run in the `RunTest` style, with a virtual keyboard, `Main.Auto`, and
  the post-game at Dusk on the coast.
  - `FishingLeavesTheStoryAlone`:
    1. record `Game.Phase`, `Game.Checkpoint` and `Game.Raw`;
    2. open the view (`main.Place.WalkAndUse("fish_spot")`);
    3. cast, wait for Bite, press Space;
    4. if a common, land it;
    5. close the card and press Esc;
    6. assert that all three are unchanged and that `Catches.Get(<caught>) != null`.
  - `EscWaitsForTheFish`:
    - force a ★ bite by setting `FishingView.NextBite = "duri"` (a public static test seam: the next bite is that
      species, then it clears itself);
    - press Esc while Fighting, and assert `Open && Hooked`;
    - press J, and assert the book is not open.
  - `AfkLandsOnlyCommons`: with no input, wait for 3 AFK catches. Each recorded species has `Star == 0`, and its
    `OnlyAfk` is true.

- [ ] **Step 2: Run them and see them fail.**
- [ ] **Step 3: Implement** `fishing-view.js` and its export, then `FishingView`, then the hotspot and the `Main`
  wiring, then the strings in `id.json`. The view's look follows `fishing-anim.html`.
- [ ] **Step 4: Run them and see them pass.** Then play once by hand at each phase and on Night 4 (rain), and compare
  with the mockup.
- [ ] **Step 5: Commit.** `feat(fishing): cast, wait and reel at the end of Arlo's jetty`

---

### Task 7: Arlo at the jetty

**Files:**
- Create: `game/Assets/Scripts/Fishing/JettyTalk.cs`
- Modify: `game/Assets/Scripts/UI/FishingView.cs` (set its talk to `JettyTalk.Line`, and show lines with Arlo's blips
  through `Main.Talk`, non-blocking)
- Modify: `game/Assets/Resources/Lang/id.json`
- Test: `game/Assets/Tests/PlayMode/JettyTalkTest.cs`

**Interfaces:**
- Produces:
  - `enum JettyMoment { Caught, LongWait, LostRare }`;
  - `JettyTalk.Line(int chapter, Phase phase, JettyMoment moment, int n) -> string` (English; the caller wraps it in
    `Lang.T`).

**The lines.**
- About 6 per night, plus generic ones for each moment and for the post-game.
- They are matched to each night's story in `GAME-CONTEXT.md`. Two must appear:
  - Night 4: "Rain like this, the fish get hungry." / "Gerimis begini, ikannya justru lapar.";
  - Night 5: "A moon this big, the deep ones like to rise." / "Bulan sebesar ini, ikan laut dalam suka naik.".
- `LostRare` lines are jokes, never blame.

**Pacing.** Arlo speaks at most once every 40 s, and never while Fighting.

- [ ] **Step 1: Write the failing tests.**
  - `EveryNightHasLinesForEveryMoment`: chapters 1–7 and 9 × the three moments × `n` 0–2 give non-empty lines.
  - `EveryLineHasIndonesian`: switch `Lang.Current = 1`, look up every line through `Lang.T`, and assert
    `Lang.Missing` is empty.
- [ ] **Step 2: Run them and see them fail.**
- [ ] **Step 3: Implement** the lines, and the hook-up in `FishingView`.
- [ ] **Step 4: Run them and see them pass.**
- [ ] **Step 5: Commit.** `feat(fishing): Arlo talks about the night while you fish`

---

### Task 8: Arlo's tackle box

**Files:**
- Create: `game/Assets/Scripts/UI/Tackle.cs`
- Modify: `game/Assets/Scripts/Core/Main.cs` (create it, add `Tackle.Handle()` to the chain, handle `tackle` in
  `Using`)
- Modify: `game/Assets/Scripts/Core/Places.cs` (the `tackle` hotspot), `game/ArtSource/export-fish.js` (icons for
  each bait, rod and float), `id.json`
- Test: `game/Assets/Tests/PlayMode/TackleTest.cs`

**Interfaces:**
- Consumes: `Catches.Bait`/`Rod`/`Float`, `FishData.Rods`/`Floats`.
- Produces: `Tackle.Create(Transform)`, `bool Open`, `bool Handle()`, `async Awaitable Show()`.

**The hotspot.** `new Hotspot { Id = "tackle", At = V(520, 640), Label = "Tackle box", Area = R(-8, -10, 16, 10), Spot = V(-12, 4), Chapters = <same as fish_spot> }`.

**Arlo away.** When Arlo is not in the place, `Using` shows his note ("Gone to mend nets. Help yourself. — A.") before
the card.

**The card.** It looks like the bag: three rows, each a row of icons.
- Left and Right change the choice, Up and Down change the row; the mouse works on everything.
- Esc or E closes it.

- [ ] **Step 1: Write the failing test** `ChoosingBaitIsKept`:
  1. open the card with `main.Place.WalkAndUse("tackle")`;
  2. press Right on the Bait row, then Esc;
  3. `Catches.Reload()`;
  4. `Catches.Bait == Bait.Udang`.
- [ ] **Step 2: Run it and see it fail.**
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run it and see it pass.**
- [ ] **Step 5: Commit.** `feat(fishing): rod, bait and float are picked at Arlo's tackle box`

---

### Task 9: Satria's journal as a book

**Files:**
- Create: `game/Assets/Scripts/UI/Book.cs`
- Create: `game/ArtSource/book.js`, plus a `PARTS.fishing` addition: the desk, the cover, the pages, the gutter
  steps, the ribbons, the dog-ears, the sketch card, the tape, the ruler and the stamps. Look: `fishing-journal.html`.
- Modify: `game/Assets/Scripts/Core/Controls.cs` (`public static bool Journal => Pressed(Key.J);`)
- Modify: `game/Assets/Scripts/Core/Main.cs`:
  - create `Book`;
  - add `Book.Handle()` to the chain after `Journal`;
  - open it on `Controls.Journal` when `Place.Controls`, beside the bag key.
- Modify: `game/Assets/Scripts/Chapters/NightChapter.cs`:
  - expose `public string NightTitle => Title;`;
  - expose `public (string heading, string page) Written => (Lang.F("Day {0}: {1}", Lang.T(Numbers[Night]), Lang.T(Word)), Page);`.
- Modify: `game/Assets/Scripts/Core/Main.cs` (`public static Chapter Make(int n) => Chapters[n](Instance);`, so the
  book can read a night's page)
- Modify: `id.json`
- Test: `game/Assets/Tests/PlayMode/BookTest.cs`

**Interfaces:**
- Consumes: `Catches.Get`, `FishData.All`, `FishArt.Frame`/`Ghost`, `NightChapter.Written`/`NightTitle`, the book
  sounds.
- Produces:
  - `Book.Create(Transform)`, `bool Open`, `bool Handle()`, `async Awaitable Show()`;
  - `enum BookSection { Malam, Ikan, Langka }`, `BookSection Section`;
  - `int Selected`.

**What the book shows** (the spec's "The journal" section). The rules that decide content:

| Part | Rule |
|---|---|
| A night is written | `n < Game.Chapter`, or `Game.Chapter >= Game.Epilogue` |
| Ikan grid | The 10 commons. Each is drawn in colour if caught, as `Ghost` if not caught, and as "?" for the 2 extra slots |
| Langka grid | The 6 ★ fish. Each is drawn in the colour of its rarest morph found |
| Detail rows, Ikan | First catch (`Lang.F("Night {0} · {1}", FirstChapter, phase)`, or "After the story · …" for chapter 9), bait, best cm and size word, count |
| Detail rows, Langka | The same rows, plus the morph stamps |
| The note | `Who == "arlo"` gives `ArloNote` in blue ink `#2f6fae`; otherwise `SatriaNote` in ink |

**Turning pages.** 6 frames at 12 fps (`page_turn`).

**Keys.**
- A/D turn between sections; the arrows move the selection; the mouse works on the ribbons, the corners and the
  cells.
- J or Esc closes the book.

**Scale and text.**
- The book is drawn at 320×180 art px, scaled ×2 on the 640×360 canvas and centred in `Main.Size`.
- The text is in `Look.Label`, at the font's size 11.

- [ ] **Step 1: Write the failing tests.**
  - `JOpensTheBookOnlyWhenFree`:
    - with the courier free, J sets `Book.Open`, and J again closes it;
    - during `Scene` (start a `Cinema(true)` in a test chapter), J leaves it closed.
  - `NightsWrittenFollowTheSave`: with `Game.StartChapter(4, …)`, the book's `WrittenNights()` is `{1, 2, 3}`.
    `WrittenNights` is `public IReadOnlyList<int>`.
  - `CaughtFishShowInColour`:
    - add a belanak catch through `Catches.Add`;
    - open the book at Ikan;
    - cell 0 uses `FishArt.Frame`, and cell 7 (sidat, uncaught) uses `FishArt.Ghost`;
    - check through `public Sprite CellSprite(int i)` on `Book`.
  - `BookCentresOnWideCanvas`: with the canvas at 800×360, the book's rect centre is `Main.Size / 2` and its scale is
    a whole number.
  - `BookFollowsLanguage`: open the book, set `Lang.Current = 1`, and the Ikan heading reads "Ikan Bellwood"'s
    Indonesian from `id.json`.
- [ ] **Step 2: Run them and see them fail.**
- [ ] **Step 3: Implement.**
  - Draw the art in `book.js` and export it with `python3 ArtSource/export.py fishing`.
  - Build `Book`.
  - Wire J.
  - The existing `UI/Journal.cs` nightly writing is untouched.
- [ ] **Step 4: Run them and see them pass.** Then open it by hand on a fresh save, mid-story, and in the post-game.
  Compare it with `fishing-journal.html`.
- [ ] **Step 5: Commit.** `feat(ui): Satria's journal is a book you open with J, with the nights and every fish`

---

### Task 10: Close-out

**Files:**
- Modify: `GAME-CONTEXT.md` (anything decided while building, with its date), `docs/devlog/` (a new entry in Bahasa
  Indonesia per `docs/devlog/README.md`, with screenshots in `img/NN/`)

- [ ] **Step 1: Run the whole suite** (no `-testFilter`). Expected: every test passes, the nights and the
  playthrough included.
- [ ] **Step 2: Check by hand** in a development build:
  - **An old save.** Copy a save at the Epilogue with `ended`, from a build of `main` before this branch. Extract the
    new build into a new folder, and see Back to Bellwood.
  - **A day of fishing.** Fish a whole session in the post-game, at each phase.
  - **Mid-story.** Fish once mid-story on Night 4 in the rain.
  - **The book.** Open the book everywhere it should open, and nowhere it should not.
- [ ] **Step 3: Write the devlog entry** with screenshots of the fishing view, a ★ catch card, the tackle box and the
  book.
- [ ] **Step 4: Commit.** `docs: the jetty fishing devlog and its decisions`
