using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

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

        // Raja Muara met yesterday, so the hook is in the bag, and Father's rod his since then and chosen
        static void Hooked()
        {
            Catches.GiveRod(Game.Day - 1);
            Catches.Meet(RajaMuara.Id, Game.Day - 1);
            RajaMuara.KeepHook();
        }

        // how many frames a gift card showed till the wait began
        static async Awaitable<int> GiftsTillTheWait(Main main)
        {
            var gifts = 0;
            await FishingTest.Open(main);
            while (main.Fishing.State is not FishingView.Beat.Waiting)
            {
                if (main.Fishing.Gift != null) gifts++;
                await Awaitable.NextFrameAsync();
            }
            return gifts;
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator TheFirstCastFitsTheHook() => FishingTest.Run(async main =>
        {
            Main.Auto = false; // the card waits for Space
            Hooked();
            await FishingTest.Open(main);
            await FishingTest.Until(() => main.Fishing.Gift == SiGigiBatu.FitCard.Title, "the fitting card");
            Assert.AreEqual(Game.Day, Catches.HookDay, "fitted before the card, so a quit on it still counts");
            Assert.AreEqual(SiGigiBatu.Fitted, main.Fishing.Line, "Arlo says it");
            Assert.AreEqual(FishingView.Beat.Telling, main.Fishing.State, "nothing comes to the float meanwhile");
            await FishingTest.Press(Key.Space);
            await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Waiting, "the wait after it");
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator TheHookIsFittedOnlyOnce() => FishingTest.Run(async main =>
        {
            Hooked();
            Catches.FitHook(Game.Day - 1);
            Assert.AreEqual(0, await GiftsTillTheWait(main));
            Assert.AreEqual(Game.Day - 1, Catches.HookDay);
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator AnotherRodFitsNothing() => FishingTest.Run(async main =>
        {
            Hooked();
            Catches.Rod = "bambu";
            Assert.AreEqual(0, await GiftsTillTheWait(main));
            Assert.AreEqual(0, Catches.HookDay, "it waits for Father's rod");
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator TheCardWaitsForTheWave() => FishingTest.Run(async main =>
        {
            Main.Auto = false;
            Time.captureDeltaTime = .1f; // slow frames: the float lands while the opening wave is still crossing
            Hooked();
            await FishingTest.Open(main);
            await FishingTest.Until(() => main.Fishing.Gift != null, "the fitting card");
            Assert.IsTrue(FishingTest.Node(main, "shade").GetComponent<UnityEngine.UI.Image>().enabled, "the wave has gone before the card holds the view still");
        });
    }
}
