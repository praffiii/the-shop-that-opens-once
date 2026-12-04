# The post-game almanac and weather (part A, slice 2) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Each post-game day has one weather, worked out from a saved seed and never chosen. The places show it:

- clear;
- cloudy, with a greyer grade and thick cloud shadows;
- drizzle;
- storm, with heavier slanting rain, a darker grade, lightning and thunder, and wind;
- fog, a pale veil thicker away from Satria.

The moon and the tide follow the day. Daniel's radio gives tomorrow's forecast, and it is always right.

**Architecture:**

- `Almanac` (`Core/Almanac.cs`) is pure: weather, moon, tide and forecast from `(seed, day)`, and the weather's mix at
  a time of day.
- `Sky` (`Core/Sky.cs`) shows a mix in the world:
  - shader globals (`_Rain`, `_Storm`, `_Fog`, `_FogAt`);
  - `Grade`'s overcast;
  - the rain's amount and weight;
  - the storm's lightning;
  - the ambience.
- `Main.TickClock` hands `Sky` the mix each frame in the post-game. Every chapter start resets it to clear.
- `Game.Seed` is made the first time the post-game starts, and saved.

**Tech Stack:** Unity 6.6, C#, HLSL (`Pixel.shader`), ArtSource JS (pixel art and synthesized sound), NUnit PlayMode
tests through Unity MCP.

**Spec:** `docs/superpowers/specs/2026-12-04-living-postgame-design.md`, sections "The almanac", "Weather in the world",
"The radio", "What is checked" and "Built in slices" (slice 2).

## Global Constraints

- Post-game (chapter 9) only. The story chapters keep their weather: Night 4's drizzle, as built, and every other
  chapter dry.
- Odds by day:

  | Weather | Ordinary day | High-tide day |
  |---|---|---|
  | Clear | 45 | 33 |
  | Cloudy | 20 | 20 |
  | Drizzle | 15 | 15 |
  | Storm | 8 | 20 |
  | Fog | 12 | 12 |

- `Moon(day) = (day - 9) mod 8`: 0 is new, 4 is full. `HighTide(day)` is true when the moon is 0 or 4.
- The weather changes only at a new day: over the night's last 60 s it blends to tomorrow's.
- Fog comes in over the last 120 s of the night before a fog day and lifts over the last 120 s of its morning.
- Lightning comes every 8 to 20 s while it storms, with the thunder after a beat. Readable art: no dark palette
  (`ART.md`).
- The radio's lines, in English with their Indonesian in `id.json`:

  | Tomorrow | Line |
  |---|---|
  | Clear | "Clear skies all day tomorrow, and a calm sea." |
  | Cloudy | "Thick cloud from the west tomorrow, but no rain." |
  | Drizzle | "Drizzle from first light tomorrow. Take an umbrella." |
  | Storm | "A storm from the south tomorrow. Fishermen, moor your boats." |
  | Fog | "Thick fog before dawn tomorrow, lifting by midday." |
  | High tide tomorrow, as a second line | "And a high tide tomorrow night." |

- Every picture and sound is made in `game/ArtSource/` and exported.

## Review Focus

1. Coming back to the title and starting a story chapter after a stormy post-game: no fog, storm grade or lightning
   left over.
2. Indoors (a closed room) on a storm or fog day: no veil and no storm grade. The thunder is still heard.
3. The night's last minute before a new weather: the rain fades in or out and does not pop. Its ambience follows.
4. The odds hold over many days and many seeds, not only for one seed.
5. A save from slice 1 (no `"seed"`) still loads. The post-game then makes a seed once and keeps it.

---

### Task 1: The almanac and the seed

**Files:** Create `Core/Almanac.cs`. Modify `Core/Game.cs` (`Seed`, save and load `"seed"`, made in
`StartChapter(PostGame)`). Test: create `Tests/PlayMode/AlmanacTest.cs`.

**Interfaces (produces):**

```csharp
public enum Weather { Clear, Cloudy, Drizzle, Storm, Fog }
public readonly struct WeatherMix { public readonly float Overcast, Rain, Storm, Fog; } // each 0..1
public static class Almanac
{
    public static Weather WeatherOn(int seed, int day);
    public static int Moon(int day);
    public static bool HighTide(int day);
    public static string[] Forecast(int seed, int day);       // tomorrow's line, then the tide's when it is high
    public static WeatherMix Mix(int seed, int day, float seconds);
}
// Game
public static int Seed { get; set; }                        // 0 until the post-game first starts
```

`Mix`:

- Each weather's own mix is:
  - Clear: none;
  - Cloudy: overcast;
  - Drizzle: overcast and rain;
  - Storm: overcast, rain and storm;
  - Fog: none, plus its fog.
- Over 1380–1440 s today's mix blends linearly to tomorrow's.
- A fog day's fog is 1 until 240 s, then falls to 0 at 360 s. The night before a fog day, the fog rises from 0 at
  1320 s to 1 at 1440 s. The fog is the larger of the two.

- [ ] Write `AlmanacTest`:
  - `TheSameDayHasTheSameWeather`.
  - `TheOddsHold`: 10,000 ordinary days and 10,000 high-tide days, over days 9 on and seeds 1 to 4. Each weather's
    share is within 1.5 points of its odds.
  - `TheMoonGoesRoundInEightDays`:
    - `Moon(9) == 0` and `Moon(13) == 4`;
    - `HighTide` is true on days 9, 13 and 17 and false on day 10.
  - `TheRadioIsRight`: for days 9 to 40, `Forecast(seed, d)[0]` is the line for `WeatherOn(seed, d + 1)`, and it has a
    second line exactly when `HighTide(d + 1)`.
  - `TheWeatherTurnsAtTheEndOfTheNight`:
    - a storm day before a clear day: `Mix` at 1000 s has storm 1, at 1410 s storm .5, at 1440 s storm 0;
    - a fog day: fog 1 at 0 s, .5 at 300 s, 0 at 360 s;
    - the day before a fog day: fog .5 at 1380 s.
  - `TheSeedIsMadeOnceAndKept`:
    - `NewGame`, then `StartChapter(PostGame)`: `Seed != 0`;
    - `Save`, `Load` and `StartChapter(PostGame)`: the same seed;
    - a save without `"seed"` loads and then gets one.
- [ ] Run. Expected: compile error (no `Almanac`).
- [ ] Implement. Use an integer hash of seed and day (splitmix-style) mod 100. Run `AlmanacTest` and `ClockTest`.
  Expected: pass. Commit `feat(postgame): an almanac of weather, moon and tide from a saved seed`.

### Task 2: Cloud, drizzle and storm in the world

**Files:**

- Create `Core/Sky.cs`.
- Modify:
  - `Core/Grade.cs`: overcast thickens the clouds and softens the sun's shadows;
  - `Resources/Shaders/Pixel.shader`: `_Storm`;
  - `UI/Rain.cs`: `Amount`, `Heavy`, the storm's streaks;
  - `Core/Sound.cs`: `amb_storm` while it storms, and `Weather()` to re-pick the ambience;
  - `Core/Main.cs`: tick, and reset at every chapter start.
- ArtSource:
  - `export-cast.js`: `rain_streak_storm`, three streaks at slope 1/2, 10 to 18 px;
  - `audio.js`: a `storm` ambience, heavy rain under the sea wind gusting.
- Test: create `Tests/PlayMode/PostGameWeatherTest.cs`.

**Interfaces:**

```csharp
public static class Sky
{
    public static WeatherMix Now { get; }
    public static void Show(WeatherMix mix, bool closed, Vector2 courier); // closed: a room with a roof
    public static void Clear();                                            // every chapter starts clear
    public static bool Stormy => Now.Storm >= .5f;
}
```

`Show`:

- Sets `Main.Raining = Rain > 0` only when it changes, then calls `Sound.Weather()`.
- Sets `Rain.Amount = Rain` and `Rain.Heavy = Storm / Rain` (or 0).
- Outdoors:
  - `_Rain` is the larger of Rain and Overcast × .45;
  - `_Storm` is Storm;
  - `Grade`'s overcast is Overcast, re-applying the grade.
- Closed rooms: all of these are 0.

`Grade`:

- Clouds become `Lerp(c, Min(1, c × 2.5), overcast)`, so a cloudy night stays clear of cloud shadows.
- The shadow tint goes `Lerp(tint, Lerp(tint, white, .7), overcast)`.

Shader: `s *= lerp(1, float3(.8, .83, .93), _Storm)`, before the lamps.

- [ ] Write `PostGameWeatherTest`. Every test runs through `PostGameTest.Run`, with `Game.Seed = 7` and the day set by
  searching for the first day with that weather.
  - `ACloudyDayGreysTheSquare`: at midday on the square:
    - `_Rain` is between .3 and .6;
    - `Main.Raining` is false;
    - `Sky.Now.Overcast == 1`.
  - `AStormDayRainsHard`: on the square:
    - `Main.Raining` is true;
    - `Rain.Heavy == 1`;
    - `_Storm == 1`;
    - `Sound.Ambience == "amb_storm"`.
  - `TheRoofKeepsTheStormOff`: at home on a storm day, `_Storm == 0` and `_Rain == 0`.
  - `TheStoryKeepsItsOwnWeather`: after a storm day, `Main.Begin(4)` gives `_Storm == 0` and `Sky.Now` is clear.
- [ ] Run. Expected: fails (no `Sky`).
- [ ] Implement. Export the art and sound (`python3 ArtSource/export.py cast`, then `sound`). Run
  `PostGameWeatherTest`, `PostGameClockTest` and `NightsTest`. Expected: pass. Commit
  `feat(postgame): cloud, drizzle and storm days in the places`.

### Task 3: Fog

**Files:** Modify `Pixel.shader` (`_Fog`, `_FogAt`) and `Sky.cs`. Test: `PostGameWeatherTest`.

Shader, outdoors and not in a room, after the lamps:

```hlsl
float d = length(floor(floorAt) - _FogAt.xy);
float n = Noise((floor(floorAt) + _Time.y * float2(6, 1.5)) / 70);
float f = floor(saturate((d - 28) / 170 + (n - .5) * .5) * 4) / 4;   // four steps
s = lerp(s, float3(.88, .9, .93), f * .8 * _Fog);
```

- [ ] Tests:
  - `FogLiftsByMidday`: on a fog day on the square:
    - at 0 s, `_Fog == 1` and `_FogAt` is the courier's feet;
    - at 300 s, `_Fog` is between 0 and 1;
    - at midday, `_Fog == 0`.
  - `FogStaysOutside`: at home, `_Fog == 0`.
- [ ] Run, fail, implement, pass. Commit `feat(postgame): fog in the places, rolling in before dawn`.

### Task 4: Lightning

**Files:** Create `UI/Lightning.cs`, made in `Main` right after `Rain`. Test: `PostGameWeatherTest`.

- `Lightning.Strength` is set by `Sky.Show`: the storm's mix.
- While it is at least .5:
  - a flash comes every 8 to 20 s: a full-screen pale blue-white image, peak alpha .55 outdoors and .2 in a closed
    room, falling off over .35 s with a second smaller blink;
  - `thunder` plays .3 to 1.5 s later.
- `Lightning.Flashes` counts the flashes, for tests.

- [ ] Test `LightningStrikesInAStorm`: on the square on a storm day, within 25 game seconds at least one flash comes,
  and `Sound` played `thunder` after it. Use `Lightning.Flashes`, and add `Sound.Last` if no hook exists.
- [ ] Run, fail, implement, pass. Commit `feat(postgame): lightning and thunder in a storm`.

### Task 5: The radio

**Files:** Modify `Chapters/PostGame.cs` and `UI/Talk.cs` (`public string Line`, the shown line, for tests). Add the
lines' Indonesian to `id.json`. Test: `PostGameWeatherTest`.

- In the post-game, `radio` plays `radio_crackle`, waits .5 s, then says each `Almanac.Forecast(Game.Seed, Game.Day)`
  line in a talk box headed "Radio".

- [ ] Test `TheRadioGivesTomorrowsForecast`:
  - on a day whose tomorrow is a high tide, use the radio;
  - the lines shown are `Forecast(seed, day)` in order: two lines.
- [ ] Run, fail, implement, pass. Commit `feat(postgame): Daniel's radio gives tomorrow's forecast`.

### Task 6: Captures, record and ship

- [ ] Run the full PlayMode suite. Restore the runner's artifacts.
- [ ] Take captures with a temporary capture test (not committed):
  - each weather on the square at midday and at night;
  - the coast at dusk;
  - the family room at midday.

  Judge them against the mock (`docs/superpowers/specs/2026-12-04-living-postgame-mock.html`, section 1): readable,
  with the storm darker but not dark and the fog pale. Tune the constants until they hold.
- [ ] Add a GAME-CONTEXT decision dated 2026-12-05. Add devlog `docs/devlog/104-cuaca-post-game.md` with its stills in
  `docs/devlog/img/104/`.
- [ ] Commit `docs(postgame): the weather's decisions and devlog 104`. Push and open the PR with the `pr` skill (no
  review loop).
