using NUnit.Framework;

namespace Shop.Tests
{
    /// <summary>
    /// Si Gigi Batu's part of the post-game: Father's brass hook tied back on his rod, the first time Satria fishes with
    /// both, which opens the deep-sea mythics.
    /// </summary>
    public sealed class SiGigiBatuTest
    {
        [Test]
        public void TheHookIsFittedOnceOnFathersRod() => RajaMuaraTest.Saved(() =>
        {
            void Ready()
            {
                Catches.Raw = null;
                Game.StartChapter(Game.PostGame, Phase.Night);
                Catches.GiveRod(Game.Day - 1);
                if (!Game.Bag.Contains(RajaMuara.Hook)) Game.Bag.Add(RajaMuara.Hook); // the chapter keeps the bag
            }
            void Breaks(string what, System.Action change)
            {
                Ready();
                change();
                Assert.IsFalse(SiGigiBatu.FitDue, what);
            }
            Ready();
            Assert.IsTrue(SiGigiBatu.FitDue, "Father's rod chosen and the hook in the bag");
            Breaks("only in the post-game", () => Game.StartChapter(7, Phase.Night));
            Breaks("only on Father's rod", () => Catches.Rod = "bambu");
            Breaks("only with the hook", () => Game.Bag.Remove(RajaMuara.Hook));
            Breaks("only once", () => Catches.FitHook(Game.Day - 1));
        });

        [Test]
        public void EveryHookLineHasItsIndonesian()
        {
            var language = Lang.Current;
            try
            {
                Lang.Current = 1;
                Lang.Missing.Clear();
                var (title, line, footer) = SiGigiBatu.FitCard;
                foreach (var words in new[] { title, line, footer, SiGigiBatu.Fitted, SiGigiBatu.HookedRod }) Lang.T(words);
                CollectionAssert.IsEmpty(Lang.Missing);
            }
            finally { Lang.Current = language; }
        }
    }
}
