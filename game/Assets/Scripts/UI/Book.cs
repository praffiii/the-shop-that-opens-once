using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Shop
{
    /// <summary>The book's sections, behind its ribbon tabs: the nights, the fish of Bellwood and the rare ones.</summary>
    public enum BookSection { Malam, Ikan, Langka }

    /// <summary>
    /// Satria's journal as a book open on his desk, opened with J when he is free (the spec's "The journal"). Malam holds
    /// the nights written so far (no spoilers: the rest are blank lines); Ikan and Langka the fish, caught in colour and
    /// the rest in pencil, with a taped sketch card of the one picked. The art (book/, from book.js) is 320 x 180 art px at
    /// the largest whole scale, in the middle of the canvas; the words are labels laid over it. Await <see cref="Show"/>.
    /// </summary>
    public sealed class Book : MonoBehaviour
    {
        const int W = 320, H = 180, TurnFrames = 6;
        const float TurnFrame = 1f / 12f;
        static readonly string[] Ribbons = { "malam", "ikan", "langka" };
        static readonly string[] Morphs = { "normal", "albino", "emas", "bayang" };
        static readonly string[] MorphNames = { "Common", "Albino", "Golden", "Shadow" };
        static readonly Color Paper = Art.Color("#fffaf0"), Paper2 = Art.Color("#f6ead0"), Paper3 = Art.Color("#ead9b4");
        static readonly Color Pencil = Art.Color("#c9b48c"), Pencil2 = Art.Color("#8f7a58"), Blue = Art.Color("#2f6fae");
        static readonly Color Red = Art.Color("#d8503f"), Record = Art.Color("#ef9c7d");
        // a grid of fish on the left page: columns, cell size; cells start at (20, 34)
        static readonly (int cols, int w, int h)[] Grids = { default, (3, 44, 32), (2, 66, 32) };
        static readonly Species[] Common = FishData.All.Where(s => s.Star == 0).Concat(new Species[2]).ToArray();
        static readonly Species[] Rare = FishData.All.Where(s => s.Star > 0).ToArray();
        // the sketch card on the right page
        static readonly RectInt Card = new(172, 32, 124, 54);
        // the pixel font's line is 13 canvas px; the journal's ruled lines are 7 art px apart, 14 at the book's usual scale
        const float RuledLine = 14f / 13f;

        RectTransform book, art, words, fishArt, nightArt, fishWords, nightWords, sheet;
        Image dim, page, card, cardFish, ring, nightRing, fill, marker, markerTop, separator, ruler;
        readonly Image[] tabs = new Image[3], stamps = new Image[4], checks = new Image[7], dashes = new Image[7];
        readonly RectTransform[] cells = new RectTransform[12];
        readonly Image[] cellArt = new Image[12];
        readonly Image[] sheetParts = new Image[4];
        Text heading, count, rightHeading, pageLeft, pageRight, nightPage, noteIkan, noteLangka, hint;
        readonly Text[] rowNames = new Text[4], rowValues = new Text[4], morphNames = new Text[4], nightLines = new Text[7];
        readonly List<(Text text, Rect at)> placed = new();
        readonly Dictionary<int, NightChapter> nights = new();
        readonly int[] picked = { 6, 0, 0 }; // the last night, the first fish
        Vector2 origin, laidOut;
        bool closed, turning;

        /// <summary>The section open.</summary>
        public BookSection Section { get; private set; } = BookSection.Ikan;
        /// <summary>The cell picked in the section open (in Malam, the night picked, from 0).</summary>
        public int Selected => picked[(int)Section];
        /// <summary>How many canvas px an art px is.</summary>
        public int Scale { get; private set; } = 2;
        public bool Open => gameObject.activeSelf;

        public static Book Create(Transform parent)
        {
            var b = Look.Node("Book", parent).gameObject.AddComponent<Book>();
            b.dim = Look.Block("dim", b.transform, default, new Color(Look.Ink.r, Look.Ink.g, Look.Ink.b, .6f));
            b.book = Look.Node("book", b.transform);
            b.art = Look.Node("art", b.book, new Rect(0, 0, W, H));
            b.words = Look.Node("words", b.book);
            b.Build();
            b.gameObject.SetActive(false);
            return b;
        }

        void Build()
        {
            Look.Picture("base", art, Piece("base"));
            page = Look.Picture("page", art);
            for (var i = 0; i < 3; i++)
                tabs[i] = Look.Picture("tab_" + Ribbons[i], art);

            fishArt = Look.Node("fish", art);
            for (var i = 0; i < cells.Length; i++)
            {
                cells[i] = Look.Node("cell", fishArt);
                cells[i].gameObject.AddComponent<RectMask2D>(); // a long fish is cut at its cell, as a sketch at the page's grid
                cellArt[i] = Look.Picture("fish", cells[i]);
            }
            ring = Look.Picture("ring", fishArt);
            card = Look.Picture("card", fishArt);
            cardFish = Look.Picture("card_fish", fishArt);
            separator = Look.Block("separator", fishArt, default, Pencil);
            ruler = Look.Picture("ruler", fishArt, Piece("ruler"));
            fill = Look.Block("record", ruler.transform, default, Record);
            marker = Look.Block("marker", ruler.transform, default, Red);
            markerTop = Look.Block("marker_top", ruler.transform, default, Red);
            for (var i = 0; i < 4; i++)
            {
                stamps[i] = Look.Picture("stamp", fishArt);
                Look.Move(stamps[i].rectTransform, new Vector2(179 + i * 31, 125));
            }

            nightArt = Look.Node("nights", art);
            for (var i = 0; i < 7; i++)
            {
                checks[i] = Look.Picture("check", nightArt, Piece("check"));
                Look.Move(checks[i].rectTransform, new Vector2(286, NightY(i) + 2));
                dashes[i] = Look.Picture("dash", nightArt, Piece("dash"));
                Look.Move(dashes[i].rectTransform, new Vector2(196, NightY(i) + 5));
            }
            nightRing = Look.Picture("ring", nightArt, Piece("ring_night"));

            sheet = Look.Node("sheet", art);
            var colours = new[] { Look.Ink, Paper2, Paper, Paper3 };
            for (var i = 0; i < 4; i++) sheetParts[i] = Look.Block("sheet", sheet, default, colours[i]);
            sheet.gameObject.SetActive(false);

            heading = Word(words, new Rect(20, 15, 0, 0));
            rightHeading = Word(words, new Rect(172, 15, 0, 0));
            pageLeft = Word(words, new Rect(25, 162, 0, 0), Pencil2);
            pageRight = Word(words, new Rect(275, 162, 20, 8), Pencil2, TextAnchor.UpperRight);

            fishWords = Look.Node("fish", words);
            count = Word(fishWords, new Rect(110, 15, 42, 8), Pencil2, TextAnchor.UpperRight);
            for (var i = 0; i < 4; i++)
            {
                rowNames[i] = Word(fishWords, new Rect(172, 89 + i * 8, 0, 0), Pencil2);
                rowValues[i] = Word(fishWords, new Rect(206, 89 + i * 8, 0, 0));
                morphNames[i] = Word(fishWords, new Rect(172 + i * 31, 140, 28, 8), Pencil, TextAnchor.UpperCenter);
            }
            noteIkan = Word(fishWords, new Rect(172, 128, 124, 22));
            noteLangka = Word(fishWords, new Rect(172, 149, 124, 20));
            hint = Word(fishWords, new Rect(172, 92, 124, 40), Pencil2);

            nightWords = Look.Node("nights", words);
            nightPage = Word(nightWords, new Rect(22, 35, 128, 128));
            nightPage.lineSpacing = RuledLine;
            for (var i = 0; i < 7; i++) nightLines[i] = Word(nightWords, new Rect(184, NightY(i), 0, 0));
        }

        // a label at an art rect (no width: sized to its text), placed again on each Fit
        Text Word(Transform parent, Rect at, Color? colour = null, TextAnchor align = TextAnchor.UpperLeft)
        {
            var t = Look.Label("", parent, new Rect(at.position * Scale, at.size * Scale), colour);
            t.alignment = align;
            placed.Add((t, at));
            return t;
        }

        static Sprite Piece(string id) => Art.Sprite(Art.Texture("book/" + id));

        /// <summary>Lays the book out on a canvas of this size: at the largest whole scale that shows it all, in the middle.</summary>
        public void Fit(Vector2 canvas)
        {
            laidOut = canvas;
            Scale = Mathf.Max(1, Mathf.FloorToInt(Mathf.Min(canvas.x / W, canvas.y / H)));
            origin = new Vector2(Mathf.Floor((canvas.x - W * Scale) / 2), Mathf.Floor((canvas.y - H * Scale) / 2));
            Look.Place(dim.rectTransform, new Rect(Vector2.zero, canvas));
            Look.Place(book, new Rect(origin, new Vector2(W, H) * Scale));
            art.localScale = new Vector3(Scale, Scale, 1);
            foreach (var (t, at) in placed)
                if (at.width > 0) Look.Place(t.rectTransform, new Rect(at.position * Scale, at.size * Scale));
                else Look.Move(t.rectTransform, at.position * Scale);
        }

        /// <summary>The nights Satria has written up: every night before the one he is living, and all seven once the story is told.</summary>
        public IReadOnlyList<int> WrittenNights() =>
            Enumerable.Range(1, 7).Where(n => n < Game.Chapter || Game.Chapter >= Game.Epilogue).ToList();

        /// <summary>The picture in cell <paramref name="i"/> of the fish section open.</summary>
        public Sprite CellSprite(int i) => cellArt[i].sprite;

        public async Awaitable Show()
        {
            Fit(Main.Size);
            var written = WrittenNights();
            if (written.Count > 0 && !written.Contains(picked[0] + 1)) picked[0] = written[^1] - 1;
            Refresh();
            closed = false;
            gameObject.SetActive(true);
            Sound.Play("book_open");
            while (!closed)
            {
                if (Main.Size != laidOut) Fit(Main.Size); // the window was resized
                Swim();
                await Main.Frame();
            }
            Sound.Play("book_close");
            gameObject.SetActive(false);
        }

        public bool Handle()
        {
            if (!Open) return false;
            if (turning) return true;
            var s = (int)Section;
            var arrows = Controls.Arrows;
            if (Controls.Cancel || Controls.Journal) closed = true;
            else if (Controls.Turn != 0) Main.Run(Turn((s + Controls.Turn + 3) % 3));
            else if (arrows != Vector2Int.zero) Step(arrows);
            else if (Controls.Click) Click();
            return true;
        }

        void Click()
        {
            var s = (int)Section;
            var tab = -1;
            for (var i = 0; i < 3; i++)
                if (Hit(306, 19 + i * 15, 14, 13)) tab = i;
            if (tab >= 0) Main.Run(Turn(tab));
            else if (Hit(14, 160, 12, 11)) Main.Run(Turn((s + 2) % 3));
            else if (Hit(294, 160, 12, 11)) Main.Run(Turn((s + 1) % 3));
            else if (Section == BookSection.Malam)
            {
                foreach (var n in WrittenNights())
                    if (Hit(172, NightY(n - 1) - 3, 124, 14)) Pick(n - 1);
            }
            else
                for (var i = 0; i < List.Length; i++)
                    if (Hit(CellAt(i))) Pick(i);
        }

        bool Hit(int x, int y, int w, int h) => Hit(new RectInt(x, y, w, h));
        bool Hit(RectInt r) => Look.Hit(new Rect(origin + (Vector2)r.position * Scale, (Vector2)r.size * Scale));

        // the arrows move the pick: round the grid, or up and down the nights written
        void Step(Vector2Int d)
        {
            if (Section == BookSection.Malam)
            {
                var written = WrittenNights();
                if (written.Count == 0 || d.y == 0) return;
                var at = Mathf.Max(0, written.ToList().IndexOf(picked[0] + 1));
                Pick(written[(at + d.y + written.Count) % written.Count] - 1);
            }
            else
            {
                var n = List.Length;
                Pick(((Selected + d.x + d.y * Grid.cols) % n + n) % n);
            }
        }

        void Pick(int i)
        {
            picked[(int)Section] = i;
            Refresh();
        }

        Species[] List => Section == BookSection.Langka ? Rare : Common;
        (int cols, int w, int h) Grid => Grids[(int)Section];
        RectInt CellAt(int i) => new(20 + i % Grid.cols * Grid.w, 34 + i / Grid.cols * Grid.h, Grid.w, Grid.h - 3);

        // to another section: the sheet turns over in six stepped frames, the new pages already under it
        async Awaitable Turn(int to)
        {
            if (to == (int)Section || turning) return;
            turning = true;
            var forward = to > (int)Section;
            Section = (BookSection)to;
            Refresh();
            Sound.Play("page_turn");
            words.gameObject.SetActive(false);
            sheet.gameObject.SetActive(true);
            for (var k = 0; k < TurnFrames && !closed; k++)
            {
                var w = Mathf.RoundToInt(145 * (k < 3 ? 1 - (k + 1) / 4f : (k - 2) / 4f));
                var lift = k is 2 or 3 ? 2 : 1;
                var right = forward == k < 3;
                Sheet(right ? 161 : 160 - w, w, lift);
                for (var t = 0f; t < TurnFrame; t += Time.deltaTime) await Main.Frame();
            }
            sheet.gameObject.SetActive(false);
            words.gameObject.SetActive(true);
            turning = false;
        }

        void Sheet(int x, int w, int lift)
        {
            int y = 10 - lift, h = 161 + 2 * lift;
            Look.Place(sheetParts[0].rectTransform, new Rect(x, y, w, h));
            Look.Place(sheetParts[1].rectTransform, new Rect(x + 1, y + 1, Mathf.Max(0, w - 2), h - 2));
            Look.Place(sheetParts[2].rectTransform, new Rect(x + 1, y + 1, Mathf.Min(2, Mathf.Max(0, w - 2)), h - 2));
            Look.Place(sheetParts[3].rectTransform, new Rect(x + Mathf.Max(1, w - 4), y + 1, Mathf.Min(3, Mathf.Max(0, w - 2)), h - 2));
        }

        void Refresh()
        {
            var s = (int)Section;
            for (var i = 0; i < 3; i++)
            {
                Look.SetSprite(tabs[i], Piece($"tab_{Ribbons[i]}_{(i == s ? "on" : "off")}"));
                Look.Move(tabs[i].rectTransform, new Vector2(306, 19 + i * 15));
            }
            Look.SetSprite(page, Piece(Ribbons[s]));
            Look.SetText(pageLeft, (s * 2 + 1).ToString());
            Look.SetText(pageRight, (s * 2 + 2).ToString());
            var fish = Section != BookSection.Malam;
            fishArt.gameObject.SetActive(fish);
            fishWords.gameObject.SetActive(fish);
            nightArt.gameObject.SetActive(!fish);
            nightWords.gameObject.SetActive(!fish);
            if (fish) RefreshFish();
            else RefreshNights();
        }

        void RefreshNights()
        {
            var written = WrittenNights();
            Look.SetText(rightHeading, "The Seven Nights");
            if (written.Count == 0)
            {
                Look.SetText(heading, "Nothing written yet.");
                Look.SetText(nightPage, "");
            }
            else
            {
                var (title, text) = Night(picked[0] + 1).Written;
                Look.SetText(heading, title);
                Look.SetText(nightPage, text);
            }
            for (var i = 0; i < 7; i++)
            {
                var done = written.Contains(i + 1);
                Look.SetText(nightLines[i], done ? Lang.F("{0}. {1}", i + 1, Lang.T(Night(i + 1).NightTitle)) : $"{i + 1}.");
                nightLines[i].color = done ? Look.Ink : Pencil;
                checks[i].gameObject.SetActive(done);
                dashes[i].gameObject.SetActive(!done);
            }
            nightRing.gameObject.SetActive(written.Count > 0);
            Look.Move(nightRing.rectTransform, new Vector2(171, NightY(picked[0]) - 2));
        }

        // night i's line on the right page, its words sitting on every other ruled line (book.js: from 34, each 7)
        static int NightY(int i) => 42 + i * 14;

        NightChapter Night(int n) => nights.TryGetValue(n, out var c) ? c : nights[n] = (NightChapter)Main.Make(n);

        void RefreshFish()
        {
            var rare = Section == BookSection.Langka;
            var list = List;
            Look.SetText(heading, rare ? "Rare Fish ★" : "Fish of Bellwood");
            var known = list.Count(f => f != null);
            Look.SetText(count, $"{list.Count(f => f != null && Catches.Get(f.Id) != null)} / {known}");
            for (var i = 0; i < cells.Length; i++)
            {
                cells[i].gameObject.SetActive(i < list.Length);
                if (i >= list.Length) continue;
                var at = CellAt(i);
                Look.Place(cells[i], new Rect(at.x, at.y, at.width, at.height));
                var f = list[i];
                var r = f != null ? Catches.Get(f.Id) : null;
                var sprite = f == null ? Piece("unknown") : r != null ? FishArt.Frame(f.Id, FishSize.Sedang, Rarest(r), 0) : FishArt.Ghost(f.Id);
                Look.SetSprite(cellArt[i], sprite);
                var size = sprite.rect.size;
                Look.Move(cellArt[i].rectTransform, f == null ? new Vector2(at.width / 2 - 1, 10) : new Vector2(Mathf.Floor((at.width - size.x) / 2), Mathf.Floor((at.height - size.y) / 2)));
            }
            var picks = CellAt(Selected);
            Look.SetSprite(ring, Piece("ring_" + Ribbons[(int)Section]));
            Look.Move(ring.rectTransform, picks.position);

            var sp = list[Selected];
            var rec = sp != null ? Catches.Get(sp.Id) : null;
            Look.SetSprite(card, Piece(rec != null ? "card" : "card_blank"));
            Look.SetText(rightHeading, rec == null ? "???" : rare ? Lang.F("{0} ★", Lang.T(sp.Name)) : sp.Name);
            Look.SetText(hint, rec != null ? "" : sp != null ? "Not caught yet. Try another bait, or another hour." : "Arlo says there are fish even he has never seen.");

            var rows = rec == null ? new string[0][] : new[]
            {
                new[] { "First", rec.FirstChapter == Game.PostGame ? Lang.F("After the story · {0}", Lang.T(rec.FirstPhase.ToString())) : Lang.F("Night {0} · {1}", rec.FirstChapter, Lang.T(rec.FirstPhase.ToString())) },
                new[] { "Bait", Tackle.Names[rec.FirstBait.ToString().ToLowerInvariant()] },
                rare ? new[] { "Record", Lang.F("{0} cm · {1} · ×{2}", rec.BestCm, Lang.T(FishingView.SizeWords[rec.BestSize]), rec.Count) }
                     : new[] { "Record", Lang.F("{0} cm · {1}", rec.BestCm, Lang.T(FishingView.SizeWords[rec.BestSize])) },
                rare ? null : new[] { "Caught", $"×{rec.Count}" },
            }.Where(row => row != null).ToArray();
            for (var i = 0; i < 4; i++)
            {
                Look.SetText(rowNames[i], i < rows.Length ? rows[i][0] : "");
                Look.SetText(rowValues[i], i < rows.Length ? rows[i][1] : "");
            }

            separator.gameObject.SetActive(rec != null);
            Look.Place(separator.rectTransform, new Rect(172, rare ? 146 : 126, 124, 1));
            ruler.gameObject.SetActive(rec != null && !rare);
            if (rec != null && !rare)
            {
                var w = Mathf.Min(120, Mathf.RoundToInt(rec.BestCm * 1.5f));
                Look.Place(fill.rectTransform, new Rect(176, 153, w, 2));
                Look.Place(marker.rectTransform, new Rect(176 + w, 149, 1, 11));
                Look.Place(markerTop.rectTransform, new Rect(175 + w, 149, 3, 1));
            }
            for (var i = 0; i < 4; i++)
            {
                var found = rec != null && rec.Morphs.Contains((Morph)i);
                stamps[i].gameObject.SetActive(rare && sp != null);
                Look.SetSprite(stamps[i], Piece(found ? "stamp_" + Morphs[i] : "stamp_none"));
                Look.SetText(morphNames[i], rare && sp != null ? MorphNames[i] : "");
                morphNames[i].color = found ? Look.Ink : Pencil;
            }
            var arlo = rec?.Who == "arlo";
            var note = rec == null ? "" : arlo ? Lang.F("Arlo: {0}", Lang.T(sp.ArloNote)) : sp.SatriaNote;
            Look.SetText(rare ? noteLangka : noteIkan, note);
            Look.SetText(rare ? noteIkan : noteLangka, "");
            noteIkan.color = noteLangka.color = arlo ? Blue : Look.Ink;
            Swim();
        }

        // the colour of the rarest morph found (the later the rarer)
        static Morph Rarest(Record r) => r.Morphs.Count > 0 ? r.Morphs.Max() : Morph.Normal;

        // the fish on the sketch card swims at 6 fps and bobs; one not caught is a still pencil sketch
        void Swim()
        {
            if (Section == BookSection.Malam) return;
            var sp = List[Selected];
            cardFish.gameObject.SetActive(sp != null);
            if (sp == null) return;
            var rec = Catches.Get(sp.Id);
            var sprite = rec != null ? FishArt.Frame(sp.Id, rec.BestSize, Rarest(rec), (int)(Time.time * 6) % 4) : FishArt.Ghost(sp.Id);
            var bob = rec != null && (int)(Time.time * 2) % 4 >= 2 ? 1 : 0;
            var size = sprite.rect.size;
            var s = Mathf.Clamp(Mathf.Min(Mathf.FloorToInt((Card.width - 8) / size.x), Mathf.FloorToInt((Card.height - 8) / size.y)), 1, 2);
            Look.SetSprite(cardFish, sprite, s);
            Look.Move(cardFish.rectTransform, new Vector2(Card.x + Mathf.Floor((Card.width - size.x * s) / 2), Card.y + Mathf.Floor((Card.height - size.y * s) / 2) + bob));
        }
    }
}
