using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Shop
{
    /// <summary>The book's sections, behind its ribbon tabs: the nights, the fish of Bellwood, the rare ones and, once he is met, the mythic.</summary>
    public enum BookSection { Malam, Ikan, Langka, Legenda }

    /// <summary>
    /// Satria's journal as a book open on his desk, opened with J when he is free (the spec's "The journal"). Malam holds
    /// the nights written so far (no spoilers: the rest are blank lines); Ikan and Langka the fish, caught in colour and
    /// the rest in pencil, with a taped sketch card of the one picked. The art (book/, from book.js) is 320 x 180 art px at
    /// the largest whole scale, in the middle of the canvas; the words are labels laid over it. Once Raja Muara is met a
    /// fourth, gold section opens behind its own tab: a gold spread for each mythic met, in the order they were met, his
    /// Legenda page as the journal mock's option C made richer. A/D turn through every spread in a ring. Await
    /// <see cref="Show"/>.
    /// </summary>
    public sealed class Book : MonoBehaviour
    {
        const int W = 320, H = 180, TurnFrames = 6;
        const float TurnFrame = 1f / 12f;
        static readonly string[] Ribbons = { "malam", "ikan", "langka", "legenda" };
        static readonly string[] Morphs = { "normal", "albino", "emas", "bayang" };
        static readonly string[] MorphNames = { "Common", "Albino", "Golden", "Shadow" };
        static readonly Color Paper = Art.Color("#fffaf0"), Paper2 = Art.Color("#f6ead0"), Paper3 = Art.Color("#ead9b4");
        static readonly Color Pencil = Art.Color("#c9b48c"), Pencil2 = Art.Color("#8f7a58"), Blue = Art.Color("#2f6fae");
        static readonly Color Red = Art.Color("#d8503f"), Record = Art.Color("#ef9c7d");
        static readonly Color Gold3 = Art.Color("#a8732f"), Water = Art.Color("#b6c6ea");
        // a grid of fish on the left page: columns, cell size; cells start at (20, 34)
        static readonly (int cols, int w, int h)[] Grids = { default, (3, 44, 32), (2, 66, 32) };
        static readonly Species[] Common = FishData.All.Where(s => s.Star == 0).Concat(new Species[2]).ToArray();
        static readonly Species[] Rare = FishData.All.Where(s => s.Star > 0).ToArray();
        // the sketch card on the right page
        static readonly RectInt Card = new(172, 32, 124, 54);
        // the pixel font's line is 13 canvas px; the journal's ruled lines are 7 art px apart, 14 at the book's usual scale
        const float RuledLine = 14f / 13f;
        // the Legenda page: its stars, and how many tally marks fit before the count
        static readonly Vector2Int[] Stars = { new(28, 48), new(44, 56), new(63, 45), new(104, 52), new(118, 61), new(140, 66), new(36, 66), new(90, 60) };
        const int Tallies = 30;
        const string Guardian = "Old guardian of the estuary", Gave = "The old guardian of the estuary. He gave Father's hook back.";
        // Si Gigi Batu's page (the journal mock 2026-12-09): his two lines, his fin's place over the pencil sea and its
        // water line, and the rain over his storm
        const string Deep = "The stone-toothed shark of the deep", Left = "He left a tooth in the jetty post.";
        const int FinX = 52, FinTop = 64, GigiWater = 101, Raindrops = 16;
        static readonly Color Foam = Art.Color("#e8eefa");
        // the mythics with a gold spread, each once met
        static readonly string[] Legends = new[] { RajaMuara.Id, SiGigiBatu.Id }.Concat(Myths.All.Select(m => m.Id)).Append(Senandung.Id).ToArray();

        RectTransform book, art, words, fishArt, nightArt, fishWords, nightWords, sheet;
        Image dim, page, card, cardFish, ring, nightRing, fill, marker, markerTop, separator, ruler;
        readonly Image[] tabs = new Image[4], stamps = new Image[4], checks = new Image[7], dashes = new Image[7];
        readonly RectTransform[] cells = new RectTransform[12];
        readonly Image[] cellArt = new Image[12];
        readonly Image[] sheetParts = new Image[4];
        Text heading, count, rightHeading, pageLeft, pageRight, nightPage, noteIkan, noteLangka, hint;
        readonly Text[] rowNames = new Text[4], rowValues = new Text[4], morphNames = new Text[4], nightLines = new Text[7];
        readonly List<(Text text, Rect at)> placed = new();
        readonly Dictionary<int, NightChapter> nights = new();
        readonly int[] picked = { 6, 0, 0, 0 }; // the last night, the first fish
        RectTransform legendArt, legendWords;
        Image king, notes;
        readonly Image[] starDots = new Image[8], ripples = new Image[6], glints = new Image[2];
        readonly RectTransform[] starCrosses = new RectTransform[8];
        readonly List<Image> tally = new();
        readonly List<(RectTransform node, Vector2 at)> anchors = new();
        Text day, seen, arlo;
        RectTransform gigiArt, gigiWords;
        Image fin, gigiNotes;
        readonly Image[] rain = new Image[Raindrops], foam = new Image[8], gigiRipples = new Image[6], gigiGlints = new Image[2];
        Text gigiDay, gigiArlo;
        // a later mythic's page (Myths): his plate, his name and what he is, the seal's day, the weather, the trace, Arlo
        RectTransform mythArt, mythWords;
        Image plate;
        readonly Image[] mythGlints = new Image[2];
        Text mythName, mythEpithet, mythDay, mythWeather, mythRodLabel, mythRod, mythTrace, mythArlo;
        RectTransform lostList; // Senandung Senja's page: the things lost at sea, each ticked once home
        readonly Text[] lostNames = new Text[3];
        readonly Image[] lostChecks = new Image[3];
        Vector2 origin, laidOut;
        bool closed, turning;

        /// <summary>The section open.</summary>
        public BookSection Section { get; private set; } = BookSection.Ikan;
        /// <summary>The cell picked in the section open (in Malam, the night picked, from 0).</summary>
        public int Selected => picked[(int)Section];
        /// <summary>How many canvas px an art px is.</summary>
        public int Scale { get; private set; } = 2;
        public bool Open => gameObject.activeSelf;
        /// <summary>How many sections the book has: the gold Legenda only once a mythic is met.</summary>
        public int Sections => Mythics.Count > 0 ? 4 : 3;
        /// <summary>The mythics met, a gold spread each, in the order they were met.</summary>
        public IReadOnlyList<string> Mythics => Met();
        /// <summary>The mythic whose spread is open in the Legenda section; null in the others.</summary>
        public string Mythic { get; private set; }
        /// <summary>Every word the Legenda pages write.</summary>
        public static readonly string[] LegendaWords =
        {
            "Raja Muara", Guardian, "crown fin", "Bellwood fishermen's hooks", "glowing spots", "MET", "Day {0}", RajaMuara.Caption,
            "Father's brass hook", "Arlo: {0}", Gave, "Seen again",
            "Si Gigi Batu", Deep, "torn fin", "longer than the jetty", "The jetty's end post", "Weather", "Storm, high tide", "Rod",
            Left, SiGigiBatu.Leaving, "He left this behind: {0}",
        };

        static List<string> Met() => Legends.Where(id => Catches.Met(id) != null).OrderBy(id => Catches.Met(id).MetDay).ToList();

        // The book as a ring of spreads: Malam, Ikan, Langka, then each mythic's.
        int Spreads => 3 + Mythics.Count;
        int Spread => Section == BookSection.Legenda ? 3 + Met().IndexOf(Mythic) : (int)Section;

        void OpenAt(int spread)
        {
            Section = spread < 3 ? (BookSection)spread : BookSection.Legenda;
            Mythic = spread < 3 ? null : Met()[spread - 3];
        }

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
            for (var i = 0; i < tabs.Length; i++)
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

            BuildLegend();
            BuildGigi();
            BuildMyth();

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

        // the Legenda page over the gold art (book/legenda): him swimming under the water line, the stars, the notes, the seal
        // with its glint, the photo and the hook taped down at a slant; its words, and the tally of sightings
        void BuildLegend()
        {
            legendArt = Look.Node("legenda", art);
            king = Look.Picture("king", legendArt);
            Look.Block("water", legendArt, new Rect(22, 101, 130, 1), Water);
            for (var i = 0; i < ripples.Length; i++) ripples[i] = Look.Block("ripple", legendArt, new Rect(0, 0, 10, 1), Pencil);
            notes = Look.Picture("notes", legendArt);
            for (var i = 0; i < Stars.Length; i++)
            {
                var (x, y) = (Stars[i].x, Stars[i].y);
                starCrosses[i] = Look.Node("twinkle", legendArt);
                foreach (var (dx, dy) in new[] { (-1, 0), (1, 0), (0, -1), (0, 1) }) Look.Block("ray", starCrosses[i], new Rect(x + dx, y + dy, 1, 1), Pencil);
                starDots[i] = Look.Block("star", legendArt, new Rect(x, y, 1, 1), Pencil2);
            }
            glints[0] = Glint(legendArt, new RectInt(52, 23, 70, 10));
            glints[1] = Glint(legendArt, new RectInt(180, 23, 42, 42));

            var photo = Tilted("photo", legendArt, new Vector2(266, 40), .07f);
            Look.Block("mount", photo, new Rect(-35, -24, 70, 48), Paper2);
            Look.Block("edge", photo, new Rect(-35, 23, 70, 1), Pencil);
            Look.Move(Look.Picture("print", photo, Art.Sprite(Art.Texture($"cards/{RajaMuara.PhotoCard}_small"))).rectTransform, new Vector2(-32, -21));
            Look.Move(Look.Picture("tape", legendArt, Piece("tape")).rectTransform, new Vector2(257, 14));
            var hook = Tilted("hook", legendArt, new Vector2(183, 91), .3f);
            Look.Move(Look.Picture("brass", hook, Art.Sprite(Art.Texture("fish/hook"))).rectTransform, new Vector2(-5, -7));
            Look.Move(Look.Picture("tape", legendArt, Piece("tape")).rectTransform, new Vector2(175, 86));

            legendWords = Look.Node("legenda", words);
            var title = Word(legendWords, new Rect(36, 23, 100, 10), Gold3, TextAnchor.UpperCenter);
            title.fontSize = Look.FontSize * 16 / 11;
            Look.SetText(title, "Raja Muara");
            Look.SetText(Word(legendWords, new Rect(22, 35, 128, 8), Pencil2, TextAnchor.UpperCenter), Guardian);
            Look.SetText(Word(legendWords, new Rect(100, 72, 0, 0), Pencil2), "crown fin");
            Look.SetText(Word(legendWords, new Rect(22, 125, 0, 0), Pencil2), "Bellwood fishermen's hooks");
            Look.SetText(Word(legendWords, new Rect(92, 117, 0, 0), Pencil2), "glowing spots");
            var seal = Anchor(legendWords, new Vector2(201, 44));
            seal.localRotation = Quaternion.Euler(0, 0, .2f * Mathf.Rad2Deg);
            Look.SetText(Word(seal, new Rect(-20, -8, 40, 8), Gold3, TextAnchor.UpperCenter), "MET");
            day = Word(seal, new Rect(-20, 0, 40, 8), Gold3, TextAnchor.UpperCenter);
            day.name = "day";
            Look.SetText(Word(legendWords, new Rect(226, 67, 80, 8), Pencil2, TextAnchor.UpperCenter), RajaMuara.Caption);
            Look.SetText(Word(legendWords, new Rect(216, 89, 0, 0), Pencil2), "Father's brass hook");
            arlo = Word(legendWords, new Rect(176, 110, 118, 20), Blue);
            arlo.name = "arlo";
            Look.SetText(Word(legendWords, new Rect(172, 132, 0, 0), Pencil2), "Seen again");
            seen = Word(legendWords, new Rect(256, 143, 40, 8), Look.Ink, TextAnchor.UpperRight);
            seen.name = "count";
        }

        // Si Gigi Batu's page over his gold art (book/legenda_gigi): his torn fin cut at the water line, the rain, the foam
        // and ripples, the notes, the sketch of the end post tilted on the right page, the glints; its words
        void BuildGigi()
        {
            gigiArt = Look.Node("legenda_gigi", art);
            fin = Look.Picture("fin", gigiArt);
            for (var i = 0; i < rain.Length; i++) rain[i] = Look.Picture("rain", gigiArt, Piece("rain"));
            for (var i = 0; i < foam.Length; i++) foam[i] = Look.Block("foam", gigiArt, new Rect(0, 0, 2, 1), Foam);
            for (var i = 0; i < gigiRipples.Length; i++) gigiRipples[i] = Look.Block("ripple", gigiArt, new Rect(0, 0, 10, 1), Pencil);
            gigiNotes = Look.Picture("notes", gigiArt);
            gigiGlints[0] = Glint(gigiArt, new RectInt(52, 23, 70, 10));
            gigiGlints[1] = Glint(gigiArt, new RectInt(180, 23, 42, 42));
            var post = Tilted("post", gigiArt, new Vector2(266, 42), .06f);
            Look.Move(Look.Picture("sketch", post, Piece("gigi_post")).rectTransform, new Vector2(-28, -25));
            Look.Move(Look.Picture("tape", gigiArt, Piece("tape")).rectTransform, new Vector2(257, 14));

            gigiWords = Look.Node("legenda_gigi", words);
            var title = Word(gigiWords, new Rect(36, 23, 100, 10), Gold3, TextAnchor.UpperCenter);
            title.fontSize = Look.FontSize * 16 / 11;
            Look.SetText(title, "Si Gigi Batu");
            Look.SetText(Word(gigiWords, new Rect(22, 35, 128, 8), Pencil2, TextAnchor.UpperCenter), Deep);
            Look.SetText(Word(gigiWords, new Rect(112, 66, 0, 0), Pencil2), "torn fin");
            Look.SetText(Word(gigiWords, new Rect(40, 130, 0, 0), Pencil2), "longer than the jetty");
            var seal = Anchor(gigiWords, new Vector2(201, 44));
            seal.localRotation = Quaternion.Euler(0, 0, .2f * Mathf.Rad2Deg);
            Look.SetText(Word(seal, new Rect(-20, -8, 40, 8), Gold3, TextAnchor.UpperCenter), "MET");
            gigiDay = Word(seal, new Rect(-20, 0, 40, 8), Gold3, TextAnchor.UpperCenter);
            gigiDay.name = "gigi_day";
            Look.SetText(Word(gigiWords, new Rect(226, 69, 80, 8), Pencil2, TextAnchor.UpperCenter), "The jetty's end post");
            Look.SetText(Word(gigiWords, new Rect(172, 82, 0, 0), Pencil2), "Weather");
            Look.SetText(Word(gigiWords, new Rect(204, 82, 0, 0)), "Storm, high tide");
            Look.SetText(Word(gigiWords, new Rect(172, 91, 0, 0), Pencil2), "Rod");
            Look.SetText(Word(gigiWords, new Rect(204, 91, 0, 0)), "Father's brass hook");
            Look.SetText(Word(gigiWords, new Rect(172, 108, 124, 16)), Left);
            gigiArlo = Word(gigiWords, new Rect(176, 129, 118, 20), Blue);
            gigiArlo.name = "gigi_arlo";
        }

        // A later mythic's page over the shared gold art (book/legenda_myth): his plate in its gilt window, the glints; its
        // words, written for whichever mythic is open
        void BuildMyth()
        {
            mythArt = Look.Node("legenda_myth", art);
            plate = Look.Picture("plate", mythArt);
            Look.Move(plate.rectTransform, new Vector2(30, 48));
            mythGlints[0] = Glint(mythArt, new RectInt(52, 23, 70, 10));
            mythGlints[1] = Glint(mythArt, new RectInt(180, 23, 42, 42));

            mythWords = Look.Node("legenda_myth", words);
            mythName = Word(mythWords, new Rect(36, 23, 100, 10), Gold3, TextAnchor.UpperCenter);
            mythName.fontSize = Look.FontSize * 16 / 11;
            mythName.name = "myth_name";
            mythEpithet = Word(mythWords, new Rect(22, 35, 128, 8), Pencil2, TextAnchor.UpperCenter);
            var seal = Anchor(mythWords, new Vector2(201, 44));
            seal.localRotation = Quaternion.Euler(0, 0, .2f * Mathf.Rad2Deg);
            Look.SetText(Word(seal, new Rect(-20, -8, 40, 8), Gold3, TextAnchor.UpperCenter), "MET");
            mythDay = Word(seal, new Rect(-20, 0, 40, 8), Gold3, TextAnchor.UpperCenter);
            mythDay.name = "myth_day";
            Look.SetText(Word(mythWords, new Rect(172, 76, 0, 0), Pencil2), "Weather");
            mythWeather = Word(mythWords, new Rect(204, 76, 96, 8));
            mythRodLabel = Word(mythWords, new Rect(172, 85, 0, 0), Pencil2);
            mythRod = Word(mythWords, new Rect(204, 85, 0, 0));
            mythRod.name = "myth_rod";
            mythTrace = Word(mythWords, new Rect(172, 108, 124, 16));
            mythTrace.name = "myth_trace";
            mythArlo = Word(mythWords, new Rect(176, 129, 118, 20), Blue);
            mythArlo.name = "myth_arlo";
            lostList = Look.Node("lost", mythWords);
            for (var i = 0; i < lostNames.Length; i++)
            {
                lostChecks[i] = Look.Picture($"lost_check_{i}", lostList, Piece("check"));
                Look.Move(lostChecks[i].rectTransform, new Vector2(172, 98 + 9 * i));
                lostNames[i] = Word(lostList, new Rect(181, 96 + 9 * i, 116, 8));
                lostNames[i].name = $"lost_{i}";
            }
        }

        // a band of light that sweeps over the gold inside this rect (book.js glint_<height>)
        Image Glint(Transform parent, RectInt at)
        {
            var mask = Look.Node("glint", parent, new Rect(at.x, at.y, at.width, at.height));
            mask.gameObject.AddComponent<RectMask2D>();
            return Look.Picture("band", mask, Piece("glint_" + at.height));
        }

        // a node at an art point, turned clockwise by this many radians (as the mock's canvas rotate, y down)
        static RectTransform Tilted(string name, Transform parent, Vector2 at, float radians)
        {
            var node = Look.Node(name, parent);
            Look.Move(node, at);
            node.localRotation = Quaternion.Euler(0, 0, -radians * Mathf.Rad2Deg);
            return node;
        }

        // a node among the words at an art point, placed again on each Fit; its labels are laid out from it
        RectTransform Anchor(Transform parent, Vector2 at)
        {
            var node = Look.Node("anchor", parent);
            Look.Move(node, at * Scale);
            anchors.Add((node, at));
            return node;
        }

        // a label at an art rect (no width: sized to its text), placed again on each Fit
        Text Word(Transform parent, Rect at, Color? colour = null, TextAnchor align = TextAnchor.UpperLeft)
        {
            var t = Look.Label("", parent, new Rect(at.position * Scale, at.size * Scale), colour);
            t.alignment = align;
            placed.Add((t, at));
            return t;
        }

        // moves a label to another art rect, kept for the next Fit
        void Reword(Text t, Rect at)
        {
            placed[placed.FindIndex(p => p.text == t)] = (t, at);
            Lay(t, at);
        }

        void Lay(Text t, Rect at)
        {
            if (at.width > 0) Look.Place(t.rectTransform, new Rect(at.position * Scale, at.size * Scale));
            else Look.Move(t.rectTransform, at.position * Scale);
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
            foreach (var (t, at) in placed) Lay(t, at);
            foreach (var (node, at) in anchors) Look.Move(node, at * Scale);
        }

        /// <summary>The nights Satria has written up: every night before the one he is living, and all seven once the story is told.</summary>
        public IReadOnlyList<int> WrittenNights() =>
            Enumerable.Range(1, 7).Where(n => n < Game.Chapter || Game.Chapter >= Game.Epilogue).ToList();

        /// <summary>The picture in cell <paramref name="i"/> of the fish section open.</summary>
        public Sprite CellSprite(int i) => cellArt[i].sprite;

        public async Awaitable Show()
        {
            Fit(Main.Size);
            if ((int)Section >= Sections || (Section == BookSection.Legenda && !Met().Contains(Mythic))) OpenAt((int)BookSection.Ikan);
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
            var arrows = Controls.Arrows;
            if (Controls.Cancel || Controls.Journal) closed = true;
            else if (Controls.Turn != 0) Main.Run(Turn((Spread + Controls.Turn + Spreads) % Spreads));
            else if (arrows != Vector2Int.zero) Step(arrows);
            else if (Controls.Click) Click();
            return true;
        }

        void Click()
        {
            var tab = -1;
            for (var i = 0; i < Sections; i++)
                if (Hit(306, 19 + i * 15, 14, 13)) tab = i;
            if (tab >= 0) Main.Run(Turn(tab)); // the gold tab opens the first mythic's spread
            else if (Hit(14, 160, 12, 11)) Main.Run(Turn((Spread + Spreads - 1) % Spreads));
            else if (Hit(294, 160, 12, 11)) Main.Run(Turn((Spread + 1) % Spreads));
            else if (Section == BookSection.Malam)
            {
                foreach (var n in WrittenNights())
                    if (Hit(172, NightY(n - 1) - 3, 124, 14)) Pick(n - 1);
            }
            else if (Section != BookSection.Legenda)
                for (var i = 0; i < List.Length; i++)
                    if (Hit(CellAt(i))) Pick(i);
        }

        bool Hit(int x, int y, int w, int h) => Hit(new RectInt(x, y, w, h));
        bool Hit(RectInt r) => Look.Hit(new Rect(origin + (Vector2)r.position * Scale, (Vector2)r.size * Scale));

        // the arrows move the pick: round the grid, or up and down the nights written
        void Step(Vector2Int d)
        {
            if (Section == BookSection.Legenda) return;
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

        // to another spread: the sheet turns over in six stepped frames, the new pages already under it
        async Awaitable Turn(int to)
        {
            if (to == Spread || turning) return;
            turning = true;
            var forward = to > Spread;
            OpenAt(to);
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
            for (var i = 0; i < tabs.Length; i++)
            {
                Look.SetSprite(tabs[i], Piece($"tab_{Ribbons[i]}_{(i == s ? "on" : "off")}"));
                Look.Move(tabs[i].rectTransform, new Vector2(306, 19 + i * 15));
                tabs[i].gameObject.SetActive(i < Sections);
            }
            var gigi = Section == BookSection.Legenda && Mythic == SiGigiBatu.Id;
            var later = Section == BookSection.Legenda ? Myths.Get(Mythic) : null;
            var singer = Section == BookSection.Legenda && Mythic == Senandung.Id;
            var gold = later != null || singer; // a later mythic's page, or hers on the same gold
            Look.SetSprite(page, Piece(gigi ? "legenda_gigi" : gold ? "legenda_myth" : Ribbons[s]));
            var numbers = Section == BookSection.Legenda ? 160 : 162; // above the gold frame
            Reword(pageLeft, new Rect(25, numbers, 0, 0));
            Reword(pageRight, new Rect(275, numbers, 20, 8));
            Look.SetText(pageLeft, (Spread * 2 + 1).ToString());
            Look.SetText(pageRight, (Spread * 2 + 2).ToString());
            var fish = Section is BookSection.Ikan or BookSection.Langka;
            var king = Section == BookSection.Legenda && !gigi && !gold;
            var night = Section == BookSection.Malam;
            fishArt.gameObject.SetActive(fish);
            fishWords.gameObject.SetActive(fish);
            nightArt.gameObject.SetActive(night);
            nightWords.gameObject.SetActive(night);
            legendArt.gameObject.SetActive(king);
            legendWords.gameObject.SetActive(king);
            gigiArt.gameObject.SetActive(gigi);
            gigiWords.gameObject.SetActive(gigi);
            mythArt.gameObject.SetActive(gold);
            mythWords.gameObject.SetActive(gold);
            if (fish) RefreshFish();
            else if (king) RefreshLegend();
            else if (gigi) RefreshGigi();
            else if (later != null) RefreshMyth(later);
            else if (singer) RefreshSenandung();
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

        void RefreshLegend()
        {
            var met = Catches.Met(RajaMuara.Id);
            Look.SetText(heading, "");
            Look.SetText(rightHeading, "");
            Look.SetText(day, Lang.F("Day {0}", met.MetDay));
            Look.SetText(seen, $"{met.SeenAgain}×");
            Look.SetText(arlo, Lang.F("Arlo: {0}", Lang.T(Gave)));
            while (tally.Count < Mathf.Min(met.SeenAgain, Tallies))
                tally.Add(Look.Block("tally", legendArt, new Rect(174 + tally.Count * 3, 142, 1, 9), Look.Ink));
            for (var i = 0; i < tally.Count; i++) tally[i].gameObject.SetActive(i < met.SeenAgain);
            Swim();
        }

        void RefreshGigi()
        {
            Look.SetText(heading, "");
            Look.SetText(rightHeading, "");
            Look.SetText(gigiDay, Lang.F("Day {0}", Catches.Met(SiGigiBatu.Id).MetDay));
            Look.SetText(gigiArlo, Lang.F("Arlo: {0}", Lang.T(SiGigiBatu.Leaving)));
            Swim();
        }

        void RefreshMyth(Myth m)
        {
            Look.SetText(heading, "");
            Look.SetText(rightHeading, "");
            Look.SetSprite(plate, Piece(m.Id + "_plate"));
            Look.SetText(mythName, m.Name);
            Look.SetText(mythEpithet, m.Epithet);
            Look.SetText(mythDay, Lang.F("Day {0}", Catches.Met(m.Id).MetDay));
            Look.SetText(mythWeather, m.Weather);
            Look.SetText(mythRodLabel, "Rod");
            Look.SetText(mythRod, "Father's brass hook");
            Look.SetText(mythTrace, Lang.F("He left this behind: {0}", Lang.T(m.TraceLabel).ToLowerInvariant() + ", " + Lang.T(m.TraceAt).ToLowerInvariant()));
            Look.SetText(mythArlo, Lang.F("Arlo: {0}", Lang.T(m.Leaving)));
            lostList.gameObject.SetActive(false);
            Swim();
        }

        // Senandung Senja's page, on a later mythic's gold: her portrait, the day her song was first heard, how many
        // songs Satria has heard, and the things lost at sea: each named once it has come up, ticked once it is home
        void RefreshSenandung()
        {
            Look.SetText(heading, "");
            Look.SetText(rightHeading, "");
            Look.SetSprite(plate, Piece(Senandung.Id + "_plate"));
            Look.SetText(mythName, Senandung.Name);
            Look.SetText(mythEpithet, Senandung.Epithet);
            Look.SetText(mythDay, Lang.F("Day {0}", Catches.Met(Senandung.Id).MetDay));
            Look.SetText(mythWeather, Senandung.Weather);
            Look.SetText(mythRodLabel, Senandung.Songs);
            Look.SetText(mythRod, $"{Senandung.Heard}×");
            Look.SetText(mythTrace, "");
            Look.SetText(mythArlo, Lang.F("Arlo: {0}", Lang.T(Senandung.Arlo)));
            lostList.gameObject.SetActive(true);
            for (var i = 0; i < lostNames.Length; i++)
            {
                Look.SetText(lostNames[i], i < LostThings.Found ? LostThings.All[i].Name : "?");
                lostChecks[i].gameObject.SetActive(i < LostThings.Returned);
            }
            Swim();
        }

        // Si Gigi Batu's page's moving parts, as the mock: his fin bobs, cut at the water line, the pencil rain slants down
        // over his storm, the foam and the ripples drift, and the glints sweep as on Raja Muara's
        void Gigi()
        {
            var t = Time.time;
            var bob = (int)(t / .7f) % 2;
            var dorsal = Art.Texture("fish/gigi_dorsal");
            var top = FinTop + bob;
            Look.SetSprite(fin, Art.Sprite(dorsal, new RectInt(0, 0, dorsal.width, GigiWater - top)));
            Look.Move(fin.rectTransform, new Vector2(FinX, top));
            Look.SetSprite(gigiNotes, Piece("legenda_gigi_notes_" + bob));
            for (var i = 0; i < rain.Length; i++)
                Look.Move(rain[i].rectTransform, new Vector2(23 + i * 37 % 124, 44 + Mathf.Floor((i * 23 + t * 38) % 55)));
            for (var i = 0; i < foam.Length / 2; i++)
            {
                var o = (Mathf.FloorToInt(t * 3) + i) % 4;
                Look.Move(foam[i].rectTransform, new Vector2(54 + i * 3 - o, GigiWater - 1));
                Look.Move(foam[i + foam.Length / 2].rectTransform, new Vector2(116 + i * 2 + o, GigiWater - 1));
            }
            for (var i = 0; i < gigiRipples.Length; i++)
                Look.Move(gigiRipples[i].rectTransform, new Vector2(24 + i * 21 + Mathf.FloorToInt(t / .6f + i) % 3, GigiWater + 4 + i % 2 * 3));
            Sweep(gigiGlints, t);
        }

        // the Legenda page's moving parts, as the mock: he swims at 4 fps and bobs, the stars twinkle, the ripples drift,
        // and a glint sweeps over the title and then the seal every 3.2 s
        void Legend()
        {
            var t = Time.time;
            int swim = (int)(t * 4) % 4, bob = (int)(t / .7f) % 2;
            var strip = Art.Texture("book/king");
            var w = strip.width / 8;
            Look.SetSprite(king, Art.Sprite(strip, new RectInt((swim + 4 * bob) * w, 0, w, strip.height)));
            Look.Move(king.rectTransform, new Vector2(30, 64 + bob));
            Look.SetSprite(notes, Piece("legenda_notes_" + bob));
            for (var i = 0; i < Stars.Length; i++)
            {
                var on = Mathf.FloorToInt(t / .4f + i * 1.7f) % 4 != 0;
                starDots[i].color = on ? Pencil2 : Pencil;
                starCrosses[i].gameObject.SetActive(on && i % 3 == 0);
            }
            for (var i = 0; i < ripples.Length; i++)
                Look.Move(ripples[i].rectTransform, new Vector2(24 + i * 21 + Mathf.FloorToInt(t / .6f + i) % 3, 105 + i % 2 * 3));
            Sweep(glints, t);
        }

        // a glint sweeps over the title and then the seal every 3.2 s
        static void Sweep(Image[] glints, float t)
        {
            for (var i = 0; i < glints.Length; i++)
            {
                var k = (t + i * 1.6f) % 3.2f / .7f;
                var area = ((RectTransform)glints[i].transform.parent).sizeDelta;
                glints[i].gameObject.SetActive(k <= 1);
                Look.Move(glints[i].rectTransform, new Vector2(-10 + (area.x + 20) * k - area.y / 2, 0));
            }
        }

        // the fish on the sketch card swims at 6 fps and bobs; one not caught is a still pencil sketch
        void Swim()
        {
            if (Section == BookSection.Malam) return;
            if (Section == BookSection.Legenda)
            {
                if (Mythic == SiGigiBatu.Id) Gigi();
                else if (Myths.Get(Mythic) != null || Mythic == Senandung.Id) Sweep(mythGlints, Time.time);
                else Legend();
                return;
            }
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
