# Raja Muara (project 3, part B): Arlo's memories, Father's rod, the King of the Estuary and the brass hook

Date: 2026-12-05. Picked by Praffi from the mock `docs/superpowers/specs/2026-12-05-raja-muara-mock.html` (mock B):

- every proposal in it, as drawn;
- A for both of its questions: Arlo tells the memories in the fishing view, and a failed pull lets Raja Muara come
  again another clear night.

Arlo's lines were written by Neon (Antigravity Gemini 4 Neon) at Praffi's request, reviewed, and approved by Praffi.

## Why

Part A gave the post-game a running clock, weather, the moon and the tide. Part B gives the post-game its first
mythic. Raja Muara is the one tied to Satria's own story: he has carried Father's brass hook in his lip for twenty
years.

The decisions of 2026-12-03 (`GAME-CONTEXT.md`) already set the encounter:

- Daniel's rod, a clear night, and only with Arlo there;
- a pull with Arlo too, and a fish too big to land;
- he surfaces, gazes at Satria, and the hook comes free into Satria's hand;
- the hook's three uses: the flashback card in the bag, hanging at home and on the title, and opening the deep sea;
- afterwards he sometimes passes as a friend, and the journal counts "seen again".

What the decisions did not say, the mock settled: how Satria gets Father's rod and learns the conditions (five
memories Arlo tells, one a day), what each screen looks like, and what happens when the pull fails.

How it works today:

- **The fishing view.** `FishingView.Show(arloHere, rng, thrown)` loops `Cast`: Ready, Casting, Flying, Waiting,
  Bite, Fighting, Card. `NextFish()` picks the biting fish from `FishTable.Bite(bait, phase, rain, dozing)`.
- **Arlo in the view.**
  - He speaks only subtitles, through `Talk(JettyMoment)` → `JettyTalk.Line`, at three moments: Caught, LongWait,
    LostRare.
  - `Main.Talk.Say(...)` does show a full talk box over the view (checked in a capture for the mock), and the clock
    stops while it is open (`Main.ClockRuns`).
  - Arlo is in the view when `Place.Who("arlo")` has pose `fish` or `sit`. In the post-game that is at night, in the
    morning and at dusk. At midday he tends his boat.
- **The bar.** `ReelBar` already has `ReelKind.Mythic`: a 30 px zone, a 20 px fish, lunges warned 0.8 s ahead. No
  fish uses it yet (`KindOf` returns Common or Star).
- **The catch card.** `FishingView.ShowCatch` shows a tag with a pin: the fish's name and its size.
- **Tackle.**
  - `FishData.Rods = { bambu, kayu, merah }`. Their colours are `RODS` in `ArtSource/fishing-view.js` and their icons
    are `fish/tackle_rod_<id>`.
  - `Catches` keeps the chosen tackle and every record in its own PlayerPrefs key (`fishing`). It is kept across New
    Game.
- **The bag.**
  - `Keepsakes.All[id].Sides` are turned with A/D in the bag's closer view. Each side has art, what Satria sees, and
    a note.
  - No side does anything when picked today.
- **Cards.** `Card.Show(lines)` plays a postcard or a "time moves" card.
- **The journal.** `Book` has three ribbon tabs (`BookSection { Malam, Ikan, Langka }`), drawn in `book.js`.
- **Places.**
  - The family photo is the `photo` hotspot in `satria_home`.
  - The title is `Main.Title` with the `ui/title` logo and `TitleCast`.
  - Post-game-only items are shown by `Place.FollowStory`, as the jetty bench is.

## Goals

### Arlo's memories

- Arlo tells five memories of Daniel, at most one per post-game day.
- He tells today's memory in the fishing view, after Satria's first cast that day:
  - when the float has landed and Satria is waiting;
  - only when Arlo is there and Satria is awake.
- A missed day loses nothing. The next memory waits for the next day Satria fishes with Arlo. "Day" is `Game.Day`.
- **While he tells it:**
  - each line is a talk box with Arlo's portrait, Space or click to go on;
  - the clock stops, as for any talk box;
  - no fish bites; the wait for the bite pauses and resumes after;
  - Arlo's pose in the scene is `talk`.
- Arlo's usual subtitles go on as now between memories, and on the days after the fifth.

### Father's rod

- **The gift.** At the `*` in the fifth memory, a card shows like the catch card:
  - title "Father's old rod";
  - line "Dark teak, brass rings, a D on its grip.";
  - footer "Into Arlo's tackle box".
- **In the tackle box.**
  - The rod becomes the fourth rod in the Rods row and is chosen at once.
  - It is cosmetic for ordinary fish, like the others. Raja Muara takes a hook only on this rod.
- **Its look:** dark teak with brass rings and a small brass reel. Satria holds it in the world too, when he takes the
  rod out on the jetty (`WorldRod`).

### Raja Muara rises

- **Conditions.** He is the next bite once all of these hold, whichever cast that falls on:
  - the chapter is the post-game;
  - Father's rod is chosen;
  - the phase is Night;
  - the night sky is clear: no cloud, rain or fog in the sky Satria sees;
  - Arlo is there;
  - Satria is awake;
  - he has not been met yet;
  - he has not got away tonight;
  - the rod was not given today.
- **The held breath.** Partway through the wait, before the bite:
  - the swell, the ripples and the plankton freeze;
  - the fishing music fades out;
  - Arlo's lamp flickers;
  - Arlo whispers line (a) as a subtitle.
- **The bite and the pull.**
  - The bite: the "!" mark, a deep splash, and Satria's startled panel.
  - Arlo steps behind Satria and hauls on the rod with him, and shouts line (b).
  - The pull is the mythic bar (`ReelKind.Mythic`) with his big silhouette in the water.
- **The meter fills.** He is not landed:
  - he surfaces beside the jetty's end;
  - he gazes at Satria and blinks, and Arlo says line (c);
  - the brass hook comes free from his lip and flies in an arc into Satria's hand (pose `inspect`);
  - he sinks back, and Arlo says line (d).
- **Then the hook's card:**
  - title "Father's brass hook";
  - line "Worn smooth. A D scratched on its shank.";
  - footer "Into the bag · a gold page in the journal".
- **The meter empties:**
  - he dives with a heavy ring, and the line goes slack without snapping;
  - Arlo says line (e);
  - he will not rise again tonight, but can on any later clear night with the same conditions.
- The music comes back after the card or the escape.

### The brass hook

- **In the bag.** It has three sides:
  - front: "Father's brass hook. Worn smooth by twenty years of salt.";
  - shank: "A D, scratched in with a net needle.";
  - point: "The barb is filed down. It never needed to hold."
- **The flashback card.**
  - On the shank side the hint adds "I to look closer". Inspect opens a sepia photo card: young Daniel holding the
    hook up to Arlo on the jetty at dusk.
  - The card can be opened again from the bag at any time.
- **At home.** It hangs on a nail under the family photo above Father's sofa. The `photo` hotspot gains a post-game
  line about it.
- **On the title.** On the post-game title it hangs from the E of ONCE on a short string, swaying slowly.
- **The journal.** It gains its gold page for Raja Muara, with:
  - his drawing;
  - a "Met" stamp and the day he was met;
  - Arlo's tale in a line;
  - "Seen again N×".

### Raja Muara as a friend

- After he is met, about 1 in 3 clear-night sessions has him pass once under the jetty while Satria waits. His
  glowing spots drift slowly under the water.
- He cannot be hooked again.
- When Arlo is there, he says "Look, there he goes again. Come to say hello."
- Each pass adds one to the journal's "seen again".

## Non-goals

- Fitting the hook to Father's rod, and the deep sea it opens, are part C, with Si Gigi Batu. The other mythics and
  the mermaid come later too.
- Story chapters do not change. Father's rod, the memories and Raja Muara exist only in the post-game.
- Raja Muara is never a catch: no catch record, no size, nothing to keep in the net.
- No UI ever states his conditions. Arlo's memories are the only hint.

## Anti-goals

- A held breath that feels like a bug, such as a frozen game. The lamp, the whisper and the silence must read as
  deliberate.
- Raja Muara looking like an ordinary fish scaled up, or floating flat on the water. He is old and huge, half under
  the surface, as the mock draws him.
- A memory interrupted by a bite, or cut short.
- A failed pull that feels like a punishment. Arlo laughs, and there is another clear night.
- Lines that sound written by a machine. The approved script is used as it stands.

## Constraints

- Unity 6.6, C#, the project in `game/`. Every asset is made from scratch in code (`game/ArtSource/`), never
  AI-generated:
  - Father's rod and its icon;
  - Raja Muara;
  - the hook's three sides and its small art;
  - the photo card;
  - the nail;
  - the title hook;
  - the journal's gold page and tab;
  - Arlo's haul pose;
  - the rumble and the ting.
- `ART.md` holds: whole pixels, the kit's outlines, no dark palette.
- Lines are English in code and translated in `Resources/Lang/id.json`. The playthrough language test must keep
  passing.
- One talk box holds two lines of text. Every memory line fits; the builder checks each in the box.

## Approaches (considered)

The behaviour was chosen in the mock. What is left is where the new state and the encounter live:

- **A · A small `RajaMuara` rule set and a mythic path in the existing cast** (my pick).
  - `Catches` keeps the fishing progress, kept across New Game like the journal:
    - memories told;
    - the day of the last memory;
    - Father's rod owned;
    - the day it was given;
    - mythics met (each with its day and "seen again" count);
    - the night he last got away.
  - A static class (`Fishing/RajaMuara.cs`) answers the questions as pure functions of that state and the world:
    "is a memory due", "does he bite now", "does he pass this session".
  - `FishingView.Cast` asks them at the two points that exist already, after landing and at the bite, and branches
    into a `Memory` step or a `Mythic` path. Everything else (the clock, the talk box, the bar, the card) is reused.
- **B · A separate encounter scene** that takes over from the fishing view when he bites. It is cleaner in isolation,
  but it would duplicate:
  - the scene's light and weather;
  - Satria's and Arlo's poses;
  - the bar;
  - the wave in and out.

  It would also break the held breath, which must happen inside the live scene.
- **C · Keep the progress in the story save (`Game`).** Father's rod is tackle and the met mythic is a journal page,
  and both already live in `Catches` and survive New Game. Splitting them would let the journal show a met page
  while the tackle box has no rod.

## The design

### State (`Catches`)

`Catches.State` gains:

| Field | Type | Meaning |
|---|---|---|
| `Told` | int | memories told, 0 to 5 |
| `ToldDay` | int | `Game.Day` of the last memory told |
| `RodDay` | int | the day Father's rod was given; 0 while not given |
| `Mythics` | `Dictionary<string, Mythic>` | met mythics: `MetDay`, `SeenAgain` |
| `EscapedDay` | int | the night Raja Muara last got away |

- Father's rod is in the Rods row once `RodDay > 0`. `FishData.Rods` gains `ayah`, and `Tackle` hides it until then.
- Reading an old `fishing` key fills the new fields with their defaults, as `Catches` already does for unknown values.
- The hook is a keepsake in `Game.Bag`, which New Game clears. Whenever the post-game begins with Raja Muara met and
  no `hook` in the bag, the hook is put back.

### The rules (`Fishing/RajaMuara.cs`)

- `MemoryDue(arloHere, dozing)`: post-game, Arlo here, awake, `Told < 5` and `ToldDay != Game.Day`.
- `Rises(arloHere, dozing)`: every condition under "Raja Muara rises".
  - "Clear" reads the live sky (`Sky.Now`, the `WeatherMix` the clock blends): no overcast, rain or fog. A fog day's
    night after the fog has lifted counts as clear, and a clear night stops counting while tomorrow's cloud or fog
    rolls in over its last minutes. This is what the player sees, and what memory 4 promises.
  - "Tonight" is `EscapedDay == Game.Day` and "today" is `RodDay == Game.Day`.
- `Passes(rng)`: post-game, met, Night, a clear sky as above, and a 1 in 3 roll made once at the session's start.

### The memory step (in `FishingView.Cast`)

- After the float lands, before the wait starts, the view checks `MemoryDue`. When it is due:
  1. Arlo's pose turns to `talk`.
  2. Each line of memory `Told + 1` is said with `Main.Talk.Say("Arlo", "arlo", line)` and awaited.
  3. At `*` in the fifth: the rod card (the catch tag reused, with a footer line), `RodDay = Game.Day`, and
     `Catches.Rod = "ayah"`. Satria's rod in the scene becomes Father's at once.
  4. After the last line: `Told++`, `ToldDay = Game.Day`, and the wait runs as normal.
- **No leaving mid-memory.** While a memory's talk box is open, Esc does nothing; Satria can leave once it ends. If
  the game quits mid-memory, `Told` has not changed, so the memory is told in full next time.
- **Input.** Today `Main` asks `Fishing.Handle()` before `Talk.Handle()`, and the view takes every key while it is
  open, so a talk box over it gets no Space or click. The view hands input to the talk box while one is open.

### The encounter (in `FishingView.Cast`)

- **Deciding.**
  - When each cast's wait starts, `Rises` is checked. If true, this cast's fish is Raja Muara.
  - The wait is drawn as usual, and the held breath starts 3 s before the bite.
  - If a condition fails during the wait (the night turns to morning, or Satria dozes), the held breath does not
    start and an ordinary fish bites.
- **Held breath** (3 s):
  - `Shot.Still` stops the scene's swell, ripples, plankton and striders;
  - the music fades out over 1 s;
  - the lamp flickers, a few dark frames;
  - subtitle (a).
- **Bite.**
  - `Beat.Bite`, the "!" mark, a big splash, the startled panel, and a deep rumble.
  - The bite window is 3 s, longer than an ordinary fish's. Missing it counts as an escape.
- **Fight.**
  - `new ReelBar(ReelKind.Mythic, rng)` with Raja Muara's silhouette, which is wider than the bar's fish.
  - Arlo's pose is `haul`, standing behind Satria with his hands on the rod. Subtitle (b) at the start.
- **Met** (the meter is full). A scripted sequence of about 9 s, with no input:
  1. he surfaces beside the jetty's end, half under the water, as the mock draws him;
  2. he gazes and blinks twice; subtitle (c);
  3. the hook leaves his lip in an arc to Satria's hand, with a ting; Satria's pose is `inspect`;
  4. he sinks with a slow ring; subtitle (d).

  Then the hook's card. Then `Mythics["raja_muara"] = { MetDay = Game.Day }`, the hook goes into the bag, and the view
  returns to Ready.
- **Escape** (the meter is empty or the bite was missed):
  - he dives with a heavy ring; the line slackens;
  - Arlo laughs, subtitle (e);
  - `EscapedDay = Game.Day`, and the view returns to Ready.
- The music fades back in after the card or the escape.

### Raja Muara's art

- Ported from the mock's drawing (`makeKing` / `drawKing` in the mock's script) into `ArtSource`, exported under
  `fish/` as sprite strips:
  - surfaced: body and head, with the eye open, half-closed and closed;
  - the hook in his lip;
  - the underwater silhouette with its glowing spots, for the bar and the friendly pass.
- The part under the water line is tinted with the dithered two-step mix the mock settled on.

### The bag, the card, home, the title and the journal

- **The bag.** `Keepsakes.Side` gains an optional `Card` (the id of a photo card). On a side with one:
  - the closer view's hint adds "I to look closer";
  - Inspect plays the card.

  The photo card is a new kind in `Card`: a sepia picture with a caption ("Daniel & Arlo, the jetty").
- **The photo** is drawn in code from the jetty at dusk with young Daniel (Daniel's `wave` pose) and Arlo (`cheer`),
  graded sepia, as the mock's photo was.
- **Home.**
  - A `hook_nail` item in `satria_home`, shown by `FollowStory` in the post-game once he is met, under the family
    photo.
  - The `photo` hotspot in the post-game then says: "The family photo, and under it, on a nail, Father's brass hook.
    Home at last."
- **The title.** When he is met and the save is in the post-game, a small hook sprite hangs from the E of ONCE on a
  1 px string. It sways on a slow sine.
- **The journal.**
  - A fourth ribbon tab, `Legenda`, gold. It appears only once a mythic has been met.
  - It holds Raja Muara's gold page:
    - his drawing;
    - the "Met" stamp with "Day N";
    - "The old guardian of the estuary. He gave Father's hook back.";
    - "Seen again N×".

### Arlo's lines

These are the approved script. English is the key in code; the Bahasa goes into `id.json`.

**Memory 1 · The brass hook**

1. I watched your father make his own hook from a broken radio hinge. Bent it over a flat stone. / Dulu aku lihat
   ayahmu bikin kail sendiri dari engsel radio rusak. Ditekuknya di atas batu pipih.
2. Then he filed the barb till his sleeves shone with yellow brass dust. / Lalu mata kailnya dikikir sampai lengan
   bajunya penuh serbuk kuningan.
3. He scratched a D on the shank with my net needle. "So the fish knows who it's borrowing from." / Batangnya digores
   huruf D pakai jarum jaringku. "Biar ikannya tahu dia pinjam dari siapa."
4. I told him fish can't read. He just shrugged and tied it straight onto his line. / Kubilang ikan tak bisa baca. Dia
   cuma angkat bahu, lalu langsung diikatnya ke senar.

**Memory 2 · The boat radio**

1. One dusk I found your father's boots sticking out from under my boat's middle bench. / Suatu senja, cuma sepatu
   ayahmu yang kelihatan dari bawah bangku tengah perahuku.
2. He'd bolted a little tin radio under the seat, wrapped in oilcloth against the spray. / Rupanya dia memasang radio
   kaleng kecil di kolong bangku, dibungkus terpal biar tahan cipratan.
3. The dial glowed amber in the dark hull, crackling out tomorrow's squall before the wind turned. / Lampunya menyala
   kuning di gelap perahu, berderak bilang besok ada badai sebelum angin berubah.
4. Wouldn't take a fish for it. Just borrowed my knife to strip the wire and walked off with it. / Dia tak mau kubayar
   ikan. Cuma pinjam pisauku buat kupas kabel, lalu terbawa pulang.

**Memory 3 · The night you were born**

1. The night you were born, your father sat right where you are now. Still in his house slippers. / Malam kau lahir,
   ayahmu duduk persis di tempatmu sekarang. Masih pakai sandal rumah.
2. His hands shook so bad he couldn't tie a hook. I had to knot his line for him. / Tangannya gemetar sampai tak bisa
   mengikat kail. Aku yang harus mengikatkan senarnya.
3. When word came down the cliff steps, he dropped the rod right here and ran without his coat. / Begitu kabar turun
   dari tangga tebing, jorannya jatuh di sini. Dia lari, jaketnya tertinggal.
4. I reeled it in after. A tiny silver mullet on the end, no bigger than your float. / Kugulung senarnya pelan-pelan.
   Di ujungnya ada belanak perak kecil, sebesar pelampungmu.
5. I dropped it back in for you. Watch your float. Could be its grandson. / Kulepas lagi atas namamu. Lihat
   pelampungmu itu. Jangan-jangan cucunya.

**Memory 4 · The keeper of the estuary**

1. One clear night, your father turned his lantern out right here. Stars sat flat on the black water. / Suatu malam
   cerah, ayahmu mematikan lenteranya di sini. Air hitam rata, penuh pantulan bintang.
2. Then a slow wake rolled out of the estuary mouth, wide as my boat, with no wind at all. / Lalu ada riak lebar lewat
   di mulut muara, selebar perahuku. Padahal angin tak bertiup.
3. He swore an old fish guarded the estuary. Said clouds keep it down. Only rises on a clear night. / Katanya ada ikan
   tua penjaga muara ini. Dia tak suka mendung, cuma naik kalau malam cerah.
4. I called it driftwood. Daniel didn't argue. Just watched the dark water go flat again. / Kubilang itu cuma kayu
   hanyut. Daniel tak membantah. Cuma menatap air gelap sampai rata lagi.

**Memory 5 · Father's rod**

1. One clear night, twenty years back, that fish took your father's brass hook right off this jetty. / Suatu malam
   cerah, dua puluh tahun lalu, ikan itu menyambar kail kuningan ayahmu di dermaga ini.
2. Both of us braced on his rod till the planks groaned. Then the line cracked like a dry branch. / Kami berdua menahan
   jorannya sampai papan berderit. Lalu senarnya putus seperti dahan kering.
3. Daniel sat back laughing. "Let him keep it. He can hand it back to my boy one day." / Daniel malah duduk tertawa.
   "Biar dia simpan. Nanti dia kembalikan ke anakku."
4. He never fished with it again. Hung it in my boat store, for when you were grown. Here. / Sejak itu tak pernah dia
   pakai. Digantung di gudang perahuku, untuk kalau kau sudah besar. Nah, ini.
5. `*` (the rod card)
6. Bring it on a clear night, when I'm here. Took two of us last time. I'm not missing it. / Bawa ke sini di malam
   cerah, waktu aku ada. Dulu saja kami berdua. Aku tak mau ketinggalan.

**The encounter** (subtitles)

- (a) Hush. The sea just went dead still. Both hands on the rod. / Ssst. Lautnya mendadak diam. Pegang jorannya pakai
  dua tangan.
- (b) Don't let up! Brace your boots and pull with me! / Jangan kendur! Tahan kakimu di papan, tarik sama-sama!
- (c) Easy now. Look at his eye. He knows whose son you are. / Tenang. Lihat matanya itu. Dia tahu kau anak siapa.
- (d) The D's still on the shank. Kept his word, that old fish. / Huruf D-nya masih ada. Menepati janji juga ikan tua
  itu.
- (e) Ha! He beat your father too. He'll be back another clear night. / Ha! Ayahmu dulu juga kalah. Malam cerah lain
  dia pasti naik lagi.
- The friendly pass: Look, there he goes again. Come to say hello. / Lihat, dia lewat lagi. Menyapa, katanya.

**Cards, the bag, home and the journal**

| English | Bahasa |
|---|---|
| Father's old rod | Joran tua Ayah |
| Dark teak, brass rings, a D on its grip. | Kayu jati gelap, cincin kuningan, huruf D di gagangnya. |
| Into Arlo's tackle box | Masuk ke kotak pancing Arlo |
| Father's brass hook | Kail kuningan Ayah |
| Worn smooth. A D scratched on its shank. | Aus dan halus. Ada huruf D tergores di batangnya. |
| Into the bag · a gold page in the journal | Masuk ke tas · halaman emas di jurnal |
| Father's brass hook. Worn smooth by twenty years of salt. | Kail kuningan Ayah. Aus dihaluskan garam dua puluh tahun. |
| A D, scratched in with a net needle. | Huruf D, digores pakai jarum jaring. |
| The barb is filed down. It never needed to hold. | Mata kailnya dikikir tumpul. Memang tak pernah perlu menahan. |
| I to look closer | I untuk melihat lebih dekat |
| Daniel & Arlo, the jetty | Daniel & Arlo, dermaga |
| The family photo, and under it, on a nail, Father's brass hook. Home at last. | Foto keluarga, dan di bawahnya, di sebuah paku, kail kuningan Ayah. Akhirnya pulang. |
| The old guardian of the estuary. He gave Father's hook back. | Penjaga tua muara. Dia mengembalikan kail Ayah. |
| Met · Day {0} | Ditemui · Hari {0} |
| Seen again {0}× | Terlihat lagi {0}× |

## What is checked

Tests are written first:

- **The rules** (`RajaMuara`, pure):
  - a memory is due only in the post-game, with Arlo there and awake, at most once per day, up to five;
  - `Rises` is false when any single condition is false, and true when all hold;
  - `Passes` needs met, Night and Clear.
- **The memories** (PlayMode, in the fishing view):
  - the first cast of a day with Arlo there opens memory 1's talk box, and no fish bites while it is open;
  - the clock does not move while it is open;
  - a second cast the same day tells nothing;
  - Esc during a memory does not leave the view;
  - closing the view mid-memory (the game quitting) keeps `Told`.
- **The rod:** after memory 5, the rod is owned and chosen, it is in the Rods row, and it is not there before.
- **The encounter** (PlayMode, with the dice seeded):
  - on a clear night with the rod and Arlo, the first bite is Raja Muara on a mythic bar;
  - after an ordinary catch at dusk, the first bite once night falls is Raja Muara;
  - on a fog day's night, after the fog has lifted, he rises;
  - a full meter puts the hook in the bag and marks him met, with no catch record;
  - an empty meter sets `EscapedDay`, and a second cast that night bites an ordinary fish;
  - the next clear night he rises again;
  - on a cloudy night, without Arlo, without the rod, or while dozing, an ordinary fish bites.
- **The hook:**
  - the bag's shank side shows the inspect hint, and Inspect opens the photo card;
  - after New Game and back to the post-game, the hook is in the bag again.
- **The friend:** with him met, on clear nights about a third of sessions see a pass (seeded), and each pass adds one
  to `SeenAgain`.
- **Language:** every new line has its Bahasa (the existing playthrough language check, extended to these lines).
- **Captures**, each judged against the mock before it ships:
  - the memory talk box over the fishing view;
  - the tackle box with the rod;
  - the held breath;
  - the pull with Arlo;
  - the gaze;
  - the hook in hand;
  - the bag's three sides and the photo card;
  - the hook at home;
  - the title;
  - the gold page;
  - a friendly pass.
- The full PlayMode suite.

## Built in slices (one PR each, in this order)

1. **The memories and Father's rod:** the `Catches` fields, `RajaMuara.MemoryDue`, the memory step, the five scripts,
   the rod card, and the rod in the tackle box and the world.
2. **Raja Muara rises:** `Rises`, the held breath, the mythic bite and pull with Arlo's haul pose, the met sequence,
   the escape, Raja Muara's art, and the sounds.
3. **The brass hook:** the keepsake's sides, the photo card from the bag, the hook at home and on the title, and the
   journal's gold tab and page.
4. **The friend:** the pass under the jetty and "seen again".

Each slice ships on its own. The post-game stays playable between them: after slice 1 the rod waits for slice 2.

## Left to the builder

- The exact timings inside the held breath and the met sequence, as long as the met sequence stays near 9 s and has no
  input.
- Raja Muara's strips and their frame counts, matched to the mock by capture.
- How `Shot.Still` freezes each moving thing in the scene.
- Arlo's `haul` pose: two frames in `chars.js`, behind Satria with his hands on the rod.
- The rumble, the ting and the lamp flicker's pattern.
- Where the hook sprite sits on the E of ONCE, read off a capture of the title.
- The journal page's layout inside the existing book art.

## Calls I made (Praffi to check)

- He is the next bite once every condition holds, on any cast, not only the session's first. A player fishing from
  dusk into night meets him without leaving the jetty. (The mock said "the first bite of that session".)
- "Clear night" is the sky the player sees, not the day's rolled weather, so a fog day's night after the fog lifts
  counts.
- A memory cannot be left halfway: Esc waits for its last line.
- Raja Muara does not rise on the day the rod is given, so the fifth memory's "Bring it on a clear night" points to
  another night.
- If a condition fails during the wait (the night turns, or Satria dozes), an ordinary fish bites and the night is
  not spent.
- Missing the bite window counts as an escape for tonight, the same as an empty meter.
- The memories, the rod and the met page are kept across New Game, like the journal's fish. A New Game does not retell
  the memories or take back the rod.
- The friendly pass happens while Satria is awake or dozing. Arlo's line comes only when he is there.
- The journal's gold tab appears only once a mythic has been met, so the book never shows an empty section.
- The rod's id is `ayah`. Everything on screen calls it "Father's old rod".
- Memory 5's fourth line is cut to fit the box in Bahasa ("Sejak itu tak pernah dia pakai…"), with the same meaning.
