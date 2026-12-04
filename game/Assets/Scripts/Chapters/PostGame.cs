using UnityEngine;

namespace Shop
{
    /// <summary>
    /// Bellwood after the ending, entered from the title's "Back to Bellwood": no story, every way open, the day going on
    /// by itself, and the bed resting the courier till whatever time they want, tomorrow's if it is gone today. Father's
    /// radio gives tomorrow's forecast from the almanac, and it is always right.
    /// </summary>
    public sealed class PostGame : Chapter
    {
        static readonly Phase[] Times = { Phase.Morning, Phase.Midday, Phase.Dusk, Phase.Night };

        public PostGame(Main main) : base(main) { }

        public override Phase StartPhase => Phase.Morning;

        public override async Awaitable Start()
        {
            KnowVillage();
            await Go("satria_home", "bed");
            Tip("Bellwood is yours. Press J for your journal.");
        }

        public override string Closed(string id) => null;

        public override async Awaitable Interact(string id)
        {
            if (id == "radio")
            {
                await Forecast();
                return;
            }
            if (id != "bed")
            {
                await Chat(id);
                return;
            }
            var pick = await Choose("Morning", "Midday", "Dusk", "Night", "Not yet");
            if (pick < Times.Length) await Rest(Times[pick]);
        }

        // The coast station crackles in, then reads tomorrow's weather, and the tide when it will be high.
        async Awaitable Forecast()
        {
            Sfx("radio_crackle");
            await Wait(0.5f);
            foreach (var line in Almanac.Forecast(Game.Seed, Game.Day)) await Main.Talk.Say("Radio", "", line);
        }
    }
}
