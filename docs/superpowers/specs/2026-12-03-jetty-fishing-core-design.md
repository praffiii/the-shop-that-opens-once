# Jetty fishing, project 1: the core loop, the fish, and Satria's journal

Date: 2026-12-03. Status: draft for the user's review.

## Why

A friend who played the build asked for "fitur mancing biar bisa chill". The user wants a calm side activity at the
end of Arlo's jetty, apart from the story and the 14 minigames: a break between nights, chatting with Arlo. Every
choice behind this doc was agreed in conversation on 2026-12-03, checked against HTML mockups, and recorded in
`GAME-CONTEXT.md` under *Fishing at Arlo's jetty*. Fishing ships in three projects. This doc covers project 1. Project 2
covers the bold visuals and the cinematic AFK, and project 3 the post-game, Raja Muara, the mythics and the mermaid.

**Success:** after any handover, the player walks to the jetty instead of going home. They cast with Arlo beside them
and lose ten minutes without noticing. They catch a few common fish, and one strange one makes them laugh or flinch.
Then they open the journal to see it drawn there, with Arlo's line under it.

**What would make this a failure even if it technically works:**
- fishing that feels like a minigame: a timer, a score, a fail screen, pressure of any kind;
- fish that look rough, generic or alike (the fish are the selling point);
- a fishing session that moves the story's clock, blocks the story, or loses a catch on Continue;
- a journal that looks like a menu rather than Satria's own book.

## What the user agreed (2026-12-03)

These are recorded in `GAME-CONTEXT.md`; the doc only restates what project 1 needs.

- **Where and when.** At the end of Arlo's jetty, whenever the player walks freely after the prologue.
- **Camera.** The normal HD-2D view, moving on the cast to a low view over the water, looking out to sea.
- **Gear.** Rod, bait and float are all available from the start, at Arlo's tackle box. Bait decides the fish; rod
  and float are cosmetic.
- **The reel.** A common fish takes one press and never escapes. A ★ fish is a light tug-of-war: hold while it tires,
  let go when it pulls. Losing it costs nothing, and Arlo jokes.
- **AFK.** Commons only; ★ fish need the player.
- **Fish.**
  - Many species, pixel perfect under `ART.md`.
  - The ★ fish are deep-sea oddities whose shapes read strange and a little scary.
  - Each ★ catch rolls a size and a colour morph.
- **Journal.**
  - A real book, opened with J anywhere except while something else holds the screen.
  - It holds the night notes and every species caught.
  - No rewards, no unlocks (the father's hook in project 3 is the one exception).
- **Weather and talk.** Weather follows the story. Arlo's talk reacts to that night.

## What the code gives us (read 2026-12-03)

- **The clock moves only with the story.** `Main.MovePhase` (`Core/Main.cs:588`) is the only path, and nothing calls
  it on a timer. So fishing can never cost the player time.
- **There is free time in every chapter.** The best slot is the window after each handover (night, "resolved"), when
  the story only waits for Satria to go home (`Chapters/NightChapter.cs:123, 324-345`). Any morning, midday or dusk
  before that day's beat is free too.
- **The jetty.** It is in `["coast"]` (`Core/Places.cs:953`), `jetty: [500, 760, 150]` in `ArtSource/areas.js:640-649`.
  The deck runs roughly x 476–524, y 610–760 and is walkable. Night 1 closes `to_coast` at night
  (`Chapters/Night1.cs:85`).
- **Arlo's places.**
  - At the jetty end: Night and Morning (pose `fish`), Dusk (pose `sit`).
  - Midday: tending nets on the beach street.
  - Night 3's morning: in the salt store (`Core/Places.cs:964-1037, 1228`).
- **Hotspots.** They are `Hotspot` (`Core/PlaceDef.cs:12`). Using one routes through `Main.Use` to `Story.Interact(id)`
  (`Core/Main.cs:541-580`).
- **Modal screens.** Each is a `MonoBehaviour` built from `Look` helpers.
  - `Show()` loops on `await Main.Frame()`.
  - `Handle()` consumes input in `Main.Update`'s priority chain (`Core/Main.cs:677`).
  - `Hold()`/`Release()` stop the courier.
- **Saving.**
  - A checkpoint save is one JSON string in PlayerPrefs `save`, written only at chapter start and at checkpoints
    (`Core/Game.cs:122-131`).
  - Global values live in their own keys (`ended`, `run`, settings, language).
- **Sound.**
  - `Sound.Mood` picks `music_<mood>` and ambience per place and phase.
  - The coast always plays `music_coast`.
  - `amb_coast.ogg` is exported but unused.
- **Weather.**
  - Rain is `Main.Raining` (Night 4).
  - Night 5's full moon exists only in text (flag `saw_moon`).
- **Tests.** PlayMode only: `game/Assets/Tests/PlayMode/`.

## Scope of project 1

**In:**
- the fishing spot and the tackle box on the jetty;
- the fishing view with its transition from the world;
- cast, wait, bite, and the two kinds of reel;
- bait-driven fish tables: 10 commons and 6 ★ fish;
- the ★ size and morph rolls;
- a plain AFK: Satria dozes and lands commons;
- Arlo's talk at the jetty, reacting to the night;
- the fishing music and sounds;
- the journal as a book, with three sections: Malam (night notes), Ikan, Langka;
- saving every catch at once;
- **the post-game door** (added 2026-12-03, below), so a player who has finished can fish without replaying the story.

**Out (later projects):**
- reflections, plankton, focus pull and other bold visuals;
- the cinematic AFK director;
- visiting villagers at the jetty and Arlo's boat at sea;
- the post-game's flowing clock, rolled weather, Daniel's radio and the moon;
- Raja Muara, the father's rod and hook;
- the ★★ fish, the mythics and their gold pages;
- the mermaid, her page and her song.

The journal's Mitik and Duyung ribbons simply do not exist until project 3 adds them.

## How it plays

**1. Arriving.** Two hotspots sit on the jetty deck.
- `fish_spot` sits at the very end and is labelled "Fish".
- `tackle` sits by Arlo's crate a little inland. It opens the tackle box when Arlo is there, and shows his note when he
  is not.

Both are open in every chapter after Day 0 and in every phase in which the player walks freely. One exception: at
night on Night 1, when the coast is closed anyway. Fishing never calls `MovePhase`, sets no story flag and needs no
checkpoint.

**2. The fishing view.** Using `fish_spot` walks Satria there.
- **The transition.** The HD-2D camera eases down and toward the sea for about 0.6 s, then cuts on a stepped wipe to
  the **fishing view**.
- **What the fishing view is.** A dedicated full-screen pixel scene, like the mockups: low over the water, the jetty end
  on the left, and the horizon at about 40% of the height.
  - Satria stands at the jetty end. Arlo stands there too when he would be on the jetty: fishing, or sitting at dusk.
  - The sky and sea follow the phase's grade (`Core/Grade.cs`) and `Main.Raining`.
- **Why a separate scene.** It keeps fishing out of the world's 3D camera and out of the minigame board. It also gives
  project 2 one place to add its visuals.
- **Leaving.** Esc, while waiting, plays the transition backward and gives Satria back on the jetty.

**3. Cast and wait.**
- **The cast.** Press Space or click to cast. Holding Space longer casts farther, in 3 steps; the distance is cosmetic.
- **The wait.** The float settles and bobs. A bite comes after 4–14 s, drawn from the fish table.
- **Before the bite.** The float twitches once or twice, and a soft tick plays.
- **The bite.** The float dips under, and a "!" shows over Satria. The player has 1.5 s to answer. If they miss it,
  the fish swims off: no penalty, no message beyond a ripple, and Satria casts again.

**4. The reel.**
- **Common fish.** One press lands it: the stepped pull, the fish tumbling up, and Satria holding it.
- **★ fish: a light tug-of-war.**
  - A tension arc shows by the float.
  - Holding Space reels the fish in, and it tires. When it pulls (the line flashes and the rod dips), the player lets
    go.
  - Holding through a pull raises the tension. A full arc snaps the line: the fish is gone. Arlo jokes, and the player
    casts again.
  - A ★ fish needs about 3–5 good holds. There is no timer.
- **The catch card.** A small card shows the fish, its name, its size (for ★: size word and morph), and "BARU!" the
  first time. The fish is released back to the water after the card. The player may keep one fish, for project 3.

**5. Arlo's talk.** When Arlo is at the jetty, he speaks one line now and then:
- after a catch;
- after a long wait;
- when a ★ fish gets away.

His lines react to the chapter and phase, for example:
- Night 4's drizzle: "Gerimis begini, ikannya justru lapar."
- Night 5's full moon: "Bulan sebesar ini, ikan laut dalam suka naik."
- the night's handover, gossip-style, from the chapter's keepsake owner.

Each line has an English and an Indonesian version through `Lang`, and plays with Arlo's dialog blips. When Arlo is not
on the jetty, Satria fishes alone in silence: no lines, just the sea.

**6. AFK.** If the player does not touch anything for 30 s while waiting, Satria sits down and dozes, and small "z"s
rise.
- **What lands.** Bites are answered automatically, and only commons can bite.
- **The record.** Each catch goes to the journal with "(AFK)" in its history, so the record stays honest.
- **Waking.** Any input wakes him.
- **Project 2.** It turns this into the letterboxed film with the camera director.

**7. The tackle box.** It is a small card, like the bag, with three rows: Rod, Bait, Float. Each row has a few options,
all available at once.
- **Bait** (changes the fish): Cacing, Udang, Roti, Nasi, Lumut.
- **Rods** (cosmetic, 3): Bambu, Kayu, Merah.
- **Floats** (cosmetic, 3): Merah-putih, Bulu, Labu.

The choice lasts until changed and is saved in the fishing key.

## The post-game door

**The problem.** A player who has finished has nowhere to fish. Today the title then offers only Begin, which starts
over, and Continue, which replays the Epilogue (`Core/Main.cs:305-345`). The friend who asked for fishing has finished.

**What the update does.**
- **Where the save lives.** The save lives in PlayerPrefs, outside the game folder: the registry on Windows, and a
  plist under `~/Library/Preferences` on macOS. It is keyed by the company and product names (`SE.3 Kelompok 1`,
  `The Shop That Opens Once`). Extracting a new build keeps it.
  - These two names must never change.
  - The new build must read a save written by the old one.
- **The new title option.** When `ended` is set, the title offers **Back to Bellwood** (Indonesian: *Kembali ke
  Bellwood*). It starts chapter `Game.PostGame = 9`, a story-free chapter:
  - **Arrival.** Satria wakes at home in the morning after the Epilogue.
  - **Ways and people.** Every way is open (`Closed` returns null). Villagers keep their phase routines.
  - **Fishing and the journal.** The jetty and the journal work, and the Malam section shows all seven nights.
  - **Resting.** The bed at home asks for a phase (morning, midday, dusk or night) and moves the clock there through
    `MovePhase`.
- **The save after that.** Starting the post-game saves chapter 9, so a later Continue lands back there. When the save
  is at chapter 9, the title shows Back to Bellwood and not Continue. The title's ring of villagers stays as after the
  ending (`TitleCast` treats any chapter from the Epilogue on as ended).
- **Chapter sets.** In `Core/Places.cs`, every person and hotspot set that includes the Epilogue (8) also includes 9.
  The post-game's Bellwood is the Bellwood after the story.

**Project 3 adds** the flowing clock, the rolled weather, Daniel's radio, the moon, Arlo's memories and everything in
the deep.

## The fish

**Commons (10)**, everyday estuary fish:

| Species | Notes |
|---|---|
| belanak | |
| kakap | |
| baronang | |
| kembung | |
| tembang | |
| bawal | |
| lele laut | |
| sidat | |
| kerapu | moved here from ★ |
| ikan lentera | moved here from ★ |

**★ fish (6)**, deep-sea oddities: sungut (anglerfish), taring (viperfish), kepala bening (barreleye), gumpal
(blobfish), raja-laut (oarfish), buntal duri (spiny puffer).

**The table** (`Fishing/FishTable.cs`). Each species lists:
- the baits it takes;
- the phases it comes in;
- whether rain helps (×2) or is needed;
- its weight.

**How a bite is drawn.**
- The table is filtered by the current bait, phase, weather and AFK, then one species is picked by weight. A ★ fish is
  about 1 bite in 12 when its bait and phase are right, and never while AFK.
- The pick is seeded from `Random` at runtime. Art never uses randomness at draw time; this randomness is only for the
  game's rolls.
- Every bait catches at least three commons at every phase, so no bait is ever dead.

**Rolls for a ★ catch.**
- **Size:** Kecil 25%, Sedang 45%, Besar 22%, JUMBO 8%. Each species has its own centimetre range for each size word,
  so the record shows "31 cm".
- **Morph:** Normal 55%, Albino 15%, Emas 15%, Bayang 15%.

Commons roll only a length in centimetres.

**Art.**
- **Porting the generator.** The fish generator from the mockups (a parametric body profile, stepped countershaded
  bands, fins, markings, a 1px ink outline, 4 swim frames) moves to `game/ArtSource/fish.js` as the source of truth.
  It is exported by `export.py fish` to `game/Assets/Resources/Art/fish/<species>.png`, as a 4-frame strip.
- **Sizes.** ★ sizes are drawn by the generator, not scaled: one strip per size, `<species>_<size>.png`.
- **Morphs.** These are applied in C# by a cached recolour: each colour is mixed toward the morph tint, while the ink,
  teeth, eyes and glow keep their colour. The rule is the mockup's `KEEP` set, shared as a small JSON the exporter
  writes.
- **The journal's pencil ghosts.** These are also a recolour by brightness, so they cost no extra art.

## The journal

**What it is.** A new modal screen, `UI/Book.cs`, opened with **J**.
- **Where it opens.** Anywhere, except while a scene, a minigame, talk, the bag, cards, or a fish on the line holds the
  screen. In those moments J does nothing.
- **Closing.** J or Esc closes it. It holds the courier while open, like the bag.
- **The nightly page.** The existing `UI/Journal.cs` nightly writing stays exactly as it is. The pen still writes the
  night's page at the desk before bed. The book is only for reading.

**The look**, as in the mockup:
- **The book.** The book lies open on Satria's desk: green stitched leather, page stacks, a red ribbon from the spine,
  and a pencil beside it.
- **Tabs and turning.** Ribbon tabs stand on the right edge. Pages turn in 6 stepped frames at 12 fps.
- **Corners.** Dog-eared corners turn to the previous or next section.
- **Text.** All text is in the game's font (Pixelify Sans, size 11 on the 640×360 UI canvas).
- **Art.** The art pieces are exported from `game/ArtSource/book.js`.

**The sections:**
- **Malam.**
  - The left page shows the chosen night's page, as written before bed.
  - The right page lists the seven nights: those written so far are ticked, and the rest are blank lines, so there are
    no spoilers.
  - **No new state.** A night is "written" when its chapter has ended. Each night's heading and text come from the same
    place `NightChapter` takes them for `ShowJournal`.
- **Ikan.**
  - **The grid.** The left page is a grid of the commons. A caught fish is drawn in colour. An uncaught but known
    species is a pencil sketch. A slot for a species never seen is "?". The page shows the count caught out of known.
  - **The detail page.** The right page shows the chosen fish swimming on a taped sketch card, its name, and four rows:
    - first catch (night and phase);
    - the bait;
    - the record;
    - times caught.
    It also has a pencil ruler marking the record length, and the line written by whoever kept Satria company at that
    first catch (blue ink; Satria's own lines in black).
- **Langka.**
  - The same layout for the ★ fish.
  - In place of the ruler there are four morph stamps: coloured if found, dashed if not.
  - The record shows the size word and the count.

**Keys inside the book.**
- The arrow keys move the selection in a grid.
- A and D turn between sections.
- The mouse works on everything: ribbons, corners and grid cells.

These are on purpose not Q/E as in the mockup, because E opens the bag elsewhere.

## Saving

**Where catches live.** In a **global** PlayerPrefs key `fishing` (JSON), not in the checkpoint save:
- per species: count, first chapter and phase, bait, record (cm, plus size word for ★), morphs found, the companion's
  line id, and whether only AFK has caught it;
- the chosen rod, bait and float.

**When it is written.** At once, on every catch and every tackle change. A catch is never lost to Continue, and
fishing never needs a checkpoint.

**Why global.** It matches `ended` and the title screen that grows with the save. A player's journal of fish is theirs
across New Game. The night notes are not stored at all; they follow the current save's chapter.

`Game.NewGame()` does not clear `fishing`. Clearing it can come from the settings page later if wanted.

## Sound

**Music.** `music_fishing` is synthesized in `game/ArtSource/audio.js`, in the existing style: 69 bpm, 3/4, a 16-bar
loop, sparse plucked guitar and soft pads over the sea. It plays while the fishing view is open, through `Sound` like
`Chapter.Music`, and the world's mood returns on leaving.

**Ambience.** `amb_coast` (already exported, unused) finally plays under it. On Night 4 `amb_rain` plays instead.

**Sound effects**, all synthesized: cast whoosh, line zip, plop, float tick, bite splash, reel clicks (quickening on a
★ pull), line snap, landing splash, catch card chime, page turn and book open and close.

## Controls

| Key | Where | Does |
|---|---|---|
| Space / click | fishing view | cast (hold to cast farther), answer the bite, land a common fish, hold to reel a ★ fish |
| Esc | fishing view | leave (only while waiting, not with a fish on the line) |
| J | anywhere free | open and close the journal |
| A / D, arrows | journal | turn sections, move selection |

J is added to `Core/Controls.cs`, and nothing else changes there.

## Constraints

- **Art.** Under `ART.md`, all made in code in `game/ArtSource/`, never AI-generated.
- **Language.** Every word in English and Bahasa Indonesia through `Lang`.
- **Frozen folders.** `presentation/` and `archive/` are untouched.
- **No story impact.** Fishing touches no story flag, no phase, no checkpoint. The story code learns only two things:
  - the hotspots exist;
  - J is blocked while the story holds the screen, which the existing `Handle()` priority chain already gives.
- **Rest.** No timers, no scores, no fail states. A lost fish and a missed bite cost nothing.

## Tests (PlayMode, focused)

1. **The fish table:**
   - for every bait and phase, the filtered pool has at least three commons;
   - AFK never yields a ★ fish;
   - rain-only species never come dry.
2. **Rolls:** sizes and morphs over many seeded rolls stay within ±3% of their weights.
3. **Saving a catch:**
   - a new species, a higher record and a new morph update the `fishing` key;
   - a reload reads them back;
   - `Game.NewGame()` leaves them.
4. **The story's clock:** a full fishing session (enter, catch, leave) leaves `Game.Phase`, the checkpoint and the
   chapter flags unchanged.
5. **The journal key:** J opens the book when the courier walks free, and does nothing during a `Scene` or talk.
6. **The night notes:** with the save at Night 4, the Malam section lists nights 1–3 as written and 4–7 as blank.
7. **An old save:** a save written in the old format at the Epilogue, with `ended` set, loads. The title offers Back
   to Bellwood, and the post-game starts with every exit open.

There are no tests for animation timing or art. Those are checked by eye, against the mockups, in the devlog.

## Settled after review (2026-12-03)

1. **Every fish is released** after its catch card. One exception: the player can keep a single fish, for project
   3's megalodon, which needs "a whole fish as bait".
2. **The ★ rate** is about 1 bite in 12 when the bait and phase are right.

## What is left to the builder

- **Numbers.** Exact bite windows, tension tuning, the centimetre ranges and Arlo's full line list. Write about 6 lines
  per night plus generic ones, matched to each night's story in `GAME-CONTEXT.md` and the script.
- **The fishing view's layout.** It sits in 640×360 UI space, following the mockup `fishing-anim.html`.
- **Splitting the work.** Break the work into a plan with `superpowers:writing-plans` once the user approves this doc.
