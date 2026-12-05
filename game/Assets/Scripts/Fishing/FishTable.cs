using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = System.Random;

namespace Shop
{
    /// <summary>
    /// Which fish bites, and how big it came out. Bait, phase and rain filter the fish; a ★ fish is about one bite in
    /// twelve when its bait and phase are right, and never while the rod is left to itself.
    /// </summary>
    public static class FishTable
    {
        public const float RareChance = 1f / 12f;

        static readonly float[] SizeWeights = { .25f, .45f, .22f, .08f };
        static readonly float[] SizeFactors = { .85f, 1f, 1.2f, 1.45f };
        static readonly float[] MorphWeights = { .55f, .15f, .15f, .15f };

        /// <summary>The fish that could bite now; an idle rod draws no ★ fish. A whole fish draws as worms: it is no
        /// shortcut to a ★ fish.</summary>
        public static List<Species> Pool(Bait bait, Phase phase, bool raining, bool afk) => FishData.All.Where(s =>
            (s.Baits == null || Array.IndexOf(s.Baits, bait == Bait.Ikan ? Bait.Cacing : bait) >= 0) &&
            (s.Phases == null || Array.IndexOf(s.Phases, phase) >= 0) &&
            (raining || !s.RainOnly) &&
            !(afk && s.Star > 0)).ToList();

        /// <summary>The fish on the line.</summary>
        public static Species Bite(Bait bait, Phase phase, bool raining, bool afk, Random rng)
        {
            var pool = Pool(bait, phase, raining, afk);
            var rare = pool.Where(s => s.Star > 0).ToList();
            var from = rare.Count > 0 && rng.NextDouble() < RareChance ? rare : pool.Where(s => s.Star == 0).ToList();
            return Pick(from, s => s.Weight * (raining && s.RainLikes ? 2 : 1), rng);
        }

        /// <summary>A catch's size word, length and colour: a common is always Sedang and Normal.</summary>
        public static (FishSize size, int cm, Morph morph) Roll(Species s, Random rng)
        {
            if (s.Star == 0) return (FishSize.Sedang, rng.Next(s.Cm.x, s.Cm.y + 1), Morph.Normal);
            var size = (FishSize)Index(SizeWeights, rng);
            var f = SizeFactors[(int)size];
            var cm = Mathf.RoundToInt(Mathf.Lerp(s.Cm.x * f, s.Cm.y * f, (float)rng.NextDouble()));
            return (size, cm, (Morph)Index(MorphWeights, rng));
        }

        static T Pick<T>(IReadOnlyList<T> items, Func<T, int> weight, Random rng)
        {
            var r = rng.Next(items.Sum(weight));
            foreach (var item in items)
                if ((r -= weight(item)) < 0) return item;
            throw new InvalidOperationException("weights changed while picking");
        }

        static int Index(float[] weights, Random rng)
        {
            var r = (float)rng.NextDouble();
            for (var i = 0; i < weights.Length - 1; i++)
                if ((r -= weights[i]) < 0) return i;
            return weights.Length - 1;
        }
    }
}
