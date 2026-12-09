using System;
using System.Linq;

namespace Shop
{
    /// <summary>
    /// One of the sea's mythics after Si Gigi Batu, as the project-3 mock (docs/superpowers/specs/
    /// 2026-12-09-project-3-rest-mock.html) has them: who he is, Arlo's tale of him (the only hint to when he comes), the
    /// sky and the hour he comes in, Arlo's lines through the encounter, how he fights on the bar, the card once he is met
    /// and the trace he leaves in the world. Each beat of his encounter is the shared one (<see cref="MythBeats"/>).
    /// </summary>
    public sealed class Myth
    {
        /// <summary>His id among the mythics met (<see cref="Catches.Met"/>), and the prefix of his art (fish/&lt;Id&gt;_*).</summary>
        public string Id;
        public string Name;
        /// <summary>What he is, under his name on the gold page.</summary>
        public string Epithet;
        /// <summary>Arlo's tale of him, a talk box a line.</summary>
        public string[] Tale;
        /// <summary>The sky and the hour he comes in.</summary>
        public Func<bool> Comes;
        /// <summary>The weather and the hour as the gold page writes them.</summary>
        public string Weather;
        /// <summary>Arlo's subtitles: at the first sign of him, in the held breath, as he rises, and as he leaves.</summary>
        public string Sign, Breath, Rise, Leaving;
        /// <summary>He fills Satria with awe rather than fear: Satria stands and stares instead of being thrown back.</summary>
        public bool Awe;
        public ReelKind Reel;
        /// <summary>What he leaves in the world once met: its world item, the label its hotspot shows, and its line.</summary>
        public string Trace, TraceLabel, TraceText;
        /// <summary>Where the trace is, as the gold page writes it.</summary>
        public string TraceAt;

        /// <summary>The card once he is met; he is never a catch.</summary>
        public (string Title, string Line, string Footer) MetCard => (Name, "Met", "A gold page in the journal");
    }

    /// <summary>
    /// The mythics after Si Gigi Batu, in the order Arlo tells their tales, and the rules they share: Arlo tells one tale a
    /// day once Si Gigi Batu is met, and a mythic comes in his own sky and hour on Father's rod with the brass hook, with
    /// Satria awake, till he is met, and not again the day one got away.
    /// </summary>
    public static class Myths
    {
        public static readonly Myth NagaKabut = new()
        {
            Id = "naga_kabut", Name = "Naga Kabut", Epithet = "The dragon in the morning fog",
            Tale = new[]
            {
                "When the fog's as thick as milk and the lighthouse is gone, don't cast into it.",
                "Captain Bram swears he once saw a rope drifting past out there. Until the rope turned its head.",
            },
            Comes = () => Game.Phase == Phase.Morning && Sky.Now.Fog >= .5f,
            Weather = "Thick fog, morning",
            Sign = "...Something's moving in the fog. Keep your eyes on the float.",
            Breath = "The lighthouse is gone. Don't move, son.",
            Rise = "Satria! Above you!",
            Leaving = "The fog let you go. It doesn't let everyone go.",
            Reel = ReelKind.Coil,
            Trace = "naga_scale", TraceLabel = "Big scale", TraceText = "Cold, and it shines like the inside of a shell.",
            TraceAt = "The jetty's rail",
        };

        public static readonly Myth SiMataMalam = new()
        {
            Id = "si_mata_malam", Name = "Si Mata Malam", Epithet = "The eye under the moonless sea",
            Tale = new[]
            {
                "On a night with no moon, don't hang your lantern too low.",
                "Something down there likes the light.",
            },
            Comes = () => Game.Phase == Phase.Night && Almanac.Moon(Game.Day) == 0 && Sky.Now.Rain + Sky.Now.Storm < .5f,
            Weather = "New moon, night",
            Sign = "...Did you see that? Under the lantern.",
            Breath = "The lantern's going out. Don't move, son.",
            Rise = "Satria! The arms! Stay back!",
            Leaving = "It only wanted the light. Not us. Not tonight.",
            Reel = ReelKind.Jerk,
            Trace = "squid_rings", TraceLabel = "Sucker rings",
            TraceText = "Round, as big as a palm. From something that held this post.",
            TraceAt = "The jetty's lantern post",
        };

        /// <summary>Every mythic after Si Gigi Batu, in the order of Arlo's tales.</summary>
        public static readonly Myth[] All = { NagaKabut, SiMataMalam };

        public static Myth Get(string id) => All.FirstOrDefault(m => m.Id == id);

        /// <summary>Arlo tells the next tale now: in the post-game, with him here and Satria awake, on a day after Si Gigi
        /// Batu was met, one a day, till every tale is told.</summary>
        public static bool TaleDue(bool arloHere, bool dozing) =>
            Game.Chapter == Game.PostGame && arloHere && !dozing && Catches.Met(SiGigiBatu.Id) is { } gigi && gigi.MetDay < Game.Day
            && Catches.Tales < All.Length && Catches.TaleDay != Game.Day;

        /// <summary>The tale Arlo tells next.</summary>
        public static Myth NextTale => All[Catches.Tales];

        /// <summary>He is the next bite: in the post-game once Si Gigi Batu is met, in his sky and hour, on Father's rod with
        /// the brass hook fitted, with Satria awake, till he is met, and not again the day a mythic got away. Arlo need
        /// not be here; any bait will do.</summary>
        public static bool Rises(Myth m, bool dozing) =>
            Game.Chapter == Game.PostGame && Catches.Met(SiGigiBatu.Id) != null && Catches.HookDay > 0
            && Catches.Rod == FishData.FathersRod && !dozing && Catches.Met(m.Id) == null && Catches.EscapedDay != Game.Day && m.Comes();

        /// <summary>The mythic who comes to the next cast, or null.</summary>
        public static Myth Rising(bool dozing) => All.FirstOrDefault(m => Rises(m, dozing));
    }
}
