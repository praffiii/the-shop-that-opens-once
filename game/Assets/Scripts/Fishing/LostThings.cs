using System.Linq;

namespace Shop
{
    /// <summary>
    /// The three things Bellwood lost to the sea, as the project-3 mock has them: in the post-game, the cast after
    /// Senandung Senja's song lifts the next of them, in order, one a day. Satria carries it to its owner, who keeps it
    /// after a few words, and her journal page ticks it off; the next comes up only once the last is home.
    /// </summary>
    public static class LostThings
    {
        /// <summary>A lost thing: its keepsake id, whose it is, its card, and its owner's words when it comes home.</summary>
        public sealed class Thing
        {
            public string Id, Owner, Name, Line, Footer;
            public string[] Thanks;
        }

        public static readonly Thing[] All =
        {
            new()
            {
                Id = "bottle_letter", Owner = "helen", Name = "Letter in a bottle", Line = "Sea glass, a cork, a letter rolled up inside.",
                Footer = "Into the bag · for Helen",
                Thanks = new[]
                {
                    "That hand... that's Marcus's hand.",
                    "He wrote me in 1952, the week of the last train. It never came. I thought he never wrote.",
                    "Seventy years in the sea, and it found me anyway. I'll read it tonight, by myself. Thank you, love.",
                },
            },
            new()
            {
                Id = "nora_ring", Owner = "nora", Name = "Silver ring", Line = "A little sea-blue stone on it. Small, for a small hand.",
                Footer = "Into the bag · for Grandma Nora",
                Thanks = new[]
                {
                    "My ring! It went off the jetty the storm night I got the children in.",
                    "I'd have let the sea have it a hundred times over for them.",
                    "But the sea kept it for me, and Ratih's boy brought it home.",
                },
            },
            new()
            {
                Id = "train_whistle", Owner = "bram", Name = "Wooden train whistle", Line = "A little engine carved along its side.",
                Footer = "Into the bag · for Captain Bram",
                Thanks = new[]
                {
                    "Well, I'll be. I carved this for the children on the last train.",
                    "They blew it all the way down the line. Drove the driver half mad.",
                    "It goes on the station wall, where it belongs.",
                },
            },
        };

        /// <summary>Every word they write.</summary>
        public static readonly string[] Words = All.SelectMany(t => new[] { t.Name, t.Line, t.Footer }.Concat(t.Thanks)).ToArray();

        /// <summary>How many have come up, and how many are home.</summary>
        public static int Found => Catches.Lost;
        public static int Returned => Catches.LostHome;

        /// <summary>The one Satria carries, come up and not yet home, or null.</summary>
        public static Thing Carried => Found > Returned ? All[Returned] : null;

        /// <summary>The next comes up on this cast: in the post-game, after her song today, none come up today yet, none
        /// carried, and not all three found.</summary>
        public static bool Due() =>
            Game.Chapter == Game.PostGame && Catches.Met(Senandung.Id)?.LastDay == Game.Day && Catches.LostDay != Game.Day
            && Carried == null && Found < All.Length;

        /// <summary>The next comes up today, into the bag.</summary>
        public static Thing Lift(int day)
        {
            Catches.FindLost(day);
            KeepCarried();
            return Carried;
        }

        /// <summary>The one carried is in the bag: put back whenever the post-game begins, as a new game empties it.</summary>
        public static void KeepCarried()
        {
            if (Carried is { } t && !Game.Bag.Contains(t.Id)) Game.Bag.Add(t.Id);
        }

        /// <summary>The one carried is home with its owner.</summary>
        public static void Return() => Catches.HomeLost();

        /// <summary>Its art in the bag, the card's icon.</summary>
        public static string Icon(Thing t) =>
            Keepsakes.All[t.Id].Sides[0].Variant is { Length: > 0 } v ? $"items/{t.Id}_sm_{v}" : $"items/{t.Id}_sm";
    }
}
