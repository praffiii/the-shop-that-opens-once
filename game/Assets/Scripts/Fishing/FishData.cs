using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Shop
{
    public enum Bait { Cacing, Udang, Roti, Nasi, Lumut, Ikan } // Ikan: the kept fish, whole; last, so the tackle box indexes by value

    public enum FishSize { Kecil, Sedang, Besar, Jumbo }

    public enum Morph { Normal, Albino, Emas, Bayang }

    /// <summary>One kind of fish off Arlo's jetty: what it bites on, when it comes, and what Arlo and Satria say of it.</summary>
    public sealed class Species
    {
        public string Id, Name;
        /// <summary>0 for an everyday estuary fish, 1 for a ★ deep-sea oddity.</summary>
        public int Star;
        /// <summary>The baits it takes; null takes any.</summary>
        public Bait[] Baits;
        /// <summary>The phases it comes in; null comes at any.</summary>
        public Phase[] Phases;
        public bool RainOnly, RainLikes;
        public int Weight;
        /// <summary>Its length in cm: the Sedang range for a ★ fish, the whole range for a common.</summary>
        public Vector2Int Cm;
        public string ArloNote, SatriaNote;
    }

    /// <summary>Every fish that can bite, and the cosmetic rods and floats.</summary>
    public static class FishData
    {
        static readonly Bait[] Any = null;
        const Phase M = Phase.Morning, D = Phase.Midday, S = Phase.Dusk, N = Phase.Night;
        const Bait Cacing = Bait.Cacing, Udang = Bait.Udang, Roti = Bait.Roti, Nasi = Bait.Nasi, Lumut = Bait.Lumut;

        /// <summary>Father's old rod, the fourth: Arlo's fifth memory gives it (<see cref="Catches.GiveRod"/>).</summary>
        public const string FathersRod = "ayah";
        public static readonly string[] Rods = { "bambu", "kayu", "merah", FathersRod };
        public static readonly string[] Floats = { "merahputih", "bulu", "labu" };

        public static readonly IReadOnlyList<Species> All = new[]
        {
            Fish("belanak", "Mullet", 0, new[] { Cacing, Udang, Nasi, Lumut }, null, 10, 20, 32,
                "Mullet go round in schools. Where there's one, there's twenty.",
                "It jumped clean out of the water before it bit."),
            Fish("kakap", "Small snapper", 0, new[] { Udang, Cacing }, new[] { S, N }, 6, 18, 26,
                "A little snapper. Its mother hides under the jetty's pilings.",
                "Red as a lantern in the low light."),
            Fish("baronang", "Rabbitfish", 0, new[] { Lumut, Roti, Nasi }, new[] { M, D, S }, 6, 14, 20,
                "Mind the spines on its back. They sting worse than a wasp.",
                "It nibbles the moss off the pilings like a rabbit at a lawn."),
            Fish("kembung", "Mackerel", 0, new[] { Udang, Roti, Cacing }, null, 8, 16, 24,
                "Mackerel. Ratih grilled these with turmeric. The whole street came to the smell.",
                "Its stripes catch the light like a ruled page."),
            Fish("tembang", "Sardine", 0, new[] { Nasi, Roti, Cacing, Lumut }, null, 12, 10, 15,
                "Sardines will eat anything, and everything eats sardines.",
                "Small enough to fit in my palm."),
            Fish("bawal", "Pomfret", 0, new[] { Roti, Udang }, null, 4, 20, 28,
                "Pomfret rise when the rain stirs the surface.",
                "Flat and round, like a silver plate.", rainLikes: true),
            Fish("lele", "Sea catfish", 0, new[] { Cacing, Lumut }, new[] { S, N }, 6, 24, 36,
                "Feel those whiskers. It finds its way in muddy water by them.",
                "It grunted at me. I'm sure it grunted.", rainLikes: true),
            Fish("sidat", "Eel", 0, new[] { Cacing, Udang }, new[] { N }, 3, 40, 70,
                "Eels only come up the estuary on rainy nights. Old as the river, they are.",
                "It slid round my wrist like a wet rope.", rainOnly: true),
            Fish("kerapu", "Grouper", 0, new[] { Udang }, new[] { S, N }, 3, 26, 38,
                "A grouper. It lives in the same hole all its life, like some folk I know.",
                "Heavier than it looks. It stared at me the whole time."),
            Fish("lentera", "Lanternfish", 0, new[] { Nasi, Lumut }, new[] { N }, 4, 8, 12,
                "Lanternfish come up from the deep at night to feed. The sea has its own lamps.",
                "Little lights along its belly, like a train passing at night."),
            Fish("sungut", "Anglerfish", 1, new[] { Roti }, new[] { N }, 3, 20, 30,
                "An anglerfish, this close to shore? It fishes for fish with its own lamp.",
                "It has a little lantern hanging over its mouth. It follows the float."),
            Fish("taring", "Viperfish", 1, new[] { Cacing }, new[] { N }, 3, 22, 32,
                "Viperfish. Teeth too long to close its mouth. Don't put your finger near.",
                "Its fangs don't even fit inside its mouth."),
            Fish("bening", "Barreleye", 1, new[] { Nasi }, new[] { S, N }, 3, 12, 18,
                "A barreleye. You can see right through its head to its eyes. Sixty years, and that's my first.",
                "Its head is clear as a lamp glass. Its eyes look up through it."),
            Fish("gumpal", "Blobfish", 1, Any, null, 3, 18, 26,
                "A blobfish. Down deep it looks like any fish. Up here it just gives up.",
                "It looks like it's had a very long day.", rainOnly: true),
            Fish("oarfish", "Oarfish", 1, new[] { Udang }, new[] { M }, 2, 90, 140,
                "An oarfish. The old folk say it comes up before a storm. I'd watch the sky.",
                "It's longer than the jetty is wide. A red crest down its whole back.", rainOnly: true),
            Fish("duri", "Spiny puffer", 1, Any, null, 2, 14, 22,
                "Spiny puffer. It blows itself up when it's scared. Same as Pip.",
                "It puffed up round as a lantern the moment it left the water."),
        };

        static readonly Dictionary<string, Species> ById = All.ToDictionary(s => s.Id);

        /// <summary>A species by its id.</summary>
        public static Species Get(string id) => ById[id];

        static Species Fish(string id, string name, int star, Bait[] baits, Phase[] phases, int weight, int cmMin, int cmMax,
            string arlo, string satria, bool rainOnly = false, bool rainLikes = false) => new()
        {
            Id = id, Name = name, Star = star, Baits = baits, Phases = phases, RainOnly = rainOnly, RainLikes = rainLikes,
            Weight = weight, Cm = new Vector2Int(cmMin, cmMax), ArloNote = arlo, SatriaNote = satria,
        };
    }
}
