namespace Shop
{
    /// <summary>
    /// Raja Muara's part of the post-game, as rules of the fishing journal (<see cref="Catches"/>) and the world: whether
    /// Arlo tells a memory of Daniel now. He tells five, one a day, while Satria fishes awake beside him.
    /// </summary>
    public static class RajaMuara
    {
        public const int MemoryCount = 5;
        /// <summary>Where in a memory Arlo hands something over and its card shows.</summary>
        public const string Gift = "*";
        /// <summary>Arlo's five memories of Daniel, in the order he tells them; the fifth gives Father's rod at <see cref="Gift"/>.</summary>
        public static readonly string[][] Memories =
        {
            new[] // The brass hook
            {
                "I watched your father make his own hook from a broken radio hinge. Bent it over a flat stone.",
                "Then he filed the barb till his sleeves shone with yellow brass dust.",
                "He scratched a D on the shank with my net needle. \"So the fish knows who it's borrowing from.\"",
                "I told him fish can't read. He just shrugged and tied it straight onto his line.",
            },
            new[] // The boat radio
            {
                "One dusk I found your father's boots sticking out from under my boat's middle bench.",
                "He'd bolted a little tin radio under the seat, wrapped in oilcloth against the spray.",
                "The dial glowed amber in the dark hull, crackling out tomorrow's squall before the wind turned.",
                "Wouldn't take a fish for it. Just borrowed my knife to strip the wire and walked off with it.",
            },
            new[] // The night you were born
            {
                "The night you were born, your father sat right where you are now. Still in his house slippers.",
                "His hands shook so bad he couldn't tie a hook. I had to knot his line for him.",
                "When word came down the cliff steps, he dropped the rod right here and ran without his coat.",
                "I reeled it in after. A tiny silver mullet on the end, no bigger than your float.",
                "I dropped it back in for you. Watch your float. Could be its grandson.",
            },
            new[] // The keeper of the estuary
            {
                "One clear night, your father turned his lantern out right here. Stars sat flat on the black water.",
                "Then a slow wake rolled out of the estuary mouth, wide as my boat, with no wind at all.",
                "He swore an old fish guarded the estuary. Said clouds keep it down. Only rises on a clear night.",
                "I called it driftwood. Daniel didn't argue. Just watched the dark water go flat again.",
            },
            new[] // Father's rod
            {
                "One clear night, twenty years back, that fish took your father's brass hook right off this jetty.",
                "Both of us braced on his rod till the planks groaned. Then the line cracked like a dry branch.",
                "Daniel sat back laughing. \"Let him keep it. He can hand it back to my boy one day.\"",
                "He never fished with it again. Hung it in my boat store, for when you were grown. Here.",
                Gift,
                "Bring it on a clear night, when I'm here. Took two of us last time. I'm not missing it.",
            },
        };
        /// <summary>The card Father's rod comes with, as the catch card shows a fish.</summary>
        public static readonly (string Title, string Line, string Footer) RodCard = ("Father's old rod", "Dark teak, brass rings, a D on its grip.", "Into Arlo's tackle box");

        /// <summary>Arlo tells the next memory: in the post-game, with him here and Satria awake, once a day, till all are told.</summary>
        public static bool MemoryDue(bool arloHere, bool dozing) =>
            Game.Chapter == Game.PostGame && arloHere && !dozing && Catches.Told < MemoryCount && Catches.ToldDay != Game.Day;
    }
}
