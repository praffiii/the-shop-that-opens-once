using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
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
    }
}
