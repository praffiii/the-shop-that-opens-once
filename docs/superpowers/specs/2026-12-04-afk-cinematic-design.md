# AFK cinematic: the film Satria's dozing turns into

Date: 2026-12-04. Status: approved by Praffi on 2026-12-04.
Builds on `2026-12-03-jetty-fishing-core-design.md`, `2026-12-03-fishing-reel-bar-design.md` and the `Fishing at Arlo's jetty`
decisions in `GAME-CONTEXT.md`. This is what is left of project 2 (the bold visuals and the cinematic AFK).

Reference mocks (open them in a browser):

- `docs/superpowers/specs/2026-12-04-afk-cinematic-mock.html`: the film over real game frames. Round 2, with all four
  additions on and camera A, is the approved look.
- `docs/superpowers/specs/2026-12-04-underwater-shot-mock.html`: the underwater shot before an AFK bite, with the
  reworked strike. Approved.

## Why

The decision of 2026-12-03 says AFK plays as a film: an automatic camera director, letterbox and a caption. Today,
when Satria dozes off nothing changes on screen except the Z's over his head and the rod fishing by itself. The fishing
view is the game's chill side activity, and the dozing state is where it should be most chill: something to leave on
and watch. Praffi approved the film's look from the mocks: the camera picks shots like a nature documentary, the
picture gets a lens and a film grade, and once in a while the camera goes under the water to watch the fish come to the
bait.

## Goals

- When Satria dozes off, the fishing view becomes a film: letterbox bars slide in, a caption names the place, and an
  automatic director cuts and dissolves between shots of the scene that is already being drawn.
- The look matches the approved round 2 of the mock: focus and depth, a film grade, slow handheld motion with
  dissolves, and a zoom of at most 2x.
- Before some AFK bites the camera goes under the water: the fish swims in, circles, nibbles twice, strikes and fights,
  and the film cuts back to the surface as it is lifted out.
- Any key or click wakes Satria, as now, and the film gives the screen back at once.
- Awake play does not change at all.

## Non-goals

- No change to what AFK catches: commons only, no bar, no faces, the catch rising as a line. `AfkLandsOnlyCommons`
  keeps passing unchanged.
- No new 3D camera angles. The world's sprites are drawn for one camera pitch (`Art.Pitch`, 35°), so the director only
  crops, pans and zooms the flat 320x180 picture.
- The post-game sky turning from dusk to night during the film is left to project 3, which brings the post-game's
  flowing clock. The film uses whatever light the scene has.
- No new sound. The mock has none either; muffling the sea while the camera is under water is a follow-up idea, not
  part of this work.
- No settings toggle for the film. (A reduced-motion setting may want one later.)

## Anti-goals

- A film that feels like a zoomed screenshot: blocky pixels at 3x or 4x, stair-stepping pans.
- A film that fights the player: a press that is swallowed, a delay before the controls come back, keys hidden while
  Satria is awake.
- Effects leaking out of the film: blur, grade, vignette or grain on awake play, the world, or the UI.
- Repetition that tires: the same two shots every cast, or the underwater shot so often it stops being special.

## Constraints

- **`ART.md` rule 2 (no blur, no gradients, no filters) and rule 3 (no dark overlays).** The film's focus blur, grade,
  vignette and grain break both on purpose. They are camera effects on the AFK film only, approved by Praffi from the
  mock. The art itself stays crisp: nothing is baked into a sprite or a texture file, and nothing shows outside the film.
  This exception is recorded in `GAME-CONTEXT.md`.
- **Whole pixels in the art, smooth camera.** The underwater picture is drawn at 320x180 in whole pixels, like the
  rest of the fishing scene. The camera's crop moves smoothly (camera A), and the zoom never goes over 2x.
- **No URP depth of field.** The fishing view is one flat texture on a `RawImage`, so the camera's DOF has nothing to
  work on. The focus is built from UI layers instead (below).
- **Fishing never calls `MovePhase`, never marks a flag and never saves a checkpoint.** The film is view-only state.
- **Frame budget.** The fishing scene is drawn on the CPU every frame. The film's extra work (one blur and the grade
  over 320x180) must stay small: target under 2 ms on Praffi's Mac in the editor.

## Approaches considered

1. **CPU effects plus UI layers (picked by Praffi).** `FishingScene` adds the grade and a blurred copy of its frame on
   the CPU, as it already does the bloom. The crop is the `RawImage.uvRect`. The focus band, the dissolve, the
   letterbox, the caption, the subtitle, the vignette and the grain are ordinary UI layers over the picture. No shader,
   no render texture, and every piece can be read and tested in C#.
2. **A UI shader.** One fragment shader would crop, blur by depth, grade and add grain and vignette in a single pass,
   closest to the mock's canvas filters. It adds the project's first custom shader, a material to keep in step with the
   canvas, and effects that tests can only check through screenshots.
3. **Pre-rendered.** Not possible: the scene is live (the fish, the weather, the company and the catch change).

## The design

### When the film runs

- The film is on while `FishingView.Dozing` is true. It comes in over 1 s when Satria dozes off and goes out over
  0.35 s when he wakes (the mock's `awake` ramp). Everything below scales with that ramp: the bars' height, the crop
  (eased back to the whole picture), the blur, the grade, the vignette and the grain.
- Waking works exactly as now: any key or click sets `(dozing, woke) = (false, true)` and that press does nothing else.
  The keys card comes back as the bars slide out.
- If he wakes while the camera is under the water, the film cuts straight to the surface (whole picture) and the bars
  slide out. A cut reads as being startled awake.

### The director

A small class of its own, `FishingFilm` in `Scripts/Fishing/`, with no Unity objects in it so tests can drive it
directly. Each frame `FishingView` gives it the beat, the seconds into the beat, the light, whether Arlo is there, where
the float landed and the underwater schedule (below). It answers with the take: the crop (centre and zoom in art px),
the focus line, and, during a dissolve, the outgoing take and how far the dissolve has gone.

The shots, with their centres and zoom as `x, y, zoom` in the 320x180 picture, and the line in focus. These are the
mock's values. Where the scene has a constant for the same place, the director uses the constant, so the shots follow if
the jetty moves.

| Shot | From | To | Focus y | Notes |
|---|---|---|---|---|
| Wide | 160, 90, 1 | 160, 91, 1.08 | 108 | The cast flying and the first 2 s of waiting |
| Satria asleep | 183, 101, 2.6 | 183, 100, 2.9 | 104 | Around `CourierX` and `Feet` |
| Arlo fishing | 114, 104, 2.4 | 124, 103, 2.4 | 106 | Only when Arlo is on the jetty |
| Sky | see below | 18 px higher | the sun or moon | A tilt up toward `light.Sun`, or else `light.Moon`, zoom 2 |
| Reflection | 140, 150, 2.4 | 196, 150, 2.4 | 150 | A slow pan along the water under the jetty |
| Float | land.x, land.y - 1, 3.2 | land.x, land.y - 1, 3.5 | land.y - 1 | On `shot.Land` |
| Bite | land.x, land.y - 2, 3.4 | same | land.y - 1 | A hard cut, no dissolve |
| Fish up | 222, 98, 1.6 | 224, 97, 1.7 | 98 | The Landing beat |
| Shown | 188, 93, 2.4 | 188, 92, 2.6 | 100 | The Card beat; the catch line goes to the subtitle |
| Fish home | 196, 122, 2 | 210, 134, 2 | 140 | The Releasing beat, toward `FishingScene.Entry` |

- The sky shot uses the mock's tilts where it has them: dusk from 250, 74 to 250, 56 (focus 62) and night from
  246, 52 to 246, 34 (focus 22). Morning and midday follow the same idea toward the sun: an 18 px tilt up that ends with
  the sun in the upper part of the frame, kept inside the picture.
- Every zoom is capped at 2 after the shot's own ease, so the values above over 2 read as "as close as allowed" (as in
  the mock). The crop is clamped inside the picture.
- Each shot eases from its *from* to its *to* over its length (smoothstep). A small handheld drift is added on top:
  `x += sin(c·0.31)·1.1 + sin(c·0.83)·0.4`, `y += sin(c·0.47)·0.7`, with `c` the film's own clock.
- **While waiting**, after the first 2 s of wide, the director holds each shot for 5 s and dissolves into the next over
  0.75 s, in the order Satria asleep, Arlo, Sky, Reflection, Float. The order carries on across casts (it does not
  restart at Satria every cast), and Arlo is skipped when he is not there. Without a sun or a moon (rain), the Sky shot
  is skipped too.
- **The beats after waiting** each have their own shot, entered with a hard cut: the bite is a surprise, and the
  catch beats are short. Flying and Ready show the wide shot.
- **The catch line** ("+ Belanak  24 cm") shows as a subtitle centred in the bottom bar from the Card beat until shortly
  into Releasing, instead of rising over the fish. Arlo's lines during the film show the same way, as
  "Arlo: …" in the bottom bar, instead of his bubble.
- **The caption** fades in over the first 5 s of each film (each time Satria dozes off): "Arlo's Jetty" and, smaller
  under it, the light and the chapter, for example "dusk · Night 4". In the post-game, where nights are not counted yet,
  only the light. Both go through `Lang`, so they read in Indonesian ("Dermaga Arlo", "senja · Malam ke-4") when the
  game is.

### The picture: crop, focus and dissolve

The picture is built as two identical *rigs*, the current take and the outgoing one (used only during a dissolve).
Each rig is:

1. a **soft** `RawImage` showing the blurred copy of the frame, bilinear, with the take's crop;
2. over it, a **focus band**: a `RectMask2D` across the full width, around the focus line, with vertical softness,
   holding a **sharp** `RawImage` (the scene's own texture, point filtered) with the same crop.

The band is ±10·zoom art px around the focus line and its softness is 26·zoom art px, both converted to canvas pixels,
which is the mock's mask. The crop is the `uvRect`: `(sx / 320, 1 - sy / 180, sw / 320, -sh / 180)`, keeping today's
flip. The sharp layer of the current rig is the existing `picture` (still named `"scene"`), so tests and the layout code
keep finding it. With the film off, the band covers the whole picture, the soft layer is hidden and the second rig is
off: awake play draws exactly as now.

A dissolve shows the outgoing rig over the current one with its `CanvasGroup` alpha going from 1 to 0 (smoothstep).
Both rigs show the same live frame, only cropped and focused differently, as in the mock.

### The grade, on the CPU

`FishingScene.Draw` gains one input, how far the film is on (0 to 1). When it is above 0, after the bloom:

- a **film glow**: the whole frame (not only the brights), averaged at quarter size and softened with the bloom's
  buffers, screened back at 0.22 of the film amount and slightly brightened (the mock's `blur(12px) brightness(1.1)`);
- **contrast and saturation**, `1 + 0.08·film` and `1 + 0.12·film`, per pixel;
- a **blurred copy** of the finished frame into a second texture, `FishingScene.Soft` (320x180, bilinear). The blur
  radius follows the take's zoom so the background looks about as soft as the mock's at each zoom.

The comic panel, the catch bar and the wave are not drawn while dozing anyway, so the grade never touches them.

### UI layers over the picture

In order, bottom to top, all inside the picture's area and all off when the film is off:

- **Vignette**: one small texture made in code (an alpha ramp, bilinear) stretched over the area, colour `#140a1e`,
  reaching 0.5 alpha at the edges.
- **Grain**: four 160x90 noise textures made once in code (seeded, so it is deterministic), cycled at 12 fps, point
  filtered, at about 0.1 alpha. The mock blends it as overlay; the UI's normal blend is close enough at this strength,
  and the builder compares the two.
- **Letterbox**: two ink bars (`#0b0a0d`), 23 art px each at full strength, sliding in from the top and bottom edges.
- **Caption** and **subtitle**: the game's font with the ink shadow `Look` already uses, in cream (`#fffaf0`) and warm
  cream (`#f1dcbc`).

The keys card hides while the film is on and comes back as it goes.

### The underwater shot

**When.** The first full AFK cast of each film goes under the water, then every other one: the count starts again
each time Satria dozes off, and a cast he dozed off in the middle of does not count.Praffi chose every other
(2026-12-04). The decision is made at the start of Waiting: the cast must begin
with Satria already dozing. Its wait is then rolled from 8 to 14 s instead of 4 to 14 s, so the whole sequence fits. A
cast he dozes off in the middle of plays on the surface.

**What is known early.** The fish has to be on screen before it bites, so for an underwater cast `FishingView` rolls the
fish (`FishTable.Bite` with `afk: true`, then `Roll`) at the start of Waiting instead of at the bite. Awake casts and
surface AFK casts roll at the bite as now, so awake play and the seeded tests keep their dice.

**The timeline**, counted back from the bite (the end of Waiting), as in the mock:

| Part | Length | What happens |
|---|---|---|
| Approach | 2.6 s | Wide (zoom 1 to 1.05). The fish swims in from the left toward the bait |
| Circle | 1.0 s | The camera is now close (zoom 2, focus on the bait). The fish circles in |
| Nibble, nibble | 0.9 s each | Two small bites at the bait; the float above dips |
| Strike | 1.7 s | The lunge, the hooked run, the pull up head first |
| Cut | | Back to the surface for the Landing beat, which plays whole |

- The approach starts 5.4 s before the bite. The two nibbles are this cast's `twitches`: they are set to the nibbles'
  times, so the tick sound and the ring on the surface come with them.
- The strike starts at the bite. While the strike plays, the dozing bite lasts its 1.7 s instead of `AfkAnswer`
  (0.3 s), and the bite window is at least that long, so the fish is never lost to the window. The Landing beat then
  plays whole, on the surface.
- **Waking during an underwater cast.** Before the strike (the approach, the circle or the nibbles), the underwater
  cast is called off: the film cuts to the surface, the early fish is thrown away, and the fish is rolled at the bite
  as on any awake cast, so ★ fish are possible again. The longer wait and the nibble times stay, since they are already
  on the clock. During the strike, the fish has already taken the bait, so the bite counts as answered: Satria, now
  awake, reels it on the bar like any common he answered himself. He never loses it to a window he had no time to
  see.
- **The strike**, from its start `s`:
  - `s < 0.18`: a lunge onto the bait;
  - `0.18–0.7`: hooked. The fish flips to face left, runs down and to the left (−46, +22 px) shaking its head (±0.26 rad
    at 14 Hz). The line is taut from the float to its mouth, and the float goes under, leaving a ring on the surface;
  - `0.7–1.7`: it is pulled up head first toward the float, eased in, at −0.75 ±0.3 rad at 10 Hz, swimming at 20 fps,
    shaking off bubbles.
- From the circle on, the camera stays close (zoom 2) and, once the fish is hooked, follows it (70% of the way to the
  fish, eased in over 0.4 s). The handheld drift continues.

**The picture**, drawn by `FishingScene` itself at 320x180 in whole pixels, when the take says the camera is under
water. It reuses the scene's float, line and fish sprites:

- the surface at y 40 with its underside in the light's `Hi` colour and glints, and the sky a few rows above it;
- the jetty deck at y 27–36 with an ink outline and plank ends every 9 px, and at night the lantern on the post at
  x 168;
- posts at x 52, 108 and 164, bleached above the water and wet below, with barnacles, mussels and a caustic dash;
- the deck's shadow on the water, one band darker with a slanted edge;
- depth in five bands starting at y 43, 62, 84, 106 and 128;
- a far ridge one step lighter than the water, and a school of seven tiny fish;
- stepped light shafts (four at dusk, two at night) that sway by a pixel;
- the seabed: a sand ramp at about y 146, pebbles, two rocks, weed swaying in steps, motes and bubbles;
- the bait on the hook at (214, 110), the float at x 214, the line up and to the left to the rod;
- the fish: the game's own swim frames (`FishArt.Frame`), placed by their centre, turned in 15° steps with
  nearest-neighbour rotation, the hook's glint at the mouth. The mouth is found from the sprite's head end, not fixed
  per fish;
- at night, plankton (`#9ff3ff`, `#e0fbff`) lights up round the bait when it is touched and round the fighting fish.

Each of the six lights needs an underwater palette (deep water, sand, weed, wood above and below the water, shells and
shafts). Dusk and night are the mock's. Morning, midday, rain and rain at night are new, drawn in the same structure from
each light's sea colours, and shown to Praffi as stills for approval before the work is merged.

The underwater picture is flat-coloured and outlined like the rest of the scene. The film's focus, grade, vignette and
grain go over it as over the surface; its focus line is the bait's y (110).

## What changes, by file

- `Scripts/Fishing/FishingFilm.cs` (new): the director.
- `Scripts/Fishing/FishingScene.cs`: the film amount input, the grade, the `Soft` texture, the underwater picture, and
  a rotated blit for the fish.
- `Scripts/UI/FishingView.cs`: the two rigs, the UI layers, the underwater schedule (wait, early roll, twitches, the
  longer dozing bite), subtitles in place of the rising line and the bubble, and hiding the keys card.
- `GAME-CONTEXT.md`: the decisions below.
- No new art files: everything is drawn in code at run time. No save data changes.

## Tests

Focused tests, in the PlayMode assembly (the project has no EditMode assembly):

- **The director, driven directly.** The crop stays inside the picture and the zoom never goes over 2, for every shot and
  every light. Arlo's shot is skipped without him and the sky shot without a sun or moon. The waiting order carries on
  across casts. The bite and the catch beats cut; only waiting shots dissolve.
- **The film comes and goes.** Seeded and with `Time.captureDeltaTime`, Satria dozes: the bars appear and the caption
  shows. A key press wakes him: within 0.35 s the bars are gone, `picture.uvRect` is the whole picture again, the keys
  card is back, and the press did not cast.
- **Awake play is untouched.** Through a whole awake cast and fight, the bars never show and `picture.uvRect` stays the
  whole picture.
- **An underwater cast.** Dozing at the start of Waiting on an underwater turn: the scene is under water before the
  bite, the fish drawn under water is the fish that lands, the catch lands (it is never lost to the bite window), and
  the surface is back for the Landing beat.
- **Waking under water.** Waking before the strike cuts back to the surface at once and the fish is rolled at the
  bite with the awake odds; waking during the strike goes straight to the bar with the fish that was under water.
- `AfkLandsOnlyCommons` and the rest of the fishing suite keep passing.

Live evidence for the look: captures of the film at dusk and night, side by side with the mock's frames, and stills of
the underwater picture in all six lights. Frame time measured in the editor with the film on.

## Decisions to record in `GAME-CONTEXT.md` (2026-12-04)

- The AFK film's look, as approved in the round 2 mock: focus and depth, a film grade, slow handheld motion with
  dissolves, a zoom cap of 2x, and camera A (a smooth push).
- The underwater shot before an AFK bite, with the reworked strike, as approved in its mock.
- The `ART.md` exception: the film's blur, grade, vignette and grain are camera effects on the AFK film only.
- The post-game sky turning from dusk to night during the film comes with project 3's flowing clock.
- Built with CPU effects and UI layers, not a shader.

## Settled with Praffi

1. **How often under water?** Every other AFK cast, the first full one of each film included (Praffi, 2026-12-04).
   Every cast would make it most of the film (a cast is about 15–20 s, the underwater part 7 s); one in three keeps it
   special but leaves long gaps.

## Left to the builder

- The blur radius per zoom, the film glow's strength and the grain's alpha, tuned by comparing captures with the mock.
- The four new underwater palettes, within `ART.md` rules 3 and 4.
- Where exactly the subtitle fades in and out within Card and Releasing.
- Whether the caption's chapter word comes from an existing chapter label or a new `Lang` entry.
