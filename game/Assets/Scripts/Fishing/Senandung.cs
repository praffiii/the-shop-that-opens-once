using System.Linq;
using UnityEngine;

namespace Shop
{
    /// <summary>
    /// Senandung Senja, the ant mermaid with a fish's tail, as the project-3 mock has her: never a catch and never a
    /// minigame. In the post-game she sings from the sea off the jetty's end at a dusk without rain: first at the first
    /// dusk Satria fishes once Si Gigi Batu is met, then again two to four days after (from the seed). She comes up to
    /// her waist and sings treading water; her song takes the place of the fishing music; once it is over she gives a
    /// hint at the first mythic not yet met, and leaps back into the sea like a dolphin. Her song is recorded as a mythic met (<see cref="Catches.Met"/>), the first day she was heard and one more
    /// sighting for each song after it, so her journal page is a gold one.
    /// </summary>
    public static class Senandung
    {
        public const string Id = "senandung_senja", Name = "Senandung Senja", Epithet = "The mermaid who sings at dusk";
        public const string Weather = "Dusk, no rain", Songs = "Songs";
        public const string Arlo = "She sings to whoever is listening. Lucky us.";
        /// <summary>Her line once every mythic is met.</summary>
        public const string AllMet = "You've met them all now. So this evening I sang just for you.";
        /// <summary>Seconds of her visit (fish/senandung_senja_motion, 15 frames a second): coming up, her song (her
        /// singing film twice), her words after it (her looking at Satria twice), her leap, and gone by Gone.</summary>
        public const float Come = 2.4f, Song = 20.8f, Speaking = 5.2f, Dive = 4, SongEnd = Come + Song, Gone = SongEnd + Speaking + Dive;
        /// <summary>Every word her page and her visit write.</summary>
        public static readonly string[] Words = { Name, Epithet, Weather, Songs, Arlo, AllMet };

        static Mythic Record => Catches.Met(Id);

        /// <summary>How many of her songs Satria has heard.</summary>
        public static int Heard => Record is { } r ? 1 + r.SeenAgain : 0;

        /// <summary>The days after a song till the next one: two to four, from the seed.</summary>
        static int Gap(int day) => 2 + new System.Random(Game.Seed * 7919 + day).Next(3);

        /// <summary>She sings at this cast's dusk: in the post-game once Si Gigi Batu is met, at a dusk without rain, the
        /// first dusk he fishes and then once the gap after her last song has passed.</summary>
        public static bool Due() =>
            Game.Chapter == Game.PostGame && Catches.Met(SiGigiBatu.Id) != null && Game.Phase == Phase.Dusk
            && Sky.Now.Rain + Sky.Now.Storm < .5f && (Record is not { } r || Game.Day >= r.LastDay + Gap(r.LastDay));

        /// <summary>Her song is heard today.</summary>
        public static void Hear(int day)
        {
            if (Record == null) Catches.Meet(Id, day);
            else Catches.SeeAgain(Id);
            Record.LastDay = day;
            Catches.Save();
        }

        /// <summary>Her hint after the song: at the first mythic not yet met, in the order of Arlo's tales.</summary>
        public static string Hint => Myths.All.FirstOrDefault(m => Catches.Met(m.Id) == null)?.Hint ?? AllMet;

        /// <summary>Her film's frame at seconds into her visit: coming up, singing (looped), looking at Satria (looped),
        /// her leap, then gone (-1).</summary>
        public static int Frame(float t)
        {
            int come = Frames(Come), sing = Frames(Song / 2), look = Frames(Speaking / 2), f = (int)(t * Fps + .001f); // a frame boundary falls on its frame, not a float hair before
            if (t < Come) return Mathf.Min(f, come - 1);
            if (t < SongEnd) return come + (f - come) % sing;
            if (t < SongEnd + Speaking) return come + sing + (f - Frames(SongEnd)) % look;
            return t < Gone ? come + sing + look + Mathf.Min(f - Frames(SongEnd + Speaking), Frames(Dive) - 1) : -1;
        }

        /// <summary>She is singing at seconds into her visit.</summary>
        public static bool Singing(float t) => t >= Come && t < SongEnd;

        const int Fps = 15;
        static int Frames(float s) => Mathf.RoundToInt(s * Fps);
    }
}
