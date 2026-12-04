using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Shop.Tests
{
    /// <summary>
    /// Everyone can be found: each stop on someone's round, and where the courier stands to talk to them there, can be
    /// walked to from where the courier arrives in the place, or from its way out; everyone out of doors has
    /// something of their own to say; and the village's news of the days gone by is said once, on its days.
    /// </summary>
    public sealed class VillagersTest
    {
        [Test]
        public void EveryoneCanBeReached()
        {
            foreach (var def in Places.Every.Where(d => d.People.Length > 0))
            {
                var walk = new WalkMap(Art.Texture($"places/{def.Id}/walk"));
                var exit = def.Hotspots.First(h => h.ExitTo != null);
                var from = def.Spawns.Count > 0 ? def.Spawns.Values.First() : exit.At + exit.Spot;
                foreach (var p in def.People)
                    foreach (var at in p.Round?.Select(s => s.At) ?? new[] { p.At })
                    {
                        if (p.Round != null) Assert.IsTrue(Reaches(walk, from, at), $"{def.Id}: {p.Id} cannot walk to the stop at {at}");
                        Assert.IsTrue(Reaches(walk, from, at + p.Spot), $"{def.Id}: the courier cannot walk up to {p.Id} at {at}");
                    }
            }
        }

        [Test]
        public void EveryoneOutdoorsHasSomethingToSay()
        {
            foreach (var def in Places.Every.Where(d => !d.Indoors))
                foreach (var p in def.People)
                    Assert.IsTrue(p.Lines is { Length: > 0 } && p.Lines.All(l => !string.IsNullOrWhiteSpace(l)), $"{def.Id}: {p.Id} has nothing to say");
        }

        [Test]
        public void TheVillageRemembersOnce()
        {
            Game.NewGame();
            Game.StartChapter(2, Phase.Morning);
            Assert.IsNull(Gossip.Next("nora"), "Mia's letter was never carried, so Nora has no word of it");
            Game.Remember("delivered_post_mia");
            StringAssert.Contains("Mia's letter", Gossip.Next("nora"));
            Assert.IsNull(Gossip.Next("nora"), "A word is said once");
            Game.StartChapter(3, Phase.Morning);
            StringAssert.Contains("red ear", Gossip.Next("nora"), "The next day, news of Pip's Mochi");
            Game.StartChapter(4, Phase.Morning);
            Assert.IsNull(Gossip.Next("nora"), "Old news is not said");
            Game.NewGame();
        }

        // Whoever carries works a job that ends: a load a lap from the pile, a spot a lap at the drop, all of it on the
        // place's art, and something to keep afterwards that they and the courier can walk to.
        [Test]
        public void EveryJobAddsUp()
        {
            foreach (var def in Places.Every.Where(d => d.People.Length > 0))
            {
                var map = Art.Texture($"places/{def.Id}/walk");
                var walk = new WalkMap(map);
                var exit = def.Hotspots.First(h => h.ExitTo != null);
                var from = def.Spawns.Count > 0 ? def.Spawns.Values.First() : exit.At + exit.Spot;
                foreach (var p in def.People.Where(p => p.Round != null && p.Round.Any(s => s.Carry)))
                {
                    var who = $"{def.Id}: {p.Id}";
                    Assert.Greater(p.Laps, 0, $"{who} carries without end");
                    Assert.IsNotNull(p.Then, $"{who} has nothing to keep once the job is done");
                    Assert.IsTrue(Reaches(walk, from, p.Then.At), $"{who} cannot walk to what they keep after, at {p.Then.At}");
                    Assert.IsTrue(Reaches(walk, from, p.Then.At + p.Spot), $"the courier cannot walk up to {who} after the job");
                    foreach (var s in p.Round)
                    {
                        if (s.Pile != null) Assert.IsTrue(s.Carry && s.Pile.Length == p.Laps, $"{who}: the pile at {s.At} is not a load a lap where it is lifted");
                        if (s.Drops != null) Assert.IsTrue(!s.Carry && s.Drops.Length == p.Laps, $"{who}: the drops at {s.At} are not a spot a lap where it is put down");
                        foreach (var spot in (s.Pile ?? new Vector3[0]).Concat(s.Drops ?? new Vector3[0]))
                            Assert.IsTrue(spot.x >= 0 && spot.x < map.width && spot.y >= 0 && spot.y < map.height, $"{who}: a load at {spot} is off the art");
                    }
                }
            }
        }

        static bool Reaches(WalkMap walk, Vector2 from, Vector2 to)
        {
            var path = walk.Path(from, to);
            return walk.Walkable(to) && path.Count > 0 && Vector2.Distance(path[^1], to) < Place.Reach;
        }
    }
}
