using UnityEngine;

namespace Shop
{
    /// <summary>
    /// Bellwood after the ending, entered from the title's "Back to Bellwood": no story, every way open, the day going on
    /// by itself, and the bed, or the bench on Arlo's jetty, resting the courier till whatever time they want, tomorrow's
    /// if it is gone today. Father's radio gives tomorrow's forecast from the almanac, and it is always right.
    /// </summary>
    public sealed class PostGame : Chapter
    {
        static readonly Phase[] Times = { Phase.Morning, Phase.Midday, Phase.Dusk, Phase.Night };

        public PostGame(Main main) : base(main) { }

        public override Phase StartPhase => Phase.Morning;

        public override async Awaitable Start()
        {
            KnowVillage();
            RajaMuara.KeepHook(); // a new game empties the bag; the hook comes back with Bellwood
            LostThings.KeepCarried(); // and so does a lost thing not yet home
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
            if (id == "photo")
            {
                // Father's brass hook hangs under it once Raja Muara has given it back
                await ShowText(Catches.Met(RajaMuara.Id) != null
                    ? "The family photo, and under it, on a nail, Father's brass hook. Home at last."
                    : "The family photo over the sofa. Father squinting at the sun, Mother laughing at him for it.");
                return;
            }
            if (LostThings.Carried is { } thing && id == thing.Owner)
            {
                await BringHome(thing);
                return;
            }
            if (id is not ("bed" or "bench"))
            {
                await Chat(id);
                return;
            }
            var pick = await Choose("Morning", "Midday", "Dusk", "Night", "Not yet");
            if (pick >= Times.Length) return;
            if (id == "bench") Sit(Main.Place.Find("bench").Position);
            await Rest(Times[pick]);
        }

        // A thing the sea took, home with its owner: Satria gives it over, they hold it and say a few words, and Senandung
        // Senja's page ticks it off.
        async Awaitable BringHome(LostThings.Thing thing)
        {
            await GiveKeepsake(thing.Owner, thing.Id);
            LostThings.Return(); // home, even if the game quits in the words
            var (label, owner) = (Main.Place.Find(thing.Owner).Label, Actor(thing.Owner));
            foreach (var line in thing.Thanks) await Main.Talk.Say(label, thing.Owner, line, "smile", owner);
            owner.Held = null;
            owner.Pose = "idle";
        }

        // Satria sits on the bench's near end, facing the sea, and wakes there.
        void Sit(Vector2 bench)
        {
            var courier = Actor("courier");
            (courier.Feet, courier.Seat, courier.Pose, courier.Facing) = (bench, 6, "sit", 1);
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
