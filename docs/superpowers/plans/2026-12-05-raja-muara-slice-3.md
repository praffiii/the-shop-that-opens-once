# Raja Muara slice 3 · The brass hook Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Father's brass hook, once Raja Muara gives it back, lives in the bag (three sides, the shank opening a sepia
photo card), hangs at home and on the post-game title, and the journal gains its gold Legenda page.

**Architecture:** The hook is a keepsake in `Game.Bag`, put back whenever the post-game begins with him met
(`RajaMuara.KeepHook`). `Keepsakes.Side` gains an optional photo `Card` that the bag's closer view opens with I through a
new `Card.Photo`. Home and title read `Catches.Met`. `Book` gains a fourth section, `Legenda`, shown only once he is met,
drawn as the approved journal mock (option C made richer): static gold art in `book/legenda*`, the moving parts (his
swim, stars, ripples, glints, tally) placed in C#.

**Tech Stack:** Unity 6.6, C#, uGUI; art in `game/ArtSource/*.js` exported with `python3 ArtSource/export.py`.

**Spec:** `docs/superpowers/specs/2026-12-05-raja-muara-design.md` (slice 3 "The brass hook", sections "The brass hook"
and "The bag, the card, home, the title and the journal"); the journal page as approved in `GAME-CONTEXT.md`
(2026-12-05 Legenda decision) and `docs/superpowers/specs/2026-12-05-raja-muara-journal-mock.html` (C enriched).
Mock B section 4 (`docs/superpowers/specs/2026-12-05-raja-muara-mock.html`) for the bag, home and title.

## Global Constraints

- Every asset drawn in code in `game/ArtSource/`, exported to `game/Assets/Resources/Art/`. No AI art.
- Exact English copy (the Bahasa from the spec's table goes into `Assets/Resources/Lang/id.json`):
  - name "Father's brass hook" (exists);
  - front "Father's brass hook. Worn smooth by twenty years of salt." / "Kail kuningan Ayah. Aus dihaluskan garam dua puluh tahun.";
  - shank "A D, scratched in with a net needle." / "Huruf D, digores pakai jarum jaring.";
  - point "The barb is filed down. It never needed to hold." / "Mata kailnya dikikir tumpul. Memang tak pernah perlu menahan.";
  - hint "I to look closer" / "I untuk melihat lebih dekat";
  - caption "Daniel & Arlo, the jetty" / "Daniel & Arlo, dermaga";
  - home "The family photo, and under it, on a nail, Father's brass hook. Home at last." / "Foto keluarga, dan di bawahnya, di sebuah paku, kail kuningan Ayah. Akhirnya pulang.";
  - Arlo's line "The old guardian of the estuary. He gave Father's hook back." / "Penjaga tua muara. Dia mengembalikan kail Ayah." shown as "Arlo: {0}";
  - subtitle "Old guardian of the estuary" / "Penjaga tua muara"; callouts "crown fin" / "sirip mahkota",
    "Bellwood fishermen's hooks" / "kail nelayan Bellwood", "glowing spots" / "bintik bercahaya";
  - seal "MET" / "BERTEMU" over "Day {0}" (exists); "Seen again" / "Terlihat lagi"; "Legenda" tab has no word.
- Journal colours: GOLD0 `#fff0b3`, GOLD1 `#f7cf6a`, GOLD2 `#d9a443`, GOLD3 `#a8732f`; wash `rgba(247,207,106,.16)`;
  under-water tint (206,218,240) at .5/.62 by row parity; water line `#b6c6ea` at y 101.
- Journal layout (art px, 320 × 180): frames (17,13,139,155) and (165,13,139,155); crown (83,18); title centred x 86 y 24
  size 8; subtitle y 35; moon (132,46); king at (30, 64+bob), frame 12 + swim (4 fps), bob `floor(t/0.7) % 2`;
  callouts "crown fin" (100,72)→(76,70), "hooks" (22,125)→(41,98), "spots" (92,117)→(88,97); seal (201,44) r 21 rot −0.2
  with ribbons (189,64,18) and (201,64,14); photo 64×40 at centre (266,40) rot 0.07 on a 70×48 `#f6ead0` mount, tape
  (258,14,16,5), caption centred x 266 y 67; hook taped at (178,84) rot 0.3, thread to a D tag at (203,88); "Father's
  brass hook" at (216,89); rule y 104; quote mark (170,108); Arlo's line (176,110) w 118; "Seen again" (172,132),
  tally from (174,142) 1×9 every 3 px, count right-aligned at 296 y 143; page numbers 7 and 8; glint every 3.2 s over
  the title (52,23,70,10) and the seal (180,23,42,42), the seal's 1.6 s later; gold tab at (306,64).
- Title hook: a 1 px cream string 10 px long from the E of ONCE, the hook (fish/hook's rows) under it, sway
  `[0,1,1,0,0,-1,-1,0][floor(t*3) % 8]`, the string's pixel at row y shifted `round(sway*y/10)`.
- Staging: name files; never stage Praffi's untracked docs/PDFs/devlogs 89–91, the temp tests `MuaraStillsTest.cs`,
  `MuaraSceneTest.cs` (and metas), `.superpowers/`, `.playwright-mcp/`. After every test run:
  `git checkout game/ProjectSettings/ProjectSettings.asset; rm -rf game/Assets/InitTestScene*`.
- Export rewrites every OGG on a sound run; this plan runs only `rooms`, `cast`, `areas` and the fishing part. Keep
  unrelated rewritten files out of commits (`git checkout` them).

## Review Focus

- A player who met him before this slice (hook never added) gets the hook on the next post-game start.
- Esc on the photo card closes only the card; the bag stays in its closer view on the shank.
- The book's A/D and the page-corner arrows cycle 3 sections before he is met and 4 after; a saved `picked` index
  never points past the list.
- The title hook only shows over a post-game save with him met, and goes when the title is left.
- The Legenda page's moving parts stop when the book shuts (nothing keeps updating hidden).

---

### Task 1: The hook in the bag

**Files:**
- Modify: `game/Assets/Scripts/Core/Keepsakes.cs` (Side gains `Card`; `["hook"]`)
- Modify: `game/Assets/Scripts/Fishing/RajaMuara.cs` (`Hook`, `KeepHook()`)
- Modify: `game/Assets/Scripts/UI/FishingView.cs` (call `KeepHook` right after `Catches.Meet`)
- Modify: `game/Assets/Scripts/Chapters/PostGame.cs` (`Start` calls `KeepHook`)
- Modify: `game/ArtSource/interiors.js` (`LG.hook(v)` front/shank/point, `SM.hook`, `XS.hook`), `game/ArtSource/export-rooms.js` (`hook: ['front','shank','point']`)
- Modify: `game/Assets/Resources/Lang/id.json`
- Test: `game/Assets/Tests/PlayMode/RajaMuaraTest.cs`

**Interfaces:**
- Produces: `Keepsakes.Side(string variant, string seen, string note = "", string card = null)` with `public readonly string Card`;
  `RajaMuara.Hook = "hook"`, `RajaMuara.KeepHook()` (adds `Hook` to `Game.Bag` when met and missing);
  `RajaMuara.PhotoCard = "hook_photo"`, `RajaMuara.Caption = "Daniel & Arlo, the jetty"`.

- [ ] **Step 1: Write the failing tests**
  - Extend `AFullMeterGivesFathersHookBack`: after the card, `CollectionAssert.Contains(Game.Bag, RajaMuara.Hook)`.
  - `TheHookIsPutBackWhenThePostGameBegins` (FishingTest.Run): `Catches.Meet(RajaMuara.Id, Game.Day); Game.NewGame();`
    assert no hook; `await main.Begin(Game.PostGame)`; assert `Game.Bag.Count(i => i == RajaMuara.Hook) == 1`; Begin again,
    still exactly one.
  - `TheHooksSidesAreDrawnAndSaid` ([Test]): `Keepsakes.All["hook"]` has variants front/shank/point, only shank has
    `Card == RajaMuara.PhotoCard`; `Keepsakes.Art("hook","lg",v)` and `Keepsakes.Art("hook","sm")` non-null; every Seen,
    the hint, caption translate (`Lang.Missing` empty with `Lang.Current = 1`).
- [ ] **Step 2: Run them, expect FAIL** (no `RajaMuara.Hook`: compile error first, then the asserts).
- [ ] **Step 3: Implement** the interfaces above; draw the hook (front: whole hook lit; shank: closer, the D scratched
  dark on the shank; point: the filed barb with a glint), ~22×46 lg, 12-16 px sm; export `rooms`; add translations.
- [ ] **Step 4: Run** `RajaMuaraTest` → PASS.
- [ ] **Step 5: Commit** `feat(postgame): Father's brass hook goes into the bag, and comes back whenever the post-game begins`.

### Task 2: The photo card from the shank

**Files:**
- Modify: `game/ArtSource/interiors.js` (`IT.card('hook_photo')`: 64×40, jetty at dusk, Daniel `wave` facing Arlo `cheer`, washed sepia with the same wash as `LG.photo`, factored into one `sepia(g, w, h)`), `game/ArtSource/export-rooms.js` (`cards/hook_photo.png`)
- Modify: `game/Assets/Scripts/UI/Card.cs` (`Photo(string id, string caption)`, `Showing`)
- Modify: `game/Assets/Scripts/UI/Bag.cs` (hint adds "I to look closer" on a side with a Card; Inspect opens it)
- Test: `game/Assets/Tests/PlayMode/RajaMuaraTest.cs`

**Interfaces:**
- Consumes: `Side.Card`, `RajaMuara.PhotoCard`, `RajaMuara.Caption`.
- Produces: `Card.Photo(string id, string caption) : Awaitable` (the print `cards/<id>` on a cream mount with tape,
  slid up like the postcard, the caption under it; closed by Space/Enter/click/I/Esc); `Card.Showing` (the id shown, or null).

- [ ] **Step 1: Failing test** `TheShankOpensThePhoto` (FishingTest.Run): bag holds the hook; `Press(E)`; `main.Bag.LookAt("hook"); main.Bag.Turn(1)`;
  the bag's hint label contains "I to look closer"; `Press(I)` → `main.Cards.Showing == RajaMuara.PhotoCard`;
  `Press(Escape)` → card shut, `main.Bag.Open` still true and the hint still on the shank; `Turn(1)` to the point →
  hint without "I to look closer" and `Press(I)` opens nothing.
- [ ] **Step 2: Run, expect FAIL.**
- [ ] **Step 3: Implement**; draw and export the photo.
- [ ] **Step 4: Run** → PASS.
- [ ] **Step 5: Commit** `feat(postgame): the hook's shank opens a sepia photo of Daniel and Arlo on the jetty`.

### Task 3: Home and the title

**Files:**
- Modify: `game/ArtSource/inside.js` (satria_home `things`: `T.card('hook_nail', …)` under the middle photo: a 2×2 nail,
  a 3 px cord, `smallHook`, a glint frame every ~4 s), export `areas`
- Modify: `game/Assets/Scripts/Core/Place.cs` (`FollowStory`: `hook_nail` in the post-game once met)
- Modify: `game/Assets/Scripts/Chapters/PostGame.cs` (`photo`: the home line when met, else the existing family-photo line)
- Modify: `game/ArtSource/title.js` (`TITLE.hook(sway, glint)`: a canvas the title's width, tall enough for the hang,
  the string from under the last E), `game/ArtSource/export-cast.js` (`ui/title_hook_<0..2>` and `_glint`)
- Modify: `game/Assets/Scripts/Core/Main.cs` (`HookOnTitle(int saved)`; the title shows a swaying hook image over the logo)
- Test: `game/Assets/Tests/PlayMode/RajaMuaraTest.cs`

**Interfaces:**
- Produces: `Main.HookOnTitle(int saved) : bool` = saved chapter is the post-game and he is met.

- [ ] **Step 1: Failing tests**
  - `TheHookHangsAtHomeOnceMet` (FishingTest.Run): not met → `Go("satria_home","bed")`, `World.Shows("hook_nail")` false and
    the photo says the family-photo line (`Talk.Said`); met → re-enter, true and the home line.
  - `TheTitleHookNeedsAPostGameSaveAndHim` ([Test]): false for saved 3 or -1, false for post-game unmet, true for post-game met.
- [ ] **Step 2: Run, expect FAIL.**
- [ ] **Step 3: Implement**; export `areas` and `cast`; place the nail by capture against mock B (home: under the middle
  photo above the sofa; title: from the E of ONCE).
- [ ] **Step 4: Run** → PASS.
- [ ] **Step 5: Commit** `feat(postgame): the brass hook hangs under the family photo and from the title's E`.

### Task 4: The journal's Legenda page

**Files:**
- Modify: `game/ArtSource/book.js` (`tab_legenda_on/off` with the crown; `legenda` page layer: wash, frames, flourishes,
  gold edges, crown, moon, water line, ribbons, seal rings, photo mount, thread and D tag, rule, quote mark;
  `legenda_notes_0/1` (the callout leaders for each bob); `glint_10`, `glint_42`; `tape`)
- Modify: `game/ArtSource/raja-muara.js` (`book/king.png`: 8 frames, swim f × bob b, frame 12+f tinted under y 101 as the mock)
- Modify: `game/Assets/Scripts/UI/Book.cs` (`BookSection.Legenda`; sections = 4 once met; the page's labels and moving parts)
- Modify: `game/Assets/Resources/Lang/id.json`
- Test: `game/Assets/Tests/PlayMode/BookTest.cs`

**Interfaces:**
- Consumes: `Catches.Met(RajaMuara.Id)` (`MetDay`, `SeenAgain`), `RajaMuara.PhotoCard`, `RajaMuara.Caption`.
- Produces: `BookSection.Legenda`; `Book.Sections : int`; `Book.LegendaText(string name) : string` is not needed — tests
  read labels by GameObject name under `legenda`.

- [ ] **Step 1: Failing tests**
  - `TheGoldTabWaitsForAMythic`: not met → D three times returns to Malam (sections 3), the gold tab hidden; met →
    `Sections == 4`, D from Langka opens `Legenda`, the gold tab shown.
  - `TheLegendaPageNamesTheDayAndTheSightings`: met on day 12 with `SeenAgain` 3 → the seal's day label reads "Day 12", the
    count reads "3×" and three tally marks show; the king image changes frame over a second.
  - `EveryLegendaWordHasItsIndonesian` ([Test]).
- [ ] **Step 2: Run, expect FAIL.**
- [ ] **Step 3: Implement**; export the fishing part; capture against the journal mock.
- [ ] **Step 4: Run** → PASS.
- [ ] **Step 5: Commit** `feat(postgame): the journal opens a gold Legenda page once Raja Muara is met`.

### Task 5: Docs and the whole suite

- [ ] Captures (temp test, never committed): the bag's three sides, the photo card, home, title, the Legenda page; judged
  against mock B section 4 and the journal mock.
- [ ] `GAME-CONTEXT.md` decision (dated) for what this slice settled; devlog `docs/devlog/111-kail-kuningan.md` in Bahasa
  with images in `docs/devlog/img/111/`.
- [ ] Full PlayMode suite (temp tests moved out first) → all pass.
- [ ] Commit `docs(postgame): the brass hook, devlog 111 and its decision`; push; PR with the `pr` skill.
