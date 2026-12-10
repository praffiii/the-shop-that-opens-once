using UnityEngine;
using UnityEngine.UI;

namespace Shop
{
    /// <summary>
    /// The AFK film on screen, over the fishing view's picture, as the round 2 mock lays it out. Two rigs show the
    /// director's takes: each a soft (blurred) copy under a focus band, a <see cref="RectMask2D"/> with soft edges that
    /// holds the sharp picture. The current rig's sharp picture is the view's own "scene"; the outgoing rig shows only
    /// during a dissolve. Over them: a vignette, grain, the letterbox bars, the caption and the subtitle. With the film
    /// off, the band covers the whole picture and the rest is hidden, so awake play looks exactly as it did.
    /// </summary>
    public sealed class FilmLayers
    {
        static readonly Color Bars = Art.Color("#0b0a0d"), Caption = Art.Color("#fffaf0"), Subtitle = Art.Color("#f1dcbc");
        static readonly Color Vignette = Art.Color("#140a1e");
        const float SubIn = 4 / 12f, SubOut = 6 / 12f; // the subtitle fades in over 4 frames at 12 fps, out over 6

        sealed class Rig
        {
            public RectTransform Root, Band;
            public RawImage Soft, Sharp;
            public RectMask2D Mask;
        }

        RectTransform root;
        Rig now, was;
        CanvasGroup wasGroup;
        RawImage vignette, grain;
        Image top, foot;
        Text caption, line, subtitle;
        Texture2D[] grains;
        Component[] overlays; // what shows over the rigs only while the film is on
        Rect area;
        int scale = 1;
        string lastSub, lastCaption;
        float captionFrom; // the film's clock when the caption last changed
        float subAge, subGone = SubOut;

        public static FilmLayers Create(Transform parent, RawImage picture, Texture sharp, Texture soft)
        {
            var f = new FilmLayers { root = Look.Node("film", parent) };
            f.root.SetSiblingIndex(picture.transform.GetSiblingIndex());
            f.now = f.MakeRig(f.root, soft, picture);
            var outgoing = Look.Node("rig out", f.root);
            f.wasGroup = outgoing.gameObject.AddComponent<CanvasGroup>();
            f.was = f.MakeRig(outgoing, soft, null, sharp);
            f.vignette = Raw("vignette", f.root, VignetteTexture());
            f.vignette.color = Vignette;
            f.grains = new Texture2D[4];
            var rng = new System.Random(12);
            for (var i = 0; i < f.grains.Length; i++) f.grains[i] = GrainTexture(rng);
            f.grain = Raw("grain", f.root, f.grains[0]);
            f.top = Look.Block("bar top", f.root, default, Bars);
            f.foot = Look.Block("bar foot", f.root, default, Bars);
            f.caption = Words("caption", f.root, Caption, Look.FontSize * 2);
            f.line = Words("caption line", f.root, Subtitle, Look.FontSize);
            f.subtitle = Words("subtitle", f.root, Subtitle, Look.FontSize);
            f.subtitle.alignment = TextAnchor.MiddleCenter;
            f.overlays = new Component[] { f.vignette, f.grain, f.top, f.foot, f.caption, f.line, f.subtitle };
            f.Hide();
            return f;
        }

        Rig MakeRig(RectTransform parent, Texture soft, RawImage picture, Texture sharp = null)
        {
            var r = new Rig { Root = parent, Soft = Raw("soft", parent, soft), Band = Look.Node("band", parent) };
            r.Mask = r.Band.gameObject.AddComponent<RectMask2D>();
            if (picture)
            {
                picture.transform.SetParent(r.Band, false);
                r.Sharp = picture;
            }
            else r.Sharp = Raw("sharp", r.Band, sharp);
            return r;
        }

        static RawImage Raw(string name, Transform parent, Texture tex)
        {
            var img = Look.Node(name, parent).gameObject.AddComponent<RawImage>();
            (img.raycastTarget, img.texture) = (false, tex);
            return img;
        }

        static Text Words(string name, Transform parent, Color colour, int size)
        {
            var t = Look.Label("", parent, default, colour);
            t.name = name;
            t.fontSize = size;
            t.gameObject.AddComponent<Shadow>().effectColor = Look.Ink;
            return t;
        }

        // the mock's radial gradient: clear inside 35% of the height from the middle, up to the full colour at 62% of the width
        static Texture2D VignetteTexture()
        {
            const int w = 160, h = 90;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                {
                    var d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(w / 2f, h / 2f));
                    var k = Mathf.Clamp01((d - h * .35f) / (w * .62f - h * .35f));
                    px[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(k * .5f * 255));
                }
            tex.SetPixels32(px);
            tex.Apply(false);
            return tex;
        }

        // grain as the mock's overlay of grey noise does it: a light speck lifts the picture a little, a dark one sinks it
        static Texture2D GrainTexture(System.Random rng)
        {
            const int w = 160, h = 90;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
            var px = new Color32[w * h];
            for (var i = 0; i < px.Length; i++)
            {
                var v = (float)(rng.NextDouble() - .5) * 120 / 255; // the mock's noise about mid-grey
                var a = (byte)Mathf.RoundToInt(Mathf.Abs(v) * 2 * .1f * 255);
                px[i] = v > 0 ? new Color32(255, 255, 255, a) : new Color32(0, 0, 0, a);
            }
            tex.SetPixels32(px);
            tex.Apply(false);
            return tex;
        }

        /// <summary>Lays the film over the picture's area on the canvas, at the view's whole scale.</summary>
        public void Fit(Rect area, int scale)
        {
            (this.area, this.scale) = (area, scale);
            Look.Place(root, new Rect(Vector2.zero, area.position + area.size));
            foreach (var r in new[] { now, was }) Look.Place(r.Soft.rectTransform, area);
            Look.Place(vignette.rectTransform, area);
            Look.Place(grain.rectTransform, area);
            Aim(now, null, 0, default); // the film, when it is on, is aimed again on this frame's Show
        }

        /// <summary>The film as the director has it this frame; <paramref name="shake"/> moves the picture (canvas px, y down).</summary>
        public void Show(FishingFilm film, string caption, string subtitle, Vector2 shake = default)
        {
            var on = film.Amount > 0;
            Aim(now, on ? film.Now : (Take?)null, film.Amount, shake);
            var dissolving = on && film.Was != null;
            was.Root.gameObject.SetActive(dissolving);
            if (dissolving)
            {
                Aim(was, film.Was, film.Amount, default);
                wasGroup.alpha = film.WasAlpha;
            }
            foreach (var part in overlays) part.gameObject.SetActive(on);
            if (!on) return;

            vignette.color = new Color(Vignette.r, Vignette.g, Vignette.b, film.Amount);
            grain.texture = grains[Mathf.FloorToInt(film.Clock * 12) % grains.Length];
            grain.color = new Color(1, 1, 1, film.Amount);
            var bar = Mathf.Round(FishingFilm.Bar * film.Amount) * scale;
            Look.Place(top.rectTransform, new Rect(area.x, area.y, area.width, bar));
            Look.Place(foot.rectTransform, new Rect(area.x, area.yMax - bar, area.width, bar));

            // the caption in the film's first seconds, and again when the light turns, over the bottom bar
            if (film.Clock < captionFrom) captionFrom = 0; // a new film
            if (caption != lastCaption) // the view's words, already in the player's language: a title, then its line
            {
                (lastCaption, captionFrom) = (caption, lastCaption == null ? 0 : film.Clock); // a new caption (the light turned) shows again
                var parts = (caption ?? "").Split('\n');
                Say(this.caption, parts[0]);
                Say(line, parts.Length > 1 ? parts[1] : "");
            }
            Look.Move(this.caption.rectTransform, new Vector2(area.x + 14 * scale, area.yMax - bar - 16 * scale - this.caption.fontSize));
            Look.Move(line.rectTransform, new Vector2(area.x + 14 * scale, area.yMax - bar - 8 * scale - line.fontSize));
            var age = film.Clock - captionFrom;
            var c = film.Amount < .95f ? 0 : Mathf.Min(1, Mathf.Min(age, FishingFilm.CaptionSeconds - age)); // not the params overload, which allocates
            Fade(this.caption, Mathf.Clamp01(c));
            Fade(line, Mathf.Clamp01(c));

            // the subtitle in the bottom bar: fades in on a new line, out when the line is gone
            var dt = Time.deltaTime;
            if (subtitle != null)
            {
                if (subtitle != lastSub) (lastSub, subAge) = (subtitle, 0);
                (subAge, subGone) = (subAge + dt, 0);
            }
            else subGone += dt;
            this.subtitle.text = lastSub ?? "";
            Look.Place(this.subtitle.rectTransform, new Rect(area.x, area.yMax - bar, area.width, bar));
            Fade(this.subtitle, film.Amount < .95f ? 0 : Mathf.Clamp01(Mathf.Min(subAge / SubIn, 1 - subGone / SubOut)));
        }

        /// <summary>The film off: the whole picture, sharp, and nothing over it.</summary>
        public void Hide()
        {
            (lastSub, lastCaption, captionFrom, subAge, subGone) = (null, null, 0, 0, SubOut);
            Aim(now, null, 0, default);
            was.Root.gameObject.SetActive(false);
            foreach (var part in overlays) part.gameObject.SetActive(false);
        }

        // a rig on a take: both images on its crop, the band round its focus line; none, and the whole picture sharp
        void Aim(Rig r, Take? take, float amount, Vector2 shake)
        {
            var whole = new Rect(0, 1, 1, -1); // the scene is drawn top row first
            var sharpAt = new Rect(area.x + shake.x, area.y + shake.y, area.width, area.height);
            r.Soft.gameObject.SetActive(take != null);
            if (take is not { } t)
            {
                Look.Place(r.Band, sharpAt);
                Look.Place(r.Sharp.rectTransform, new Rect(0, 0, area.width, area.height));
                r.Mask.softness = Vector2Int.zero;
                r.Sharp.uvRect = whole;
                return;
            }
            var c = t.Crop;
            // the scene is drawn top row first (v 0 is its top row), so the image's bottom edge samples the crop's last row
            var uv = new Rect(c.x / FishingScene.W, c.yMax / FishingScene.H, c.width / FishingScene.W, -c.height / FishingScene.H);
            (r.Soft.uvRect, r.Sharp.uvRect) = (uv, uv);
            // the mock's mask: sharp within 10·zoom art px of the focus line, fading out over the next 26·zoom; a
            // RectMask2D fades inside its edge over half its softness. Coming in, the band narrows from the whole picture.
            var focus = area.y + (t.Focus - c.y) / c.height * area.height;
            var fade = 26 * t.Zoom * scale;
            var half = Mathf.Lerp(area.height, 10 * t.Zoom * scale + fade, amount);
            var y0 = Mathf.Round(focus - half);
            Look.Place(r.Band, new Rect(area.x, y0, area.width, Mathf.Round(focus + half) - y0));
            Look.Place(r.Sharp.rectTransform, new Rect(0, area.y - y0, area.width, area.height));
            r.Mask.softness = new Vector2Int(0, Mathf.RoundToInt(2 * fade * amount));
        }

        static void Say(Text t, string words)
        {
            t.text = words;
            Look.Resize(t.rectTransform, new Vector2(Look.Width(t), Mathf.Ceil(t.preferredHeight)));
        }

        static void Fade(Graphic g, float a) => g.color = new Color(g.color.r, g.color.g, g.color.b, a);
    }
}
