namespace Shop
{
    /// <summary>
    /// Si Gigi Batu's part of the post-game, as rules of the fishing journal (<see cref="Catches"/>) and the world. First
    /// of them, Father's brass hook tied back on his rod: once fitted, Father's rod reaches the deep sea, where the
    /// stone-toothed shark lives.
    /// </summary>
    public static class SiGigiBatu
    {
        /// <summary>The card the hook is fitted with, as the gift card shows Father's rod.</summary>
        public static readonly (string Title, string Line, string Footer) FitCard =
            ("Brass hook fitted", "Tied back on Father's old rod, as it used to be.", "Father's rod reaches the deep sea now");

        /// <summary>Arlo, as the hook is fitted.</summary>
        public const string Fitted = "There, now it's whole. With that hook your father used to reach the deep sea.";

        /// <summary>Father's rod in the tackle box once it carries the hook.</summary>
        public const string HookedRod = "Father's rod · brass hook";

        /// <summary>Arlo's tale of Si Gigi Batu, a talk box a line: the only hint to when he comes and what he takes.</summary>
        public static readonly string[] Tale =
        {
            "Old fishermen say Si Gigi Batu only passes when the sea is angry and the tide runs highest, from dusk into the night.",
            "Worms won't do for him. He wants a whole fish.",
        };

        /// <summary>Arlo tells the tale now: in the post-game, with him here and Satria awake, on a day after the hook
        /// was fitted, once.</summary>
        public static bool TaleDue(bool arloHere, bool dozing) =>
            Game.Chapter == Game.PostGame && arloHere && !dozing && Catches.HookDay > 0 && Catches.HookDay != Game.Day
            && !Catches.ToldGigi;

        /// <summary>The tooth he left in the jetty's end post, looked at.</summary>
        public const string Tooth = "Hard as stone. That's why they gave him the name.";

        /// <summary>His id among the mythics met (<see cref="Catches.Met"/>).</summary>
        public const string Id = "si_gigi_batu";

        /// <summary>Arlo's subtitles through the encounter: the torn fin, the held breath, the jaws rising, and his leaving.
        /// On an escape Arlo says nothing.</summary>
        public const string Fin = "Si Gigi Batu... he only passes when the sea is angry.",
            Breath = "...The rain's stopped. Don't move, son.",
            Jaws = "Hold on, Satria! Don't let go!",
            Leaving = "He's seen you. That's enough for him.";

        /// <summary>The card once he is met; he is never a catch.</summary>
        public static readonly (string Title, string Line, string Footer) MetCard = ("Si Gigi Batu", "Met", "A gold page in the journal");

        /// <summary>
        /// Si Gigi Batu is the next bite: in the post-game, at dusk or night in a storm on a high-tide day, on Father's rod
        /// with the brass hook fitted and a whole fish as bait, with Satria awake, till he is met, and not again the day he
        /// got away. Arlo need not be here.
        /// </summary>
        public static bool Rises(bool dozing) =>
            Game.Chapter == Game.PostGame && Game.Phase is Phase.Dusk or Phase.Night && Sky.Stormy && Almanac.HighTide(Game.Day)
            && Catches.HookDay > 0 && Catches.Rod == FishData.FathersRod && Catches.Bait == Bait.Ikan && Catches.Kept != null
            && !dozing && Catches.Met(Id) == null && Catches.EscapedDay != Game.Day;

        /// <summary>The hook is fitted now: in the post-game, with Father's rod chosen and the hook in the bag, once.</summary>
        public static bool FitDue =>
            Game.Chapter == Game.PostGame && Catches.Rod == FishData.FathersRod && Game.Bag.Contains(RajaMuara.Hook)
            && Catches.HookDay == 0;
    }
}
