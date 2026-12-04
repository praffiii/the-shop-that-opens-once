using UnityEngine;

namespace Shop
{
    public enum Weather { Clear, Cloudy, Drizzle, Storm, Fog }

    /// <summary>How much of each kind of weather is in the air, each 0 to 1 (Sky shows it).</summary>
    public readonly struct WeatherMix
    {
        public readonly float Overcast, Rain, Storm, Fog;

        public WeatherMix(float overcast, float rain, float storm, float fog)
        {
            Overcast = overcast;
            Rain = rain;
            Storm = storm;
            Fog = fog;
        }

        public static WeatherMix Of(Weather w) => w switch
        {
            Weather.Cloudy => new WeatherMix(1, 0, 0, 0),
            Weather.Drizzle => new WeatherMix(1, 1, 0, 0),
            Weather.Storm => new WeatherMix(1, 1, 1, 0),
            _ => default, // clear, and fog's own veil comes and goes by the hour (Almanac.Mix)
        };

        public static WeatherMix Lerp(WeatherMix a, WeatherMix b, float t) => new(
            Mathf.Lerp(a.Overcast, b.Overcast, t), Mathf.Lerp(a.Rain, b.Rain, t), Mathf.Lerp(a.Storm, b.Storm, t), Mathf.Lerp(a.Fog, b.Fog, t));

        public override string ToString() => $"(overcast {Overcast:0.##}, rain {Rain:0.##}, storm {Storm:0.##}, fog {Fog:0.##})";
    }

    /// <summary>
    /// The post-game's almanac. Each day's weather is worked out from the saved seed and the day, never chosen, so it is
    /// the same each time it is asked and Daniel's radio can tell tomorrow's. The moon goes round in eight days, new on day
    /// 9 (the first day after the story); a new or full moon brings a high tide, and a storm is likelier then.
    /// </summary>
    public static class Almanac
    {
        // the odds out of 100, in the order of Weather: clear, cloudy, drizzle, storm, fog
        static readonly int[] Ordinary = { 45, 20, 15, 8, 12 }, HighTideOdds = { 33, 20, 15, 20, 12 };

        public static Weather WeatherOn(int seed, int day)
        {
            var roll = (int)(Hash((ulong)(uint)seed << 32 | (uint)day) % 100);
            var odds = HighTide(day) ? HighTideOdds : Ordinary;
            for (var w = 0; ; w++)
                if ((roll -= odds[w]) < 0) return (Weather)w;
        }

        /// <summary>The moon's phase, 0 (new) to 7: full at 4.</summary>
        public static int Moon(int day) => ((day - Game.PostGame) % 8 + 8) % 8;

        public static bool HighTide(int day) => Moon(day) % 4 == 0;

        /// <summary>What the radio says tonight: tomorrow's weather, then the tide when it will be high.</summary>
        public static string[] Forecast(int seed, int day)
        {
            var line = WeatherOn(seed, day + 1) switch
            {
                Weather.Cloudy => "Thick cloud from the west tomorrow, but no rain.",
                Weather.Drizzle => "Drizzle from first light tomorrow. Take an umbrella.",
                Weather.Storm => "A storm from the south tomorrow. Fishermen, moor your boats.",
                Weather.Fog => "Thick fog before dawn tomorrow, lifting by midday.",
                _ => "Clear skies all day tomorrow, and a calm sea.",
            };
            return HighTide(day + 1) ? new[] { line, "And a high tide tomorrow night." } : new[] { line };
        }

        /// <summary>
        /// The weather in the air at a time of day: the day's own, turning to tomorrow's over the night's last minute; fog
        /// rolls in over the last two minutes of the night before a fog day and lifts over the last two of its morning.
        /// </summary>
        public static WeatherMix Mix(int seed, int day, float seconds)
        {
            var today = WeatherOn(seed, day);
            var tomorrow = WeatherOn(seed, day + 1);
            var turn = Mathf.Clamp01((seconds - (Clock.DaySeconds - Clock.TurnSeconds)) / Clock.TurnSeconds);
            var mix = WeatherMix.Lerp(WeatherMix.Of(today), WeatherMix.Of(tomorrow), turn);
            const float Roll = 2 * Clock.TurnSeconds;
            var fog = Mathf.Max(
                today == Weather.Fog ? 1 - Mathf.Clamp01((seconds - (Clock.PhaseSeconds - Roll)) / Roll) : 0,
                tomorrow == Weather.Fog ? Mathf.Clamp01((seconds - (Clock.DaySeconds - Roll)) / Roll) : 0);
            return new WeatherMix(mix.Overcast, mix.Rain, mix.Storm, fog);
        }

        // splitmix64's finaliser: every bit of the seed and the day stirs every bit of the roll
        static ulong Hash(ulong x)
        {
            x += 0x9E3779B97F4A7C15;
            x = (x ^ (x >> 30)) * 0xBF58476D1CE4E5B9;
            x = (x ^ (x >> 27)) * 0x94D049BB133111EB;
            return x ^ (x >> 31);
        }
    }
}
