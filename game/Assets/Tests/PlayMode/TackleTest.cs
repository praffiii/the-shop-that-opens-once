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
    }
}
