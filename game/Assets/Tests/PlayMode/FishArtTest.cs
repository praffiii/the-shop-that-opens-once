using System;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace Shop.Tests
{
    /// <summary>Every fish has its swim, a morph never recolours the outline, eyes, teeth or glow, and a sketch is pencil only.</summary>
    public sealed class FishArtTest
    {
        static readonly FishSize[] Sizes = (FishSize[])Enum.GetValues(typeof(FishSize));
        static readonly Morph[] Morphs = (Morph[])Enum.GetValues(typeof(Morph));

        [Test]
        public void FourFacesForTheComicPanel()
        {
            foreach (var mood in new[] { "kaget", "senang", "takjub", "kecewa" })
            {
                var tex = Art.Texture("fish/panel_" + mood);
                Assert.AreEqual((104, 76), (tex.width, tex.height), mood);
            }
        }

        [Test]
        public void EverySpeciesHasArt()
        {
            foreach (var s in FishData.All)
            foreach (var size in s.Star > 0 ? Sizes : new[] { FishSize.Sedang })
            {
                var path = s.Star > 0 ? $"fish/{s.Id}_{size.ToString().ToLowerInvariant()}" : $"fish/{s.Id}";
                var tex = Art.Texture(path);
                Assert.AreEqual(0, tex.width % 4, path);
                var frame = FishArt.Frame(s.Id, size, Morph.Normal, 3);
                Assert.AreEqual(tex.width / 4, (int)frame.rect.width, path);
                Assert.AreEqual(tex.height, (int)frame.rect.height, path);
            }
        }

        [Test]
        public void MorphsKeepInkTeethAndGlow()
        {
            var keep = Regex.Matches(Resources.Load<TextAsset>("Art/fish/keep").text, "#[0-9a-f]{6}").Select(m => m.Value).ToList();
            Assert.That(keep, Has.Member("#2a1b22").And.Member("#fffaf0").And.Member("#7fe8ff"));
            foreach (var hex in keep)
            {
                Assert.IsTrue(ColorUtility.TryParseHtmlString(hex, out var c), hex);
                foreach (var m in Morphs) Assert.AreEqual((Color32)c, (Color32)FishArt.Mix(c, m), $"{hex} {m}");
            }
            // and every other colour does change
            ColorUtility.TryParseHtmlString("#a9bad0", out var body);
            foreach (var m in Morphs.Where(m => m != Morph.Normal)) Assert.AreNotEqual((Color32)body, (Color32)FishArt.Mix(body, m), m.ToString());
        }

        [Test]
        public void GhostIsPencilOnly()
        {
            var pencil = new[] { "#8f7a58", "#c9b48c", "#f6ead0" }.Select(h => { ColorUtility.TryParseHtmlString(h, out var c); return (Color32)c; }).ToArray();
            var ghost = FishArt.Ghost("belanak");
            var r = ghost.rect;
            var pixels = ghost.texture.GetPixels32();
            var opaque = 0;
            for (var y = (int)r.y; y < r.yMax; y++)
            for (var x = (int)r.x; x < r.xMax; x++)
            {
                var p = pixels[y * ghost.texture.width + x];
                if (p.a == 0) continue;
                opaque++;
                CollectionAssert.Contains(pencil, p, $"pixel {x},{y}");
            }
            Assert.Greater(opaque, 50);
        }
    }
}
