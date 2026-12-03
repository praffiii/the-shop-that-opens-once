using NUnit.Framework;
using UnityEngine;

namespace Shop.Tests
{
    /// <summary>The fishing theme, the coast's bed and every sound of the line and the journal are exported.</summary>
    public sealed class FishingSoundTest
    {
        static readonly string[] Clips =
        {
            "music_fishing", "amb_coast", "cast", "zip", "plop", "tick", "bite", "reel", "reel_fast", "snap", "land", "chime",
            "book_open", "book_close", "page_turn",
        };

        [Test]
        public void EveryFishingClipExists()
        {
            foreach (var name in Clips) Assert.IsNotNull(Resources.Load<AudioClip>("Art/sound/" + name), name);
        }
    }
}
