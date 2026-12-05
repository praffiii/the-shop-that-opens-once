using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UI;
using static Shop.Tests.FishingTest;

namespace Shop.Tests
{
    /// <summary>Arlo's tackle box: what is picked there is kept at once.</summary>
    public sealed class TackleTest
    {
        [UnityTest, Timeout(120000)]
        public IEnumerator ChoosingBaitIsKept() => Run(async main =>
        {
            Assert.AreEqual(Bait.Cacing, Catches.Bait);
            Assert.IsTrue(await main.Place.WalkAndUse("tackle"), "Could not reach the tackle box");
            await Until(() => main.Tackle.Open, "the tackle box");
            await Press(Key.RightArrow); // it opens on the bait row
            await Press(Key.Escape);
            await Until(() => !main.Tackle.Open && main.Place.Controls, "the jetty again");
            Catches.Reload();
            Assert.AreEqual(Bait.Udang, Catches.Bait);
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator EveryWordFitsTheBoxInBothLanguages() => Run(async main =>
        {
            var language = Lang.Current;
            try
            {
                Catches.GiveRod(Game.Day); // the longest row: four rods, and Father's rod's name
                Catches.FitHook(Game.Day); // at its longest: "Joran Ayah · kail kuningan"
                Catches.Keep("belanak"); // the longest bait row: six baits, and "Ikan utuh"
                Catches.Bait = Bait.Ikan;
                Assert.IsTrue(await main.Place.WalkAndUse("tackle"), "Could not reach the tackle box");
                await Until(() => main.Tackle.Open, "the tackle box");
                foreach (var lang in new[] { 0, 1 })
                {
                    Lang.Current = lang;
                    await Awaitable.NextFrameAsync();
                    var panel = (RectTransform)main.Tackle.transform.GetChild(0);
                    foreach (var text in main.Tackle.GetComponentsInChildren<Text>().Where(t => t.text.Length > 0))
                    {
                        var box = text.rectTransform;
                        var lines = new TextGenerator();
                        lines.Populate(text.text, text.GetGenerationSettings(box.rect.size));
                        Assert.LessOrEqual(lines.lineCount, Mathf.Max(1, (int)(box.rect.height / 12)), $"{Lang.Names[lang]}: \"{text.text}\" wraps out of its box");
                        Assert.LessOrEqual(box.anchoredPosition.x + Mathf.Min(box.rect.width, text.preferredWidth), panel.rect.width, $"{Lang.Names[lang]}: \"{text.text}\" runs off the card");
                        Assert.LessOrEqual(-box.anchoredPosition.y + lines.lineCount * 12, panel.rect.height, $"{Lang.Names[lang]}: \"{text.text}\" falls off the card");
                    }
                }
                await Press(Key.Escape);
            }
            finally { Lang.Current = language; }
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator FathersRodJoinsTheRodsRowOnceGiven() => Run(async main =>
        {
            int Slots() => main.Tackle.GetComponentsInChildren<RectTransform>().Count(r => r.name is "slot" or "choice");
            Assert.IsTrue(await main.Place.WalkAndUse("tackle"), "Could not reach the tackle box");
            await Until(() => main.Tackle.Open, "the tackle box");
            Assert.AreEqual(3 + 5 + 3, Slots(), "no fourth rod before it is given");
            await Press(Key.Escape);
            await Until(() => !main.Tackle.Open && main.Place.Controls, "the jetty again");
            Catches.GiveRod(Game.Day);
            Assert.IsTrue(await main.Place.WalkAndUse("tackle"), "Could not reach the tackle box again");
            await Until(() => main.Tackle.Open, "the tackle box again");
            await Awaitable.NextFrameAsync(); // the last opening's slots go at the end of the frame they are replaced in
            Assert.AreEqual(4 + 5 + 3, Slots());
            var name = main.Tackle.GetComponentsInChildren<Text>().First(t => t.text == Lang.T("Father's old rod")).rectTransform;
            var rodSlots = main.Tackle.GetComponentsInChildren<RectTransform>()
                .Where(r => r.name is "slot" or "choice" && Mathf.Abs(r.anchoredPosition.y - name.anchoredPosition.y) <= 6); // its own row; the next is 34 px away
            Assert.AreEqual(4, rodSlots.Count());
            Assert.GreaterOrEqual(name.anchoredPosition.x, rodSlots.Max(r => r.anchoredPosition.x + r.rect.width), "its name sits right of the fourth slot");
            await Press(Key.Escape);
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator TheWholeFishIsABaitWhileAFishIsKept() => Run(async main =>
        {
            int Slots() => main.Tackle.GetComponentsInChildren<RectTransform>().Count(r => r.name is "slot" or "choice");
            Assert.IsTrue(await main.Place.WalkAndUse("tackle"), "Could not reach the tackle box");
            await Until(() => main.Tackle.Open, "the tackle box");
            Assert.AreEqual(3 + 5 + 3, Slots(), "no whole fish without a kept fish");
            await Press(Key.Escape);
            await Until(() => !main.Tackle.Open && main.Place.Controls, "the jetty again");
            Catches.Keep("belanak");
            Catches.Bait = Bait.Ikan;
            Assert.IsTrue(await main.Place.WalkAndUse("tackle"), "Could not reach the tackle box again");
            await Until(() => main.Tackle.Open, "the tackle box again");
            await Awaitable.NextFrameAsync(); // the last opening's slots go at the end of the frame they are replaced in
            Assert.AreEqual(3 + 6 + 3, Slots());
            Assert.IsTrue(main.Tackle.GetComponentsInChildren<Text>().Any(t => t.text == Lang.T("Whole fish")), "the whole fish is picked");
            await Press(Key.Escape);
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator FathersRodCarriesTheHookOnceFitted() => Run(async main =>
        {
            Image[] Hooks() => main.Tackle.GetComponentsInChildren<Image>().Where(i => i.name == "hook").ToArray();
            Catches.GiveRod(Game.Day);
            Assert.IsTrue(await main.Place.WalkAndUse("tackle"), "Could not reach the tackle box");
            await Until(() => main.Tackle.Open, "the tackle box");
            CollectionAssert.IsEmpty(Hooks(), "no hook before it is fitted");
            await Press(Key.Escape);
            await Until(() => !main.Tackle.Open && main.Place.Controls, "the jetty again");
            Catches.FitHook(Game.Day);
            Assert.IsTrue(await main.Place.WalkAndUse("tackle"), "Could not reach the tackle box again");
            await Until(() => main.Tackle.Open, "the tackle box again");
            await Awaitable.NextFrameAsync(); // the last opening's slots go at the end of the frame they are replaced in
            var hooks = Hooks();
            Assert.AreEqual(1, hooks.Length, "one hook, on Father's rod");
            Assert.AreEqual("hook_small", hooks[0].sprite.texture.name);
            Assert.IsTrue(main.Tackle.GetComponentsInChildren<Text>().Any(t => t.text == Lang.T(SiGigiBatu.HookedRod)), "named for its hook");
            await Press(Key.Escape);
        });
    }
}
