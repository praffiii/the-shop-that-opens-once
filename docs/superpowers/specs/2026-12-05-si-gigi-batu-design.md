# Si Gigi Batu (project 3, part C): Father's brass hook fitted, and the first deep-sea mythic

Date: 2026-12-05. Picked by Praffi from two mocks:

- `docs/superpowers/specs/2026-12-05-deep-sea-hook-mock.html`: option A, the hook fitted once, with a moment;
- `docs/superpowers/specs/2026-12-05-si-gigi-batu-mock.html`: all six beats as drawn, every rule proposal, and the
  broken tooth in the jetty post.

Si Gigi Batu was drawn in code by Neon (Antigravity Gemini 4 Neon) at Praffi's request, after Praffi rejected my own
drawing. Praffi approved every beat. The drawing scripts and their outputs are kept in
`docs/superpowers/specs/2026-12-05-si-gigi-batu-art/`. Running `python3 neon_draw_2.py` and then
`python3 neon_beats.py` there rebuilds the approved images byte for byte.

## Why

Part B ended with Father's brass hook back in Satria's bag. The decisions of 2026-12-03 (`GAME-CONTEXT.md`) say what
the hook is for: it opens the deep-sea mythics, which cannot be met without it. The megalodon "Si Gigi Batu" comes
first.

The roster sets his conditions: a storm at high tide, with a whole fish as bait. It also sets his entrance: a torn fin
cuts toward the jetty, then the jaws rise beside it. The "more frightening" decision sets the rules for his look:

- the frame cannot hold him, so only a jaw or an eye fills it;
- a held breath comes before he rises: the rain stops, Arlo's lamp flickers, and the sea goes still;
- his anatomy is true: rows of teeth, gums drawn back, and the white membrane rolling over the eye;
- sound;
- still no dark palette (`ART.md`).

Part C is where the post-game's weather and tide (part A) first matter for a mythic.

How it works today:

- **The fishing view.**
  - `FishingView.Cast` runs Ready, Casting, Flying, (Telling), Waiting, Bite, Fighting and Card.
  - Raja Muara's path branches off it. When the wait starts, `RajaMuara.Rises(arlo, dozing)` is asked. When true, a
    held breath begins `KingBreath` (3 s) before the bite and leads into `Encounter()`:
    - `KingBite` gives a 3 s bite window;
    - the bar is `Fight(ReelKind.Mythic)`;
    - `Beat.Rising` lasts `KingMet` (9 s) with `Speak` subtitles;
    - then `Catches.Meet` and the gift card (`ShowGift(icon, title, line, footer)`).
  - If he gets away, `GotAway()` plays `Beat.Diving` and calls `Catches.Escape(day)`.
- **The weather in the view.**
  - The view's light is `FishLight.Now()`, built from `Sky.Now`, the live `WeatherMix` that the clock blends.
  - `FishingScene` draws rain from `light.Rain` and `light.Storm`.
  - Lightning flashes through `Lightning.Glare`.
  - `Sky.Stormy` is `Now.Storm >= .5`, and it picks the `amb_storm` bed.
  - `Sound.Hush` silences only the music channels.
- **The tide.** `Almanac.HighTide(day)` is true on new and full moon days, 2 days in 8. On such a day a storm has 20 in
  100 odds, against 8 in 100 on other days. The radio already says "A storm from the south tomorrow" and "And a high
  tide tomorrow night."
- **The kept fish.**
  - On the catch card, K keeps one fish: `Catches.Keep(id)` stores `Catches.Kept`, a species id.
  - While one is kept, the K hint is hidden.
  - Nothing uses the kept fish yet.
- **Tackle.**
  - The `tackle` hotspot on Arlo's jetty (`coast`) opens `Tackle.Show()`.
  - It has three rows: Rod, Bait and Float.
  - Its Bait row lists every `Bait` (`Cacing, Udang, Roti, Nasi, Lumut`).
  - `Catches.GiveRod` already chooses Father's rod (`ayah`) at memory 5, so a player may never reopen the tackle box
    after Raja Muara.
- **The journal.**
  - `Book.Sections` is 4 once Raja Muara is met. The fourth section is the gold `Legenda` with his page (`BuildLegend`,
    `RefreshLegend`).
  - A/D (`Controls.Turn`) and the corner arrows turn sections round in a ring.
- **The jetty in the world.**
  - The jetty is part of `coast`, where its post-game items are shown through `Place.FollowStory`
    (`jetty_bench`, `hook_nail`).
  - The post-game's inspect lines live in `PostGame.Interact`, as `photo`'s does.

## Goals

### The hook fitted (mock A)

- It happens once, in the fishing view, after the float of a cast lands (where Arlo's memories are told), the first
  time three things hold:
  - Father's rod is chosen;
  - the hook is in the bag;
  - it is not fitted yet.
- The gift card shows: "Brass hook fitted · Tied back on Father's old rod, as it used to be." Its footer reads
  "Father's rod reaches the deep sea now", and its icon is the brass hook.
- If Arlo is there, he says: "There, now it's whole. With that hook your father used to reach the deep sea."
- From then on, Father's rod always carries the hook:
  - its tackle slot shows a small hook (`fish/hook_small`);
  - its name is "Father's rod · brass hook".
- There is no Hook row and nothing to take off. The hook stays in the bag as the keepsake it is: the photo card and
  the nail at home are unchanged.

### Arlo's tale

- Arlo tells the tale once, as a short memory in the talk box, after the first cast on a day after the hook was fitted.
  It needs him to be there and Satria to be awake.
- The tale: "Old fishermen say Si Gigi Batu only passes when the sea is angry and the tide runs highest, from dusk
  into the night. Worms won't do for him. He wants a whole fish."
- It is the only hint. Together with the radio's forecast of storm and tide, it is enough to plan for him.

### The bait

- While a fish is kept, the Bait row has a sixth choice, "Whole fish". Its label does not name the kind (amended in
  slice 2: with six baits the label has 78 px, and the approved mock's row says only "Ikan utuh").
- Si Gigi Batu bites only on the whole fish. His bite eats it, whether he is met or gets away: `Kept` is cleared, and
  the K hint comes back so another fish can be kept.
- If the kept fish is gone, a chosen "Whole fish" bait falls back to worms.

### Si Gigi Batu comes

- **Conditions.** He is the next bite at dusk or at night on a post-game day, while all of these hold:
  - the live sky is a storm (`Sky.Stormy`);
  - the day has a high tide;
  - Father's rod with the fitted hook is chosen;
  - the whole fish is the bait;
  - Satria is awake;
  - he is not met yet;
  - he did not get away today.
- **Arlo is not required,** unlike Raja Muara. When Arlo is there, he speaks the subtitles. Without him, Satria faces
  it alone, with no words. The lamp is the jetty's own lantern post (`LanternX`, lit from dusk), not Arlo's, so it
  sinks in the held breath either way.
- **The beats**, as the approved mock:
  1. **Torn fin.** Late in the wait, a V-notched fin cuts the storm sea toward the float, with a vast shadow below
     it. Arlo: (a).
  2. **Held breath.** The rain stops and the storm's sound drops away. The sea goes glassy and the lightning holds.
     The jetty's lamp sinks to an ember. The float is dragged straight under, and the shadow passes under the jetty.
     Arlo: (b).
  3. **The pull.** The mythic bar, heavier and faster than Raja Muara's. It is not drawn: it uses the existing bar
     and silhouette.
  4. **Jaws rise.** The bar is won. In a 3/4 view, the snout overhangs the jetty and the head runs out of the frame.
     Satria's line runs into the corner of the jaw, where the brass hook is caught. Arlo: (c).
  5. **Gaze.** A full-frame cut to the eye alone. The jetty, the lantern and the two ants are reflected in it. Then
     the white membrane rolls up over it at a slant.
  6. **Leaving.** The jaws close and he sinks. The tip of the tail lobe sweeps the surface and slips under. Father's
     hook comes free and stays on the line. Arlo: (d). The card "Si Gigi Batu · Met" shows, and then the rain returns.
- **A failed pull,** or a missed bite window: he dives, and the line goes slack. The whole fish is gone. He can come
  again on the next storm at high tide.

### The tooth

- Once he is met, one of his broken teeth stays lodged in the jetty's end post:
  - in the fishing view, on the end post (art x 192–197);
  - in the world, on the `coast` jetty's end post, as an item shown by `FollowStory` in the post-game.
- In the world it can be inspected: "Hard as stone. That's why they gave him the name."

### The journal

- The gold Legenda section gains a second page, Si Gigi Batu's. A/D turns between the mythics' pages.
- His page holds:
  - his drawing (the torn fin over a dark shape, from his art);
  - the "MET" stamp with "Day N";
  - two lines: "The stone-toothed shark of the deep." and "He left a tooth in the jetty post."
- There is no "seen again": he does not come back as a friend.

## Non-goals

- The other deep-sea mythics (the serpent, the squid, the lantern whale and the island turtle) and the mermaid.
- A new place, a boat or a "deep sea" screen. The deep sea means that Father's hooked rod can meet the deep-sea
  mythics from the jetty.
- Deep-sea ★ fish needing the hook. They keep today's rules.
- Story chapters do not change. All of this exists only in the post-game.
- Si Gigi Batu is never a catch: no record, no size, no keeping.
- No UI states his conditions. Arlo's tale and the radio are the only hints.

## Anti-goals

- A shark that reads as a big fish or as a cartoon. He is judged against the approved mock images, by capture.
- A held breath that feels like a bug. The rain stopping and the silence must read as deliberate: the fin before it
  and Arlo's whisper carry it.
- A dark palette, dithering or noise in his art (`ART.md`). Neon's palette stands.
- A first try that cannot be won. "Heavier and faster" must still suit a player who reels attentively.
- An approach that cannot be planned for. The radio and the tale give everything a player needs.

## Constraints

- Unity 6.6, C#, the project in `game/`.
- Every asset is made in code in `game/ArtSource/` and exported into `game/Assets/Resources/Art/`. Neon's Python is
  the reference drawing, ported to the project's JS art (`px.js`, as `raja-muara.js` is) and checked against the
  reference images.
- `ART.md`: whole pixels, the kit's outlines, no dark palette.
- Lines are English in code and translated in `Resources/Lang/id.json`, and the language check keeps passing. Each
  line fits the subtitle or the talk box.
- Storms at high tide are rare. One post-game day in 20 has one (2/8 × 20/100), and only its dusk and night count. A
  day is 24 real minutes, though the bed and the bench can skip ahead. The rule stays as approved; the radio's forecast is how a player catches it.

## Approaches (considered)

The behaviour was chosen in the mocks. What is left is where it lives:

- **A · A `SiGigiBatu` rule set and a second mythic path in the existing cast** (my pick). This mirrors part B:
  - `Catches` keeps when the hook was fitted and whether the tale was told;
  - a static class (`Fishing/SiGigiBatu.cs`) answers "is the fitting due", "is the tale due" and "does he bite now";
  - `FishingView.Cast` branches to his encounter as it does to Raja Muara's, reusing the wait, the bite window, the
    bar, `Speak` and `ShowGift`;
  - the weather override for the held breath is one value that the view hands to the scene.
- **B · A generic mythic framework** (a `Mythic` base class with conditions, beats and art) built now for the five to
  come. Rejected for now: with only two mythics we cannot yet tell what the five share. The serpent's fog, the squid's
  tentacles and the whale's light differ too much to guess at. A third mythic is the time to extract one.
- **C · A separate encounter scene.** Rejected for the same reason as in part B: the held breath has to stop the rain
  of the live scene.

## The design

### State (`Catches`)

`Catches.State` gains two fields:

| Field | Type | Meaning |
|---|---|---|
| `HookDay` | int | the day the hook was fitted; 0 while not fitted |
| `ToldGigi` | bool | Arlo has told the tale |

- `EscapedDay` is reused: "the day a mythic last got away". Si Gigi Batu needs the hook, and the hook needs Raja Muara
  met, so the two never compete for it.
- Si Gigi Batu's meeting is a `Mythics["si_gigi_batu"]` entry, through the existing `Catches.Meet(id, day)`.
- `Bait` gains `Ikan` (the whole fish). For ordinary bites, `FishTable` treats it as `Cacing`. It is a valid choice only while `Kept != null`. Reading the save with
  `Bait == Ikan` and no kept fish gives `Cacing`.
- All of it is kept across New Game, as part B's progress is.

### The rules (`Fishing/SiGigiBatu.cs`)

- `FitDue`: all of these hold:
  - the post-game;
  - `Catches.Rod == FishData.FathersRod`;
  - `Game.Bag.Contains(RajaMuara.Hook)`;
  - `HookDay == 0`.
- `TaleDue(arloHere, dozing)`:
  - the post-game, with Arlo here and Satria awake;
  - `HookDay > 0 && HookDay != Game.Day`;
  - `!ToldGigi`.
- `Rises(dozing)`:
  - the post-game, `Game.Phase` Dusk or Night, and `Sky.Stormy`;
  - `Almanac.HighTide(Game.Day)`;
  - `HookDay > 0` and the rod is Father's;
  - `Catches.Bait == Bait.Ikan && Catches.Kept != null`;
  - `!dozing`;
  - `Met(Id) == null && EscapedDay != Game.Day`.
- `RajaMuara.Rises` cannot be true at the same time, because it needs a clear sky. No priority is needed.

### The fitting (in `FishingView.Cast`, after the float lands)

- The first cast of a session skips Ready (`Main.GoFishing` throws before the view opens), so the moment plays where
  the memory step does: after the float lands, before the wait. When `FitDue` holds, it plays first, before any
  memory or tale:
  1. `HookDay = Game.Day`;
  2. Arlo's line, if he is here;
  3. then the gift card (`fish/hook`, the lines above).
- `HookDay` is written before the card, so a quit on the card still counts the hook as fitted.
- `Tackle` shows `fish/hook_small` on Father's slot once `HookDay > 0`, and the picked label reads
  "Father's rod · brass hook".

### The tale (in `FishingView.Cast`)

- It follows the memory step's pattern: after the float lands, if `TaleDue` holds, Arlo's pose turns to `talk` and
  the tale is said in the talk box.
- `ToldGigi` is set after its last line. Esc waits for it to end.

### The encounter (in `FishingView.Cast`)

- **Deciding.** When the wait starts, `Rises` is checked and the result kept, as for Raja Muara. It is asked again
  before the fin shows and before the held breath; if it has turned false (the storm passed, or Satria dozed), an
  ordinary fish bites.
- **The fin** shows over the wait's last stretch, about 6 s before the held breath. It travels from the right edge
  toward the float, with its shadow beneath. Subtitle (a), if Arlo is here.
- **The held breath** (3 s):
  - the view's weather is overridden to calm: a `Calm` value (0 to 1) that the scene reads, setting the rain and its
    drops to none, holding the lightning and stilling the swell;
  - the storm and rain sound fades out, and `Sound.Hush` silences the music;
  - the jetty's lamp sinks to an ember (`FishingScene` already darkens it for Raja Muara's held breath, through
    `LampOut`);
  - the float is pulled under, and the shadow passes under the jetty;
  - subtitle (b).
- **The bite.** A 3 s window, as for Raja Muara. The whole fish is eaten here: `Keep(null)`. Missing the window is an
  escape.
- **The pull.** `Fight(ReelKind.Deep)`, a new `ReelBar` setting heavier and faster than `Mythic`: more drain, faster
  and more frequent lunges. It uses the existing mythic silhouette.
- **Met** (the meter is full). A scripted sequence with no input:
  1. the jaws rise beside the jetty, with the line into the jaw corner and the brass hook shown; subtitle (c);
  2. a full-frame cut to the eye; the membrane rolls up;
  3. back to the scene: the jaws close, he sinks, the tail lobe sweeps and slips under, and the hook swings free on
     the line; subtitle (d).

  Then `Catches.Meet("si_gigi_batu", Game.Day)`, the card (title "Si Gigi Batu", line "Met", footer "A gold page in
  the journal", icon the tooth), the calm fading back to the storm over about 2 s, and Ready.
- **Escape.** As `GotAway`: a heavy ring and a slack line, then `Escape(Game.Day)` and the calm fading back. Arlo says
  nothing: his laugh belongs to Raja Muara, and this one is not funny.

### Si Gigi Batu's art

- `game/ArtSource/si-gigi-batu.js` ports Neon's drawing. It is exported under `fish/` as layers the scene composes,
  not as baked frames over a capture:
  - `gigi_fin`: the torn fin and its wake, in two or three frames, and `gigi_shadow`;
  - `gigi_rise`: the 3/4 head and jaws, open and closing, split where the jetty must pass in front of him;
  - `gigi_eye`: the full-frame eye with its reflection, and the membrane in four or more steps;
  - `gigi_tail`: the tail lobe's sweep;
  - `gigi_tooth`, and `gigi_tooth_small` for the post and the card;
  - the Legenda page art `book/legenda_gigi`.
- Neon's palette and shapes are kept. Each layer is checked by capture against the reference image in
  `2026-12-05-si-gigi-batu-art/`.

### The tooth

- **Fishing view:** a `gigi_tooth_small` sprite on the end post while he is met.
- **World:** a `gigi_tooth` item on the `coast` jetty's end post, shown by `FollowStory` in the post-game once he is
  met, and a `tooth` hotspot whose line is in `PostGame.Interact`.

### The journal

- The Legenda section becomes a run of pages, one per met mythic, in the order they were met.
- A/D and the corner arrows step through every page in a ring: … Langka → Raja Muara → Si Gigi Batu → Malam → … The
  gold tab opens the first page.
- `Book.Sections` stays the count of tabs. Turning walks the pages within a section.
- Si Gigi Batu's page is its own build (`BuildGigi` / `RefreshGigi`) over `book/legenda_gigi`, kept simpler than
  Raja Muara's: his drawing, the stamp, the day and the two lines, with no tally.

### The lines

English is the key in code; the Bahasa goes into `id.json`. Arlo's subtitles and the tale were approved in the mock.
The card, the page and the slot copy are my proposals.

| Where | English | Bahasa |
|---|---|---|
| Fitting card, title | Brass hook fitted | Kail kuningan dipasang |
| Fitting card, line | Tied back on Father's old rod, as it used to be. | Diikat lagi di joran tua Ayah, seperti dulu. |
| Fitting card, footer | Father's rod reaches the deep sea now | Joran Ayah kini bisa ke laut dalam |
| Arlo at the fitting | There, now it's whole. With that hook your father used to reach the deep sea. | Nah, sekarang lengkap. Dengan kail itu ayahmu dulu sampai ke laut dalam. |
| Tackle label | Father's rod · brass hook | Joran Ayah · kail kuningan |
| Bait label | Whole fish | Ikan utuh |
| The tale | Old fishermen say Si Gigi Batu only passes when the sea is angry and the tide runs highest, from dusk into the night. Worms won't do for him. He wants a whole fish. | Kata nelayan tua, Si Gigi Batu cuma lewat kalau laut sedang marah dan air naik paling tinggi, dari senja sampai malam. Cacing tidak cukup buatnya. Dia mau ikan utuh. |
| (a) fin | Si Gigi Batu... he only passes when the sea is angry. | Si Gigi Batu... dia cuma lewat kalau laut sedang marah. |
| (b) held breath | ...The rain's stopped. Don't move, son. | ...Hujannya berhenti. Jangan bergerak, Nak. |
| (c) jaws rise | Hold on, Satria! Don't let go! | Tahan, Satria! Jangan lepaskan! |
| (d) leaving | He's seen you. That's enough for him. | Dia sudah melihatmu. Itu cukup buatnya. |
| Met card | Si Gigi Batu · Met · A gold page in the journal | Si Gigi Batu · Bertemu · Halaman emas di jurnal |
| Tooth, inspected | Hard as stone. That's why they gave him the name. | Sekeras batu. Itu sebabnya mereka menamainya begitu. |
| Legenda page | The stone-toothed shark of the deep. / He left a tooth in the jetty post. | Hiu bergigi batu dari laut dalam. / Dia meninggalkan sebuah gigi di tiang dermaga. |

The tale is split over two talk boxes where its Bahasa runs past two lines.

## What is checked

Tests are written first.

**The rules** (`SiGigiBatu`, pure):

- `FitDue`: false without the hook, with another rod, or once fitted; true otherwise.
- `TaleDue`: false on the fitting day, without Arlo, while dozing, or once told.
- `Rises`: false when any single condition is false, and true when all hold.

**The fitting** (PlayMode):

- With the hook in the bag and Father's rod chosen, the first cast's float landing shows the fitting card once and
  sets `HookDay`.
- Later casts, and later sessions, show nothing.
- With another rod chosen, nothing shows until Father's rod is chosen.

**The bait:**

- The Bait row offers "Whole fish" only while a fish is kept.
- An ordinary bite on a whole fish rolls from the worm pool and does not use the whole fish up.
- Si Gigi Batu's bite clears `Kept`.

**The encounter** (PlayMode, with the dice seeded and a seed whose day is a storm at high tide):

- Every condition met makes the bite his, on the `Deep` bar.
- A full meter marks him met, with no catch record.
- An empty meter or a missed window sets `EscapedDay`, eats the bait, and lets the next cast bite an ordinary fish.
- Each of these makes an ordinary fish bite: a storm on a day without a high tide, a high tide without a storm, a
  morning or midday storm at high tide, worms as bait, no fitted hook, or dozing.
- During the held breath the scene draws no rain. After the card, the rain is back.

**The journal:**

- With both mythics met, A/D from Langka reaches Raja Muara's page, then Si Gigi Batu's, then Malam.
- With only Raja Muara met, his page goes straight to Malam.

**The tooth:** the item and its hotspot exist in `coast` only once he is met, and inspecting it says its line.

**Language:** every new line has its Bahasa.

**Captures,** each judged against its approved image before it ships:

- the fitting card;
- the tackle slot;
- the fin;
- the held breath;
- the jaws rising;
- the eye and the membrane;
- the leaving;
- the tooth on the post, in both views;
- the Legenda page.

**The full PlayMode suite.**

## Built in slices (one PR each, in this order)

1. **The hook fitted:** `HookDay`, `FitDue`, the fitting moment, the slot hook and label.
2. **The tale and the bait:** `ToldGigi`, `TaleDue`, `Bait.Ikan` and its row, the fallback to worms.
3. **Si Gigi Batu comes:** `Rises`, the fin, the held breath with `Calm`, the bite, `ReelKind.Deep`, the met
   sequence, the escape, his art and sounds, and the met card.
4. **The tooth and the journal:** the tooth in both views and its inspect line, and the Legenda page with page
   turning. It starts with a mock of his Legenda page and the tooth for Praffi to approve, as Raja Muara's journal
   page had (`2026-12-05-raja-muara-journal-mock.html`). No approved image exists for them yet.

Each slice ships on its own, and the post-game stays playable between them. Slice 3 is the large one. If its art runs
long, the met sequence ships first over placeholder layers, and the layers follow in the same slice's later commits.

## Left to the builder

- Every timing inside the fin, the held breath and the met sequence. The met sequence stays near 10 s, with no input.
- The `Deep` bar's numbers, tuned so that the test's attentive reeler wins it and a careless one does not.
- How each layer splits so the jetty and the rails pass in front of him, read off the reference images.
- The membrane's step count and the eye cut's fade in and out.
- The sounds: a low thrum under the fin, the rain cut, the breach surge and the closing jaws, all synthesized in
  `audio.js`.
- The end post's exact spot in `coast`, read off the jetty's art.
- The icon for "Whole fish" in the Bait row.

## Praffi's answer after the builder check

- **He comes only at dusk and at night,** not at any time of the storm day. Every approved image is a night scene: the
  jetty lamp's light is in his body and its reflection is in his eye, and the lamp is lit only from dusk. The tale says
  so ("from dusk into the night"), and the radio already speaks of "a high tide tomorrow night".

## Calls I made (Praffi to check)

- **The fitting plays in the fishing view, after a cast's float lands,** not when the tackle box closes. Memory 5
  already picks Father's rod, so a player may never reopen the tackle box, and the gift card lives in the fishing
  view. The mock's image is that gift card over the fishing view, where the rod card of memory 5 shows. I amended the
  hook decision in `GAME-CONTEXT.md` to match.
- **The fitting waits for the next session** after the meeting, not the same night. The hook card and then the fitting
  card back to back would blur two moments.
- **The tale is a hint, not a lock.** A player who meets him before hearing it still meets him.
- **Arlo does not haul in this pull.** Satria pulls alone, and Arlo shouts when Arlo is there.
- **Arlo says nothing on an escape.** His laugh was Raja Muara's.
- **Ordinary fish on a whole fish** bite as on worms (`FishTable` reads `Ikan` as `Cacing`), and they do not eat it.
  A whole fish is never a better bait than worms, so it cannot become a way to farm ★ fish after he is met.
- **He is met once and never returns.** Only the tooth stays.
- **The card, page and slot lines** are my drafts.
- **The Legenda section becomes pages within one tab,** turned by A/D in the existing ring.
- **`EscapedDay` is shared between mythics** until a third mythic needs its own.
- **The approved drawing is kept in the repo** as reference (`2026-12-05-si-gigi-batu-art/`, about 1 MB), so the port
  can be checked against it after the scratchpad is gone.
