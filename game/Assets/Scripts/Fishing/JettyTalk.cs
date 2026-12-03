using System.Collections.Generic;

namespace Shop
{
    /// <summary>
    /// What Arlo says at the jetty while Satria fishes, in English (shown through <see cref="Lang"/>). Each night has
    /// its own lines about the night's story and its keepsake's owner, told as harbour gossip; he takes turns between
    /// those and a word on the catch or the hour. A ★ fish that gets away always gets a joke, never blame.
    /// </summary>
    public static class JettyTalk
    {
        static readonly Dictionary<int, string[]> Nights = new()
        {
            [1] = new[]
            {
                "First night back, and you came to the water. Your father would grin.",
                "Helen's brewing tea for a train again. Some folk fish, some folk wait.",
                "Patience is the whole trade. Helen would make a fine fisher.",
                "Your father fixed my reel once with a hairpin. It held for ten years.",
                "The tide doesn't keep a watch. It still comes back on time.",
                "The platform's quiet tonight. Even the gulls keep their voices down.",
            },
            [2] = new[]
            {
                "Little Pip asked me if fish hear thunder. I said they sleep through it.",
                "Mia sold me carrots for bait. The fish weren't impressed.",
                "Your mother sewed my net bag. Not a stitch has let go.",
                "Clouds to the south. Pip will be hiding under the counter tonight.",
                "The chamomile's blooming up in the garden. Smells like an old summer.",
                "A soft hand on the line. Same as sewing, your mother used to say.",
            },
            [3] = new[]
            {
                "Theo used to sail with us. Now he only photographs the boats.",
                "Your father filmed this very jetty. I'm in it somewhere, younger and thinner.",
                "Light's good tonight. Daniel would have had his camera out.",
                "Theo keeps that studio shut. Grief does that, like a stuck hatch.",
                "The mint on the bluff is flowering. The bees know before we do.",
                "Some things want developing slowly. Fish, film, people.",
            },
            [4] = new[]
            {
                "Rain like this, the fish get hungry.",
                "Sam counts the archive boxes twice a day. I count my hooks once.",
                "Dry paper and wet weather. Poor Sam.",
                "Those city men walked the jetty today, measuring. I let them trip on a rope.",
                "Every family in Bellwood has a name in some old book. Mine's in Sam's.",
                "Drizzle keeps the tourists away. Suits me.",
            },
            [5] = new[]
            {
                "A moon this big, the deep ones like to rise.",
                "Leo used to race the tide along this beach. Won, too.",
                "Some messages come late. The sea forgives that more than people do.",
                "Damar resin, is it? Your father sealed my boat with that.",
                "The hill wind's coming down tonight. Hold on to your cap.",
                "A big tide under a full moon. Even the crabs are out walking.",
            },
            [6] = new[]
            {
                "Marlow talks in riddles. Fish talk in bubbles. Same thing.",
                "Old Marcus ran the station when I was a boy. Strict whistle, kind eyes.",
                "Some debts you pay in coin. Some you pay by staying.",
                "Let go of the line when it's time. Holding on just cuts your hands.",
                "Your parents never once asked for thanks. Drove the whole village mad.",
                "Quiet sea tonight. Good for thinking, bad for fish.",
            },
            [7] = new[]
            {
                "Valdo's paper says Day Eight. The sea doesn't read.",
                "Whatever you choose, the jetty will still be here. Probably.",
                "You've gone quiet, like your father before a big decision.",
                "A house is just boards till someone sits in it.",
                "Your mother's music box. I heard it through the window once, years back.",
                "Stay or go, you'll always have a spot on this jetty.",
            },
            [Game.PostGame] = new[]
            {
                "No more deadlines. Just tides.",
                "Your father would have liked this. The two of us, the sea, nothing to fix.",
                "Pip wants to learn to fish. I said bring Mochi, he's lucky.",
                "Fill that journal of yours. Every fish, every night.",
                "The sea's the same as when you were small. You're not.",
                "The village feels lighter since you stayed.",
            },
        };

        static readonly string[] Caught =
        {
            "Nice one. Let it swim off and tell its friends.",
            "There, see? The sea pays in its own coin.",
            "Good hands. Your father's hands.",
            "Into the journal with that one.",
        };

        static readonly Dictionary<Phase, string> Waiting = new()
        {
            [Phase.Morning] = "Morning fish are shy. Let them finish breakfast.",
            [Phase.Midday] = "Too bright for the clever ones. They're under the jetty, laughing.",
            [Phase.Dusk] = "Dusk is the hungry hour. Any minute now.",
            [Phase.Night] = "Night fishing is mostly listening. Hear that?",
        };

        static readonly string[] Lost =
        {
            "Ha! That one's telling the story tonight, not you.",
            "Snapped clean. He'll wear your hook like a medal.",
            "I lost one bigger than my boat once. Still haven't forgiven it.",
            "The sea keeps the best ones for later. Rude, but fair.",
        };

        /// <summary>
        /// Arlo's <paramref name="n"/>th line in a fishing session: a joke when a ★ fish got away; otherwise the
        /// night's own lines in turn with a word on the catch, or on the hour after a long wait.
        /// </summary>
        public static string Line(int chapter, Phase phase, JettyMoment moment, int n)
        {
            if (moment == JettyMoment.LostRare) return Lost[n % Lost.Length];
            if (n % 2 == 1) return moment == JettyMoment.Caught ? Caught[n / 2 % Caught.Length] : Waiting[phase];
            var night = Nights.GetValueOrDefault(chapter, Nights[Game.PostGame]);
            return night[n / 2 % night.Length];
        }
    }
}
