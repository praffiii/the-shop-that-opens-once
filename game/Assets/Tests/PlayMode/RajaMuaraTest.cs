using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Shop.Tests
{
    /// <summary>
    /// Raja Muara's part of the post-game: Arlo tells five memories of Daniel in the fishing view, one a day while Satria
    /// fishes awake beside him, and the fifth gives Satria Father's old rod.
    /// </summary>
    public sealed class RajaMuaraTest
    {
        [Test]
        public void AMemoryIsDueOncePerDayWithArloAwake() => Saved(() =>
        {
            Game.StartChapter(Game.PostGame, Phase.Dusk);
            Assert.IsTrue(RajaMuara.MemoryDue(true, false));
            Assert.IsFalse(RajaMuara.MemoryDue(false, false), "not without Arlo");
            Assert.IsFalse(RajaMuara.MemoryDue(true, true), "not while Satria dozes");
            Catches.Tell(Game.Day);
            Assert.IsFalse(RajaMuara.MemoryDue(true, false), "one a day");
            Game.Day++;
            Assert.IsTrue(RajaMuara.MemoryDue(true, false), "the next day, the next memory");
            for (var i = 1; i < RajaMuara.MemoryCount; i++) Catches.Tell(Game.Day - 1);
            Assert.AreEqual(5, Catches.Told);
            Assert.IsFalse(RajaMuara.MemoryDue(true, false), "five, then no more");
            Catches.Raw = null;
            Game.StartChapter(7, Phase.Dusk);
            Assert.IsFalse(RajaMuara.MemoryDue(true, false), "only in the post-game");
        });

        [Test]
        public void HePassesOnlyOnceMetOnAClearNight() => Saved(() =>
        {
            var sky = Sky.Now;
            try
            {
                void Ready()
                {
                    Catches.Raw = null;
                    Game.StartChapter(Game.PostGame, Phase.Night);
                    Catches.Meet(RajaMuara.Id, Game.Day - 1);
                    Sky.Show(default, Vector2.zero);
                }
                void Breaks(string what, Action change)
                {
                    Ready();
                    change();
                    Assert.IsFalse(RajaMuara.Passes(new Dice(0)), what);
                }
                Ready();
                Assert.IsTrue(RajaMuara.Passes(new Dice(0)), "every condition holds and the die says so");
                Breaks("only in the post-game", () => Game.StartChapter(7, Phase.Night));
                Breaks("only at night", () => Game.Phase = Phase.Dusk);
                Breaks("only under a clear sky", () => Sky.Show(new WeatherMix(1, 0, 0, 0), Vector2.zero));
                Breaks("only once he is met", () => Catches.Raw = null);
                Ready();
                Assert.IsFalse(RajaMuara.Passes(new Dice(1)), "two sessions in three he stays away");
            }
            finally { Sky.Show(sky, Vector2.zero); }
        });

        // a die that always rolls this
        sealed class Dice : System.Random
        {
            readonly int n;
            public Dice(int n) => this.n = n;
            public override int Next(int max) => n;
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator HePassesUnderTheJettyAndIsSeenAgain() => ClearNight(async main =>
        {
            Catches.Meet(RajaMuara.Id, Game.Day - 1);
            FishingView.Seed = SeedThatRolls(true);
            await FishingTest.Open(main);
            await FishingTest.Until(() => main.Fishing.Friend != null, "him passing");
            Assert.AreEqual(FishingView.Beat.Waiting, main.Fishing.State, "while Satria waits");
            Assert.AreEqual(1, Catches.Met(RajaMuara.Id).SeenAgain, "seen again, once");
            Assert.AreEqual(RajaMuara.Hello, main.Fishing.Line, "Arlo greets him");
            var start = Time.time;
            await FishingTest.Until(() => main.Fishing.Friend == null, "him gone by");
            Assert.AreEqual(RajaMuara.PassSeconds, Time.time - start, .5f, "a slow pass");
            for (var end = Time.time + 5; Time.time < end; await Awaitable.NextFrameAsync())
                Assert.IsNull(main.Fishing.Friend, "once a session");
            Assert.AreEqual(1, Catches.Met(RajaMuara.Id).SeenAgain);
        });

        [UnityTest, Timeout(180000)]
        public IEnumerator NoPassOnAnotherRoll() => ClearNight(async main =>
        {
            Catches.Meet(RajaMuara.Id, Game.Day - 1);
            FishingView.Seed = SeedThatRolls(false);
            await FishingTest.Open(main);
            await FishingTest.Until(() =>
            {
                Assert.IsNull(main.Fishing.Friend, "he stays away this session");
                return main.Fishing.State == FishingView.Beat.Bite;
            }, "the bite");
            Assert.AreEqual(0, Catches.Met(RajaMuara.Id).SeenAgain);
        });

        // a seed whose first roll in a session does, or does not, bring him by
        static int SeedThatRolls(bool pass)
        {
            for (var seed = 1; ; seed++)
                if (new System.Random(seed).Next(3) == 0 == pass) return seed;
        }

        [Test]
        public void HeRisesOnlyWhenEveryConditionHolds() => Saved(() =>
        {
            var sky = Sky.Now;
            try
            {
                void Ready()
                {
                    Catches.Raw = null;
                    Game.StartChapter(Game.PostGame, Phase.Night);
                    Catches.GiveRod(Game.Day - 1);
                    Sky.Show(default, Vector2.zero);
                }
                void Breaks(string what, Action change, bool arlo = true, bool dozing = false)
                {
                    Ready();
                    change();
                    Assert.IsFalse(RajaMuara.Rises(arlo, dozing), what);
                }
                Ready();
                Assert.IsTrue(RajaMuara.Rises(true, false), "every condition holds");
                Breaks("only in the post-game", () => Game.StartChapter(7, Phase.Night));
                Breaks("only at night", () => Game.Phase = Phase.Dusk);
                Breaks("only on Father's rod", () => Catches.Rod = "bambu");
                Breaks("not the day the rod is given", () => Catches.GiveRod(Game.Day));
                Breaks("only under a clear sky", () => Sky.Show(new WeatherMix(1, 0, 0, 0), Vector2.zero));
                Breaks("only with Arlo", () => { }, arlo: false);
                Breaks("only with Satria awake", () => { }, dozing: true);
                Breaks("only till he is met", () => Catches.Meet(RajaMuara.Id, Game.Day - 1));
                Breaks("not again the night he got away", () => Catches.Escape(Game.Day));
                Ready();
                Catches.Escape(Game.Day - 1);
                Assert.IsTrue(RajaMuara.Rises(true, false), "another clear night, he rises again");
            }
            finally { Sky.Show(sky, Vector2.zero); }
        });

        [Test]
        public void HisArtAndArlosHaulAreExported()
        {
            Assert.IsTrue(Art.HasJson("fish/raja_muara"), "his frames' size and where the hook sits");
            var strip = Art.Texture("fish/raja_muara");
            Assert.IsNotNull(strip);
            Assert.AreEqual(0, strip.width % 24, "24 frames in a row");
            Assert.Greater(strip.width / 24, strip.height, "each longer than he is tall");
            Assert.IsNotNull(Art.Texture("fish/hook"));
            Assert.IsNotNull(Art.Texture("fish/hook_small"));
            var arlo = Ant.Create("arlo", null);
            try { Assert.IsTrue(arlo.Has("haul"), "Arlo hauls on the rod with Satria"); }
            finally { UnityEngine.Object.DestroyImmediate(arlo.gameObject); }
            Assert.IsNotNull(Resources.Load<AudioClip>("Art/sound/rumble"));
            Assert.IsNotNull(Resources.Load<AudioClip>("Art/sound/dive"));
        }

        [Test]
        public void StillHoldsTheSea()
        {
            var (scene, shot, night) = (new FishingScene(), new Shot(), FishLight.Now(Phase.Night, 0, default, 4));
            shot.Clear();
            Color32[] Draw(float dt)
            {
                scene.Draw(shot, night, "bambu", "merahputih", dt);
                return scene.Texture.GetPixels32();
            }
            Draw(.5f);
            shot.Still = true;
            var held = Draw(.5f);
            CollectionAssert.AreEqual(held, Draw(.5f), "the held breath: nothing on the sea moves");
            shot.Still = false;
            CollectionAssert.AreNotEqual(held, Draw(.5f), "and then it moves again");
        }

        [Test]
        public void HeIsTheSeasColourUnderTheWater()
        {
            var (scene, shot, night) = (new FishingScene(), new Shot(), FishLight.Now(Phase.Night, 0, default, 4));
            shot.Clear();
            scene.Draw(shot, night, "ayah", "merahputih", 0);
            var without = scene.Texture.GetPixels32();
            (shot.King, shot.KingHook) = (new Vector2Int(0, 114), true); // risen to gaze, as the mock's frame
            scene.Draw(shot, night, "ayah", "merahputih", 0);
            var with = scene.Texture.GetPixels32();
            float above = 0, below = 0;
            int nAbove = 0, nBelow = 0;
            for (var i = 0; i < with.Length; i++)
            {
                var (w, o) = (with[i], without[i]);
                if (Mathf.Abs(w.r - o.r) + Mathf.Abs(w.g - o.g) + Mathf.Abs(w.b - o.b) < 30) continue; // his pixels, not the faint glow round him
                var row = i / FishingScene.W; // the scene is drawn top row first
                if (row < 133) (above, nAbove) = (above + with[i].g - with[i].b, nAbove + 1);
                else if (row > 135) (below, nBelow) = (below + with[i].g - with[i].b, nBelow + 1);
            }
            Assert.Greater(nAbove, 200, "his back and head above the water");
            Assert.Greater(nBelow, 200, "the rest of him under it");
            Assert.Greater(above / nAbove, 10, "green above the water, his own colours (the night sky round him is near -65)");
            Assert.Less(below / nBelow, above / nAbove - 30, "under it, the sea's own blue");
        }

        [Test]
        public void AClearNightIsTheSkySeen()
        {
            Assert.IsTrue(RajaMuara.Clear(default));
            Assert.IsFalse(RajaMuara.Clear(new WeatherMix(0, 0, 0, .2f)), "fog still on the water");
            Assert.IsFalse(RajaMuara.Clear(new WeatherMix(.1f, 0, 0, 0)), "tomorrow's cloud rolling in");
            Assert.IsFalse(RajaMuara.Clear(new WeatherMix(1, 1, 0, 0)), "rain");
        }

        [Test]
        public void EveryMemoryLineHasItsIndonesian()
        {
            var language = Lang.Current;
            try
            {
                Lang.Current = 1;
                Lang.Missing.Clear();
                foreach (var line in Lines) Lang.T(line);
                foreach (var (title, line2, footer) in new[] { RajaMuara.RodCard, RajaMuara.HookCard })
                {
                    Lang.T(title);
                    Lang.T(line2);
                    Lang.T(footer);
                }
                foreach (var line in new[] { RajaMuara.Hush, RajaMuara.Haul, RajaMuara.Gaze, RajaMuara.Kept, RajaMuara.Laugh, RajaMuara.Hello }) Lang.T(line);
                CollectionAssert.IsEmpty(Lang.Missing);
                Assert.AreEqual(RajaMuara.MemoryCount, RajaMuara.Memories.Length);
                Assert.AreEqual(1, RajaMuara.Memories.SelectMany(m => m).Count(l => l == RajaMuara.Gift), "one gift, in the fifth");
                CollectionAssert.Contains(RajaMuara.Memories[4], RajaMuara.Gift);
            }
            finally { Lang.Current = language; }
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator EveryMemoryLineFitsTheTalkBox() => FishingTest.Run(async main =>
        {
            var language = Lang.Current;
            try
            {
                await main.Talk.Say("Arlo", "arlo", "Hm."); // Main.Auto: each Say returns after a frame
                var twoLines = main.Talk.BoxRect.height; // the box's least height holds two lines
                foreach (var lang in new[] { 0, 1 })
                {
                    Lang.Current = lang;
                    foreach (var line in Lines)
                    {
                        await main.Talk.Say("Arlo", "arlo", line);
                        Assert.AreEqual(twoLines, main.Talk.BoxRect.height, $"{Lang.Names[lang]}: \"{Lang.T(line)}\" needs a third line");
                    }
                }
                main.Talk.Close();
            }
            finally { Lang.Current = language; }
        });

        [UnityTest, Timeout(180000)]
        public IEnumerator TheDaysFirstCastTellsAMemoryAndNothingBites() => FishingTest.Run(async main =>
        {
            Main.Auto = false; // the talk box waits for Space
            var said = new List<string>();
            main.Talk.Said += said.Add;
            try
            {
                await FishingTest.Open(main);
                await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Telling && main.Talk.Open, "Arlo telling");
                Clock.Speed = 1;
                var clock = Clock.Seconds;
                for (var i = 0; i < 60; i++) await Awaitable.NextFrameAsync();
                Assert.AreEqual(clock, Clock.Seconds, "the clock stops while he talks");
                Clock.Speed = 0; // still again, so the rest of the test crosses no phase
                Assert.IsNull(main.Fishing.Biting, "no fish comes while he talks");
                Assert.AreEqual(FishingView.Beat.Telling, main.Fishing.State);
                await FishingTest.Press(Key.Escape);
                Assert.IsTrue(main.Fishing.Open && main.Fishing.State == FishingView.Beat.Telling, "Esc waits for the memory's end");
                await Through(main);
                CollectionAssert.AreEqual(RajaMuara.Memories[0], said);
                Assert.AreEqual(1, Catches.Told);
                Assert.AreEqual(Game.Day, Catches.ToldDay);
                Assert.IsFalse(main.Talk.Open);
                await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Waiting, "the wait after it");
            }
            finally { main.Talk.Said -= said.Add; }
        }, memory: true);

        [UnityTest, Timeout(120000)]
        public IEnumerator ASecondCastTheSameDayTellsNothing() => FishingTest.Run(async main =>
        {
            FishingView.NextBite = "belanak";
            await FishingTest.Open(main); // Main.Auto: the memory goes by a line a frame
            await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Bite, "a bite after the memory");
            Assert.AreEqual(1, Catches.Told);
            await FishingTest.Press(Key.Space);
            await FishingTest.Reel(main);
            await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Ready, "ready again");
            await FishingTest.Press(Key.Space);
            var told = false;
            await FishingTest.Until(() => (told |= main.Fishing.State == FishingView.Beat.Telling) || main.Fishing.State == FishingView.Beat.Waiting, "the second wait");
            Assert.IsFalse(told, "one memory a day");
            Assert.AreEqual(1, Catches.Told);
        }, memory: true);

        [UnityTest, Timeout(120000)]
        public IEnumerator AMemoryLeftUnfinishedIsToldAgain() => FishingTest.Run(async main =>
        {
            Main.Auto = false;
            await FishingTest.Open(main);
            await FishingTest.Until(() => main.Talk.Open, "Arlo telling");
            Catches.Reload();
            Assert.AreEqual(0, Catches.Told, "nothing is kept till its last line, so a game quit here retells it whole");
        }, memory: true);

        // four told on an earlier day, so today's is the fifth
        static void FourTold()
        {
            for (var i = 0; i < 4; i++) Catches.Tell(Game.Day - 1);
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator TheRodCardWaitsForItsOwnPress() => FishingTest.Run(async main =>
        {
            Main.Auto = false;
            FourTold();
            await FishingTest.Open(main);
            await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Telling, "Arlo telling");
            await Through(main);
            Assert.AreEqual("Father's old rod", main.Fishing.Gift);
            Assert.IsFalse(main.Talk.Open, "the talk box makes way for the card");
            for (var i = 0; i < 30; i++) await Awaitable.NextFrameAsync();
            Assert.IsNotNull(main.Fishing.Gift, "the card stays till it is pressed");
            Assert.AreEqual("ayah", Catches.Rod, "and the rod is his, chosen at once");
            await FishingTest.Press(Key.Space);
            await FishingTest.Until(() => main.Fishing.Gift == null && main.Talk.Open, "Arlo's last line");
            await Through(main);
            Assert.AreEqual(5, Catches.Told);
            Assert.AreEqual(Game.Day, Catches.RodDay);
        }, memory: true);

        [UnityTest, Timeout(120000)]
        public IEnumerator SatriaCarriesFathersRodOff() => FishingTest.Run(async main =>
        {
            FourTold();
            await FishingTest.Open(main); // Main.Auto: the memory and its card go by
            await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Waiting, "the wait after the fifth memory");
            var courier = main.Place.Player;
            await FishingTest.Press(Key.Escape);
            // the sprite is cached, so the same rod at the same angle is the same object; it is set as the wave goes back
            await FishingTest.Until(() => courier.Held == WorldRod.Sprite("ayah", -2.5f, courier.Facing), "Father's rod on his shoulder as he leaves");
        }, memory: true);

        [UnityTest, Timeout(120000)]
        public IEnumerator AnOwnedRodIsNotGivenTwice() => FishingTest.Run(async main =>
        {
            FourTold();
            Catches.GiveRod(Game.Day - 1); // the game quit after the card, before the memory's last line
            var gifts = 0;
            await FishingTest.Open(main);
            while (main.Fishing.State is not FishingView.Beat.Waiting)
            {
                if (main.Fishing.Gift != null) gifts++;
                await Awaitable.NextFrameAsync();
            }
            Assert.AreEqual(0, gifts);
            Assert.AreEqual(Game.Day - 1, Catches.RodDay, "kept from the day it was given");
            Assert.AreEqual(5, Catches.Told);
        }, memory: true);

        [UnityTest, Timeout(120000)]
        public IEnumerator AClearNightRaisesHimAfterAHeldBreath() => ClearNight(async main =>
        {
            await FishingTest.Open(main);
            await FishingTest.Until(() => main.Fishing.Breath, "the held breath");
            Assert.AreEqual(FishingView.Beat.Waiting, main.Fishing.State);
            Assert.IsTrue(Sound.Hush, "the music hushed");
            Assert.AreEqual(RajaMuara.Hush, main.Fishing.Line, "Arlo whispers");
            await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Bite, "his bite");
            Assert.IsTrue(main.Fishing.King, "the bite is him");
            Assert.IsFalse(main.Fishing.Breath, "the sea moves again");
            await FishingTest.Press(Key.Space);
            await FishingTest.Until(() => main.Fishing.Bar != null, "the bar");
            Assert.AreEqual(ReelKind.Mythic, main.Fishing.Bar.Kind);
        });

        [UnityTest, Timeout(180000)]
        public IEnumerator AFullMeterGivesFathersHookBack() => ClearNight(async main =>
        {
            await FishingTest.Open(main);
            await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Bite, "his bite");
            await FishingTest.Press(Key.Space);
            await FishingTest.Reel(main);
            Assert.AreEqual(FishingView.Beat.Rising, main.Fishing.State, "reeled in, he rises");
            await FishingTest.Until(() => main.Fishing.Gift != null, "the hook's card");
            Assert.AreEqual("Father's brass hook", main.Fishing.Gift);
            Assert.AreEqual(Game.Day, Catches.Met(RajaMuara.Id)?.MetDay, "met tonight");
            Assert.IsNull(Catches.Get(RajaMuara.Id), "never a catch");
            CollectionAssert.Contains(Game.Bag, RajaMuara.Hook, "the hook in the bag");
            await FishingTest.Press(Key.Space);
            await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Ready, "ready again");
            Assert.IsFalse(Sound.Hush, "the music back after the card");
            await FishingTest.Press(Key.Space); // another cast tonight: the hook is fitted next time, not now
            var fitted = false;
            await FishingTest.Until(() => (fitted |= main.Fishing.Gift == SiGigiBatu.FitCard.Title) || main.Fishing.State == FishingView.Beat.Waiting, "the next wait");
            Assert.IsFalse(fitted, "no fitting card the night he gives it back");
            Assert.AreEqual(0, Catches.HookDay, "fitted next session, not tonight");
        });

        [UnityTest, Timeout(180000)]
        public IEnumerator TheHookIsPutBackWhenThePostGameBegins() => FishingTest.Run(async main =>
        {
            Catches.Meet(RajaMuara.Id, Game.Day);
            Game.NewGame();
            CollectionAssert.DoesNotContain(Game.Bag, RajaMuara.Hook, "a new game empties the bag");
            await main.Begin(Game.PostGame);
            Assert.AreEqual(1, Game.Bag.Count(i => i == RajaMuara.Hook), "back in the bag");
            await main.Begin(Game.PostGame);
            Assert.AreEqual(1, Game.Bag.Count(i => i == RajaMuara.Hook), "and only once");
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator TheShankOpensThePhoto() => FishingTest.Run(async main =>
        {
            Game.Bag.Add(RajaMuara.Hook);
            await FishingTest.Press(Key.E);
            Assert.IsTrue(main.Bag.Open, "the bag open");
            main.Bag.LookAt(RajaMuara.Hook);
            Assert.IsFalse(Says(main.Bag, "I to look closer"), "nothing more to see on the front");
            main.Bag.Turn(1);
            Assert.IsTrue(Says(main.Bag, "I to look closer"), "the shank's hint");
            await FishingTest.Press(Key.I);
            Assert.AreEqual(RajaMuara.PhotoCard, main.Cards.Showing, "the photo of Daniel and Arlo");
            await FishingTest.Press(Key.Escape);
            await FishingTest.Until(() => !main.Cards.Open, "the photo put away");
            Assert.IsTrue(main.Bag.Open, "the bag still open");
            Assert.IsTrue(Says(main.Bag, "I to look closer"), "still on the shank");
            main.Bag.Turn(1);
            await FishingTest.Press(Key.I);
            Assert.IsFalse(main.Cards.Open, "the point opens nothing");
            await FishingTest.Press(Key.Escape);
            await FishingTest.Press(Key.Escape);
        });

        // whether any of a view's words read this, in the language shown
        static bool Says(Component view, string words) =>
            view.GetComponentsInChildren<UnityEngine.UI.Text>().Any(t => t.text.Contains(Lang.T(words)));

        [UnityTest, Timeout(180000)]
        public IEnumerator TheHookHangsAtHomeOnceMet() => FishingTest.Run(async main =>
        {
            var said = new List<string>();
            main.Talk.Said += said.Add;
            await main.Go("satria_home", "bed");
            main.Place.Controls = true;
            Assert.IsFalse(main.Place.World.Shows("hook_nail"), "nothing under the photo yet");
            await PostGameTest.Use(main, "photo");
            CollectionAssert.Contains(said, FamilyPhoto);

            Catches.Meet(RajaMuara.Id, Game.Day);
            await main.Go("satria_home", "bed");
            main.Place.Controls = true;
            Assert.IsTrue(main.Place.World.Shows("hook_nail"), "the hook on its nail");
            said.Clear();
            await PostGameTest.Use(main, "photo");
            CollectionAssert.Contains(said, "The family photo, and under it, on a nail, Father's brass hook. Home at last.");
        });

        const string FamilyPhoto = "The family photo over the sofa. Father squinting at the sun, Mother laughing at him for it.";

        [Test]
        public void TheTitleHookNeedsAPostGameSaveAndHim() => Saved(() =>
        {
            Assert.IsFalse(Main.HookOnTitle(Game.PostGame), "not before he is met");
            Catches.Meet(RajaMuara.Id, 12);
            Assert.IsTrue(Main.HookOnTitle(Game.PostGame));
            Assert.IsFalse(Main.HookOnTitle(3), "not over a new playthrough's save");
            Assert.IsFalse(Main.HookOnTitle(-1), "not with no save");
        });

        [Test]
        public void TheHooksSidesAreDrawnAndSaid()
        {
            var hook = Keepsakes.All[RajaMuara.Hook];
            CollectionAssert.AreEqual(new[] { "front", "shank", "point" }, hook.Sides.Select(s => s.Variant));
            CollectionAssert.AreEqual(new[] { null, RajaMuara.PhotoCard, null }, hook.Sides.Select(s => s.Card));
            foreach (var s in hook.Sides) Assert.IsTrue(Art.Has($"items/hook_lg_{s.Variant}"), s.Variant);
            Assert.IsTrue(Art.Has("items/hook_sm_front"));
            var language = Lang.Current;
            try
            {
                Lang.Current = 1;
                Lang.Missing.Clear();
                Lang.T(hook.Name);
                foreach (var s in hook.Sides) Lang.T(s.Seen);
                Lang.T(RajaMuara.Caption);
                Lang.T("I to look closer");
                CollectionAssert.IsEmpty(Lang.Missing);
            }
            finally { Lang.Current = language; }
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator AnEmptyMeterLetsHimGoTillAnotherNight() => ClearNight(async main =>
        {
            await FishingTest.Open(main);
            await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Bite, "his bite");
            await FishingTest.Press(Key.Space);
            await Unreel(main);
            Assert.AreEqual(FishingView.Beat.Diving, main.Fishing.State, "the meter empty, he gets away");
            Assert.AreEqual(Game.Day, Catches.EscapedDay);
            Assert.AreEqual(RajaMuara.Laugh, main.Fishing.Line);
            Assert.IsNull(Catches.Met(RajaMuara.Id));
            await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Ready, "ready again");
            Assert.IsFalse(Sound.Hush, "the music back");
            await FishingTest.Press(Key.Space);
            var breath = false;
            await FishingTest.Until(() => (breath |= main.Fishing.Breath) || main.Fishing.State == FishingView.Beat.Bite, "the next bite");
            Assert.IsFalse(breath || main.Fishing.King, "not again tonight: an ordinary fish");
        });

        [UnityTest, Timeout(180000)]
        public IEnumerator NightfallRaisesHimWithoutLeaving() => ClearNight(async main =>
        {
            await FishingTest.Open(main);
            await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Bite, "a dusk bite");
            Assert.IsFalse(main.Fishing.King, "not at dusk");
            await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Ready, "let go");
            Game.Phase = Phase.Night;
            await Awaitable.NextFrameAsync();
            await FishingTest.Press(Key.Space);
            await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Bite, "a night bite");
            Assert.IsTrue(main.Fishing.King, "night fell, and he rises");
        }, Phase.Dusk);

        [UnityTest, Timeout(120000)]
        public IEnumerator LeavingTheHeldBreathBringsTheMusicBack() => ClearNight(async main =>
        {
            await FishingTest.Open(main);
            await FishingTest.Until(() => main.Fishing.Breath, "the held breath");
            await FishingTest.Press(Key.Escape);
            await FishingTest.Until(() => !main.Fishing.Open, "the view closed");
            Assert.IsFalse(Sound.Hush);
            Assert.IsNull(Catches.Met(RajaMuara.Id));
            Assert.AreEqual(0, Catches.EscapedDay, "the night is not spent");
        });

        // Keeps the zone away from the fish till the meter runs out: up while the fish is low on the bar, down while it is high.
        internal static async Awaitable Unreel(Main main)
        {
            await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Fighting, "the fight");
            var held = false;
            while (main.Fishing.State == FishingView.Beat.Fighting)
            {
                var hold = main.Fishing.Bar is { } b && b.FishY + b.FishHeight / 2f < ReelBar.Column / 2f;
                if (hold != held) FishingTest.Hold(held = hold);
                await Awaitable.NextFrameAsync();
            }
            if (held) FishingTest.Hold(false);
        }

        // Seed 4's clear post-game night (or another phase of the day), Father's rod given yesterday, in real time
        static IEnumerator ClearNight(Func<Main, Awaitable> test, Phase phase = Phase.Night) => FishingTest.Run(async main =>
        {
            Main.Auto = false; // the waits in real time, so the held breath is seen, and nobody dozes off
            Catches.GiveRod(Game.Day - 1);
            await Awaitable.NextFrameAsync();
            Assert.IsTrue(RajaMuara.Clear(Sky.Now), "seed 4's day is clear");
            await test(main);
        }, phase);

        // Space through the memory: the first press finishes the typing, the next moves on
        internal static async Awaitable Through(Main main)
        {
            while (main.Fishing.State == FishingView.Beat.Telling && main.Fishing.Gift == null)
                await FishingTest.Press(Key.Space);
        }

        // every line Arlo says in the memories
        static string[] Lines => RajaMuara.Memories.SelectMany(m => m).Where(l => l != RajaMuara.Gift).ToArray();

        // The story's save and the fishing journal kept, the journal emptied for the test, and both put back after.
        internal static void Saved(Action test)
        {
            var (game, catches) = (Game.Raw, Catches.Raw);
            try
            {
                Catches.Raw = null;
                test();
            }
            finally
            {
                Game.Raw = game;
                Catches.Raw = catches;
                Game.NewGame();
            }
        }
    }
}
