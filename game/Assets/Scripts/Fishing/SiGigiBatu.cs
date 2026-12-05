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

        /// <summary>The hook is fitted now: in the post-game, with Father's rod chosen and the hook in the bag, once.</summary>
        public static bool FitDue =>
            Game.Chapter == Game.PostGame && Catches.Rod == FishData.FathersRod && Game.Bag.Contains(RajaMuara.Hook)
            && Catches.HookDay == 0;
    }
}
