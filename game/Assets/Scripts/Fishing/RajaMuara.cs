namespace Shop
{
    /// <summary>
    /// Raja Muara's part of the post-game, as rules of the fishing journal (<see cref="Catches"/>) and the world: whether
    /// Arlo tells a memory of Daniel now (five, one a day, while Satria fishes awake beside him), and whether Raja Muara,
    /// the old guardian of the estuary, is the next bite.
    /// </summary>
    public static class RajaMuara
    {
        /// <summary>His id among the mythics met (<see cref="Catches.Met"/>).</summary>
        public const string Id = "raja_muara";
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

        /// <summary>Arlo's subtitles through the encounter: the held breath, the pull, the gaze, the hook given back, and an escape.</summary>
        public const string Hush = "Hush. The sea just went dead still. Both hands on the rod.",
            Haul = "Don't let up! Brace your boots and pull with me!",
            Gaze = "Easy now. Look at his eye. He knows whose son you are.",
            Kept = "The D's still on the shank. Kept his word, that old fish.",
            Laugh = "Ha! He beat your father too. He'll be back another clear night.";

        /// <summary>Arlo, as Raja Muara passes under the jetty once he is met; and how long the pass takes.</summary>
        public const string Hello = "Look, there he goes again. Come to say hello.";
        public const float PassSeconds = 14;

        /// <summary>The night allows his pass: the post-game, night, a clear sky, and him met.</summary>
        public static bool CanPass =>
            Game.Chapter == Game.PostGame && Game.Phase == Phase.Night && Clear(Sky.Now) && Catches.Met(Id) != null;

        /// <summary>He passes under the jetty this session: on such a night, one session in three. The die is cast only
        /// when the night allows it, so other sessions keep their dice.</summary>
        public static bool Passes(System.Random rng) => CanPass && rng.Next(3) == 0;

        /// <summary>The card Father's brass hook comes with.</summary>
        public static readonly (string Title, string Line, string Footer) HookCard = ("Father's brass hook", "Worn smooth. A D scratched on its shank.", "Into the bag · a gold page in the journal");

        /// <summary>Father's brass hook in the bag, and the photo its shank opens.</summary>
        public const string Hook = "hook", PhotoCard = "hook_photo", Caption = "Daniel & Arlo, the jetty";

        /// <summary>Once he is met the hook is in the bag: given back at the meeting, and put back whenever the post-game begins.</summary>
        public static void KeepHook()
        {
            if (Catches.Met(Id) != null && !Game.Bag.Contains(Hook)) Game.Bag.Add(Hook);
        }

        /// <summary>
        /// Raja Muara is the next bite: in the post-game, at night under a clear sky, on Father's rod (given before today),
        /// with Arlo here and Satria awake, till he is met, and not again the night he got away.
        /// </summary>
        public static bool Rises(bool arloHere, bool dozing) =>
            Game.Chapter == Game.PostGame && Game.Phase == Phase.Night && Clear(Sky.Now) && arloHere && !dozing
            && Catches.Rod == FishData.FathersRod && Catches.RodDay != Game.Day
            && Catches.Met(Id) == null && Catches.EscapedDay != Game.Day;

        /// <summary>The sky the player sees has no cloud, rain or fog in it, not even tomorrow's rolling in.</summary>
        public static bool Clear(WeatherMix sky) => sky.Overcast < .001f && sky.Rain < .001f && sky.Fog < .001f;

        /// <summary>Arlo tells the next memory: in the post-game, with him here and Satria awake, once a day, till all are told.</summary>
        public static bool MemoryDue(bool arloHere, bool dozing) =>
            Game.Chapter == Game.PostGame && arloHere && !dozing && Catches.Told < MemoryCount && Catches.ToldDay != Game.Day;
    }
}
