# The living post-game (project 3, part A): a clock that runs, weather, the moon, the radio and the jetty bench

Date: 2026-12-04. Picked by Praffi from the mock `docs/superpowers/specs/2026-12-04-living-postgame-mock.html`:
items 1 to 5 as proposed, with the radio's forecast and the moon in part A. After the night ends, the day rolls on to
the next morning by itself (choice A).

## Why

The post-game (chapter 9, "Back to Bellwood") is Bellwood with no story. Today it is still frozen like the story:

- time moves only when Satria rests in his bed;
- it never rains or clouds over;
- there is no moon to wait for.

Project 3 brings the mythics, whose conditions are weather, hour, moon and tide. For a player to wait for them, the
world must keep time and weather on its own. The decisions of 2026-12-03 already say so:

- a day runs by itself in 20 to 30 minutes;
- weather is rolled for each new day and is never chosen;
- Daniel's radio gives tomorrow's forecast;
- the moon waxes and wanes;
- the bed and a jetty bench let Satria rest.

This document turns those decisions into a buildable design.

How it works today:

- `Game.Phase` changes only through `Main.MovePhase`: the bed in `PostGame.Interact`, or a story beat in the nights.
  `MovePhase(watched: true)` blends the grade (`Grade.Blend`) over `TurnSeconds` and then `Place.Show()`.
- Weather is one flag, `Main.Raining`. It drives `Rain`, the shader's `_Rain`, the rain ambience and the hall's
  drips. The fishing view picks one of six lights by phase and rain (`FishLight.All`: morning, midday, dusk, night,
  rain, rain_night).
- The moon is a fixed disc in the night light (`FishLight.Moon`), with no phase.
- The dial's nameTag shows `Day {Game.Chapter}`, so the post-game always reads "Day 9". Its hover says "Time moves on
  with the story".
- "Back to Bellwood" always begins at home in bed, in the morning (`Main` → `Begin(Game.PostGame)`).
- Daniel's radio is a hotspot in the family room (`radio`). In the post-game it only chats.

## Goals

- In the post-game, the day runs on its own:
  - morning, midday, dusk and night, 6 real minutes each, 24 minutes a day;
  - the dial's hand creeps through it;
  - the light blends into the next phase over its last 60 s;
  - after the night comes the next morning, a new day, by itself.
- Villagers move to their next phase's places on foot. Leaving villagers walk out through the nearest way out, and
  arriving ones walk in from it. Nobody appears or vanishes in view.
- The clock stops while a talk box, a menu, the journal or the bag is open. It keeps running while Satria fishes,
  awake or in the AFK film.
- Each day has one weather, rolled and never chosen:

  | Weather | Odds | Odds on a high-tide day |
  |---|---|---|
  | Clear (Cerah) | 45% | 33% |
  | Cloudy (Berawan) | 20% | 20% |
  | Drizzle (Gerimis) | 15% | 15% |
  | Storm (Badai) | 8% | 20% |
  | Fog (Kabut) | 12% | 12% |

  - On a high-tide day the storm's extra 12 points come out of Clear.
  - Fog rolls in over the last minutes of the night before and lifts over the last minutes of the morning.
- The moon goes round in 8 days, one shape a day: new, waxing crescent, first quarter, waxing gibbous, full, waning
  gibbous, last quarter, waning crescent. Day 9, the post-game's first day, is a new moon.
  - The moon shows in the fishing view's night sky with its shape, and its light on the sea follows its brightness.
  - At new moon the sky is darker and has more stars.
  - The tide runs high on the nights of the new and the full moon, 2 days in 8.
- Daniel's radio, switched on in the post-game, crackles and then gives tomorrow's forecast: the weather, plus the
  high tide when there is one. The forecast is always right. It never names a mythic.
- A wooden bench on the jetty rests Satria exactly like the bed: Morning, Midday, Dusk, Night, Not yet.
  - He sits, the screen fades, and he wakes on the bench at the start of the chosen phase.
  - Picking a phase that is not later than now means that phase tomorrow: a new day with its own weather. The bed
    follows the same rule.
- The fishing view, and with it the AFK film, follows the world clock:
  - across a phase's last 60 s its light blends to the next;
  - at dusk the sun sets into the sea, and stars, the milky way, the moon, the jetty lantern and the lighthouse beam
    come up slowly;
  - the film's caption turns ("Arlo's Jetty · Dusk" becomes "Arlo's Jetty · Night").
- Coming back through "Back to Bellwood", Satria wakes in his bed on the morning after the last day played. The day
  count, and so the moon, carry on.

## Non-goals

- The story chapters, the prologue and the epilogue keep their story-moved clock and their story weather. Night 4's
  drizzle and Night 5's full moon stay as built. Everything here is for chapter 9 only.
- The mythics, Raja Muara, the mermaid and Daniel's rod come later in project 3. Part A only provides what they will
  read: today's weather, the moon, the tide and the hour.
- Villagers' routines do not change with the weather. On a storm day everyone keeps their phase routine.
- No digital clock or minutes on screen (the GDD's no-timer pillar). The dial's hand is the only clock.
- No weather choice, no weather skip, and no moon or tide shown on the HUD.

## Anti-goals

- The light jumping at a phase turn, or a villager popping in or out in view.
- The clock running behind an open talk box, menu, journal or bag. The player must never lose time reading.
- A forecast that is wrong, or that hints a mythic outright.
- Weather that makes a place hard to read: fog or storm darkness must keep the art readable (`ART.md`: no dark
  palette).
- A storm that looks like the 1952 storm's cutscene. It is ordinary bad weather.

## Constraints

- Unity 6.6, C#, the project in `game/`. Every asset is made from scratch in code (`game/ArtSource/`), never
  AI-generated:
  - the bench's pixels;
  - the moon's shapes;
  - the fog veil;
  - the lightning;
  - the radio's crackle, thunder and storm wind.
- `ART.md` holds: whole pixels, the kit's outlines, no dark palette.
- The game's text is English, with its Indonesian through `Lang`. The radio's lines are English in code and
  translated in the language table.
- The save is the one JSON value in PlayerPrefs (`Game.Save`/`Game.Load`). Its company and product names never
  change.

## Approaches (considered)

The behaviour was chosen in the mock. What is left is how the days' weather is kept:

- **A · An almanac worked out from a seed** (my pick).
  - The save keeps one random seed for the post-game, made the first time it is entered.
  - A day's weather is a pure function of the seed and the day number. The moon and the tide are a function of the day
    alone.
  - Tomorrow's forecast is the same function for day + 1, so it is right by construction.
  - The save gains three numbers (seed, day, time of day), and nothing goes out of step.
- **B · Roll each day and store it.** At each new day, roll tomorrow and keep today's and tomorrow's weather in the
  save. This works too, but it is two more fields to keep in step, and a test cannot ask what day 40 will be.
- **C · Weather by the real calendar.** This ties the game to the player's clock. It breaks "never chosen" (set the
  system date) and gives nothing back.

## The design

### The world clock (post-game only)

- `Game` gains `Day` (9 and on) and the time into the day. In the story chapters `Day` stays the chapter, so the dial
  reads as now.
- A clock ticks in `Main.Update` while the chapter is the post-game and nothing holds the courier. "Holds" means a
  talk box, a menu, the bag, the journal, the pause menu or a rest's fade. Inside the fishing view it always ticks,
  including Arlo's subtitles and the reel.
  - The phase is the quarter of the day: 0–6 min morning, 6–12 midday, 12–18 dusk, 18–24 night.
  - At 24 min the day rolls over to the next morning. `Day` increases by one, and with it the weather, moon and tide.
- **The light.** In a phase's last 60 s, `Grade.Blend(from, to, ...)` runs with the fraction of that minute, so the
  turn is the blend the bed already makes, stretched to a minute. At the turn, `Game.Phase` changes. The music then
  crossfades to the new phase's mood (`Sound.Mood`) and the place re-shows its items for the phase.
- **The dial.** The hand's angle is the day's fraction, so it creeps. The phase's name turns over when the hand enters
  the next quarter, as it does now when the story sweeps it. The nameTag shows `Day {Game.Day}`. Its hover in the
  post-game reads "{Phase}, Day {N}. The day goes on by itself."
- **Villagers at a turn.** For the place the courier is in, the people of the old phase are compared with the new
  phase's people by `Id`:
  - In both: they walk from where they are to their new phase's start or stop. Their job's progress carries over, so
    no pile reappears.
  - Only in the old phase: they walk to the nearest way out (an exit hotspot) and are removed there.
  - Only in the new phase: they are brought in at the way out nearest their start and walk to it.

  Places the courier is not in simply load the new phase when entered, as now.
- **Job progress.** In the post-game a villager's job lasts the day: it is kept per place, person and day, and resets
  with a new day. In the story chapters it stays per chapter and phase, as built in PR #10.
- **Saving.** The game saves at each phase turn and at each new day. The save also keeps the seed, the day and the time
  into the day. "Back to Bellwood" wakes Satria in his bed at the start of `Day + 1`, morning.

### The almanac (weather, moon, tide)

- `Weather(day)`: one of Clear, Cloudy, Drizzle, Storm, Fog. It is drawn from a hash of the seed and the day with the
  odds above, using the high-tide odds on high-tide days.
- `Moon(day) = (day - 9) mod 8`, where 0 is new and 4 is full.
- `HighTide(day)` is true when `Moon(day)` is 0 or 4. The tide is high on that day's night.
- `Forecast(day)` is the radio's line for `Weather(day + 1)`, with the tide clause when `HighTide(day + 1)`:

  | Tomorrow | The radio says |
  |---|---|
  | Clear | "Clear skies all day tomorrow, and a calm sea." |
  | Cloudy | "Thick cloud from the west tomorrow, but no rain." |
  | Drizzle | "Drizzle from first light tomorrow. Take an umbrella." |
  | Storm | "A storm from the south tomorrow. Fishermen, moor your boats." |
  | Fog | "Thick fog before dawn tomorrow, lifting by midday." |
  | + high tide | "...and a high tide tomorrow night." |

These are what the later mythics read:

- a storm at high tide;
- fog before dawn;
- the new moon;
- the full moon;
- clear daytime.

### Weather in the world

The places are top-down and baked, so weather is drawn over them, the way `Rain` is today:

- **Clear:** as now.
- **Cloudy:**
  - the grade goes a little greyer and flatter;
  - the cloud shadows thicken and drift;
  - no sun glints.
- **Drizzle:** today's `Main.Raining`: streaks and splashes, the grey sky, the rain ambience, the hall's drips.
- **Storm:**
  - the rain, heavier and slanting harder in the wind;
  - a darker but still readable grade;
  - lightning: a whole-screen flash with its thunder after a beat, every 8 to 20 s;
  - wind in the ambience.
- **Fog:**
  - a pale veil over the place, thicker far from the courier;
  - it comes in over the last 2 minutes of the night before a fog day and lifts over the last 2 minutes of its
    morning.

Weather changes only at a new day, except for fog. Rolling into the next morning, the old weather fades out and the new
one fades in over the same 60 s as the light.

### The fishing view and the AFK film

- The view's light is the clock's phase light, blended over the turn's 60 s. The blend interpolates the palettes, eases
  the sun and moon along their paths, and fades the stars, glow, lamp and beam in or out. Picking a light at the
  view's start, as today, becomes reading it every frame.
- Weather on the sea:
  - **Cloudy:** the light's cloud deck, and no sun disc or sun road.
  - **Drizzle:** the existing `rain` and `rain_night` lights.
  - **Storm:** the rain lights, heavier rain, a higher, rougher swell and the lightning.
  - **Fog:** a veil that hides the far sea and the horizon.
- **The moon** is drawn with its day's shape: the lit part of the disc and its terminator, in whole pixels. The moon's
  road on the water and its halo scale with the lit part. At new moon there is no disc, the sky goes a step darker and
  more stars show.
- The film's caption names the light as the clock turns.

### The jetty bench

- A plain wooden bench stands at the right side of the jetty, facing the sea. It is drawn in the jetty's kit: bleached
  planks, dark outline. It is a hotspot ("Bench") in the coast's post-game.
- Using it opens the bed's menu. Satria sits, the screen fades, and he wakes sitting on the bench at the start of the
  chosen phase.
- The rule for both the bench and the bed: a phase later than now is today; otherwise it is tomorrow, a new day with
  its own weather and moon.

### The radio

In the post-game, `radio` plays a short synthesized crackle and then speaks `Forecast(Day)` in a talk box headed
"Radio". The clock is stopped while it is open. Outside the post-game the radio is unchanged.

## What is checked

Tests are written first:

- The clock:
  - 6 minutes a phase;
  - it stops while a talk box or the bag is open;
  - it ticks in the fishing view;
  - after 24 minutes it is the morning of the next day.
- The almanac:
  - the same seed and day give the same weather;
  - over 10,000 days each weather is within 1.5 points of its odds, on ordinary and on high-tide days;
  - day 9 is a new moon and day 13 full;
  - the high tide falls on those days;
  - the radio's line matches tomorrow's weather and tide.
- Resting: from dusk, picking Morning wakes on the next day's morning, and picking Night wakes tonight.
- Villagers at a turn:
  - no villager is added or removed more than a step away from a way out;
  - one in both phases walks to their new spot;
  - their job does not restart.
- Save and load keep the seed, the day and the time. "Back to Bellwood" wakes on the morning after.
- The fishing view's light at the halfway point of a turn lies between the two phases' lights.
- Captures:
  - each weather in a square, the coast and an indoor room;
  - the moon's 8 shapes;
  - the fishing view through a dusk-to-night turn;
  - the bench.

  Each is judged against the mock before it ships.
- The full PlayMode suite.

## Built in slices (one PR each, in this order)

1. **The clock:** the running day, the dial's creep, the light's blend, villagers walking between phases, day rollover,
   pausing, saving, and resting by the new rule.
2. **The almanac and the world's weather:** clear, cloudy, drizzle, storm and fog in the places, and the radio.
3. **The fishing view:** it follows the clock, the weather and the moon, and the AFK film's sky turns.
4. **The jetty bench.**

Each slice ships on its own. The post-game stays playable between them.

## Left to the builder

- The exact palettes and densities for cloud, storm and fog, in the world and the fishing view, checked by captures
  against the mock.
- The hash for the seed and day, and where the clock lives (`Game`, or a small `Clock`/`Almanac` pair in `Core/`).
- The bench's exact spot on the jetty, read off a capture, walkable and clear of the fishing spot and Arlo.
- The crackle, thunder and wind sounds, synthesized in `ArtSource`.
- How a villager crossing a phase turn mid-job finds its way, so long as nobody pops in or out in view.

## Calls I made (Praffi to check)

- On a high-tide day, the storm's extra 12 points come out of Clear (45 → 33). The other odds stay.
- A rest that picks the current phase means that phase tomorrow, not a restart of today's.
- "Back to Bellwood" wakes on the morning after the last day played, not mid-day where the player quit.
- The weather lasts the whole day. Only fog comes and goes within it, so a night storm is the day's storm.
- In the post-game a villager's job lasts the day instead of the phase, so a pile does not reappear when the phase
  turns in front of the player.
- The clock runs while Arlo talks inside the fishing view, because those are subtitles, not a talk box.
