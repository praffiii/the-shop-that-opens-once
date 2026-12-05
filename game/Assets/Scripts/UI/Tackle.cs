using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Shop
{
    /// <summary>
    /// Arlo's tackle box on the jetty, a card like the bag: a row each for the rod, the bait and the float, every
    /// choice open at once. W / S pick a row, A / D change it, the mouse picks anything; E, Esc or a click outside
    /// closes it. A choice is kept the moment it is made (<see cref="Catches"/>). Only the bait changes the fish.
    /// </summary>
    public sealed class Tackle : MonoBehaviour
    {
        static readonly Vector2 Size = new(330, 162);
        const float RowTop = 30, RowGap = 34, SlotX = 78, Slot = 26, Box = 22;
        const int Rods = 0, Baits = 1, Floats = 2;
        static readonly Vector2 HookAt = new(16, 9); // the small hook's corner in Father's slot
        static readonly string[] RowNames = { "Rod", "Bait", "Float" };
        static readonly string[] BaitIds = Array.ConvertAll((Bait[])Enum.GetValues(typeof(Bait)), b => b.ToString().ToLowerInvariant());
        internal static readonly Dictionary<string, string> Names = new()
        {
            ["bambu"] = "Bamboo", ["kayu"] = "Wood", ["merah"] = "Red", [FishData.FathersRod] = "Father's old rod",
            ["cacing"] = "Worm", ["udang"] = "Shrimp", ["roti"] = "Bread", ["nasi"] = "Rice", ["lumut"] = "Moss", ["ikan"] = "Whole fish",
            ["merahputih"] = "Red and white", ["bulu"] = "Quill", ["labu"] = "Gourd",
        };

        RectTransform panel;
        readonly List<RectTransform>[] slots = { new(), new(), new() };
        readonly Text[] labels = new Text[3], picked = new Text[3];
        int row = Baits;
        bool closed;

        public static Tackle Create(Transform parent)
        {
            var t = Look.Node("Tackle", parent).gameObject.AddComponent<Tackle>();
            t.panel = (RectTransform)Look.Panel("panel", t.transform, new Rect(Vector2.zero, Size)).transform;
            Look.Label("Tackle box", t.panel, new Rect(12, 10, 200, 12));
            for (var r = 0; r < 3; r++)
            {
                var y = RowTop + r * RowGap + 5;
                t.labels[r] = Look.Label(RowNames[r], t.panel, new Rect(12, y, SlotX - 16, 12)); // wide enough for "Pelampung"
                t.picked[r] = Look.Label("", t.panel, new Rect(SlotX + Choices(r).Length * Slot + 6, y, 110, 12));
            }
            Look.Label("W / S for a row, A / D to choose, E or Esc to close", t.panel, new Rect(12, Size.y - 32, Size.x - 24, 24), Look.Soft); // two lines in Indonesian
            t.gameObject.SetActive(false);
            return t;
        }

        public bool Open => gameObject.activeSelf;

        public async Awaitable Show()
        {
            row = Baits;
            Look.Move(panel, (Main.Size - Size) / 2);
            Refresh();
            closed = false;
            gameObject.SetActive(true);
            Sound.Play("page");
            while (!closed) await Main.Frame();
            gameObject.SetActive(false);
        }

        public bool Handle()
        {
            if (!Open) return false;
            if (Controls.Cancel || Controls.Bag) closed = true;
            else if (Controls.Up || Controls.Down)
            {
                row = (row + (Controls.Up ? 2 : 1)) % 3;
                Refresh();
            }
            else if (Controls.Left || Controls.Right)
            {
                var n = Choices(row).Length;
                Choose(row, (Current(row) + (Controls.Left ? n - 1 : 1)) % n);
            }
            else if (Controls.Click && !Look.Hit(panel)) closed = true; // a click outside puts it away
            else if (Controls.Click)
                for (var r = 0; r < 3; r++)
                    for (var i = 0; i < slots[r].Count; i++)
                        if (Look.Hit(slots[r][i]))
                        {
                            row = r;
                            Choose(r, i);
                        }
            return true;
        }

        // the whole fish, the last bait, is offered only while a fish is kept
        static string[] Choices(int r) => r switch { Rods => Catches.Rods, Baits => Catches.Kept != null ? BaitIds : BaitIds[..^1], _ => FishData.Floats };

        static int Current(int r) => r switch
        {
            Rods => Array.IndexOf(Catches.Rods, Catches.Rod),
            Baits => (int)Catches.Bait,
            _ => Array.IndexOf(FishData.Floats, Catches.Float),
        };

        void Choose(int r, int i)
        {
            if (r == Rods) Catches.Rod = Catches.Rods[i];
            else if (r == Baits) Catches.Bait = (Bait)i;
            else Catches.Float = FishData.Floats[i];
            Sound.Play("pop");
            Refresh();
        }

        // Father's rod, once it carries the brass hook
        static bool Hooked(int r, string id) => r == Rods && id == FishData.FathersRod && Catches.HookDay > 0;

        static Sprite Icon(int r, string id) =>
            Art.Sprite(Art.Texture(r switch { Rods => "fish/tackle_rod_" + id, Baits => "fish/tackle_" + id, _ => "fish/float_" + id }));

        void Refresh()
        {
            for (var r = 0; r < 3; r++)
            {
                foreach (var s in slots[r]) Destroy(s.gameObject);
                slots[r].Clear();
                var choices = Choices(r);
                var current = Current(r);
                for (var i = 0; i < choices.Length; i++)
                {
                    var slot = (RectTransform)Look.Panel(i == current ? "choice" : "slot", panel, new Rect(SlotX + i * Slot, RowTop + r * RowGap, Box, Box)).transform;
                    var art = Look.Picture("art", slot, Icon(r, choices[i]), r == Floats ? 2 : 1);
                    Look.Move(art.rectTransform, (new Vector2(Box, Box) - art.rectTransform.sizeDelta) / 2);
                    if (Hooked(r, choices[i])) // Father's brass hook tied on, hanging off the rod's tip as mock A draws it
                        Look.Move(Look.Picture("hook", slot, Art.Sprite(Art.Texture("fish/hook_small"))).rectTransform, HookAt);
                    slots[r].Add(slot);
                }
                labels[r].color = r == row ? Look.Ink : Look.Soft;
                var x = SlotX + choices.Length * Slot + 6; // after the row's last slot, as wide as the card leaves
                Look.Place(picked[r].rectTransform, new Rect(x, RowTop + r * RowGap + 5, Size.x - 12 - x, 12));
                Look.SetText(picked[r], Hooked(r, choices[current]) ? SiGigiBatu.HookedRod : Names[choices[current]]);
                picked[r].color = labels[r].color;
            }
        }
    }
}
