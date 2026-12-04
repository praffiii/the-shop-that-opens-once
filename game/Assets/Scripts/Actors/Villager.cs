using System.Collections.Generic;
using UnityEngine;

namespace Shop
{
    /// <summary>
    /// Keeps someone at their activity: they hold its pose where they stand, or walk their round from stop to stop,
    /// keeping each stop's pose for a while (at some, turned to the courier). Talked to, they stop and turn to the
    /// courier; taken into a scene, the story moves them. Either way they go back to it after, from the nearest stop.
    /// While they keep a pose they live in it: they stop work for a breath, hum, take turns talking with whoever stands
    /// by them, and turn to the courier coming past, so no two of them keep time like clockwork. They turn only to
    /// something: the courier, their company, their work. In the post-game, as the time of day turns, they walk off by a
    /// way out, walk in by one, or go on to what they do at the new time.
    /// </summary>
    public sealed class Villager : MonoBehaviour
    {
        /// <summary>Seconds between the small things they do while keeping a pose.</summary>
        const float BeatMin = 3f, BeatMax = 8f;
        /// <summary>How near (art px) someone stands to be company, and the courier comes to be noticed.</summary>
        const float CompanyNear = 44f, NoticeNear = 40f;
        /// <summary>Seconds before they turn to the courier again, and after the courier arrives before they first do.</summary>
        const float GreetAgain = 40f, Settling = 1.5f;
        /// <summary>Seconds they keep their stop for the courier coming to them.</summary>
        const float ExpectFor = 8f;
        /// <summary>Poses at work: they stop for a breath now and then.</summary>
        static readonly HashSet<string> Work = new() { "brew", "hammer", "polish", "sweep", "weave", "tend", "water", "rake", "fish", "photo", "peer", "look", "knead", "tinker" };
        static readonly HashSet<string> Young = new() { "pip", "kid", "grandkid", "leo" }, Old = new() { "nora", "bram", "helen", "marlow" };
        /// <summary>A hello in passing, by the time of day; the children's own, and the rain's.</summary>
        static readonly Dictionary<Phase, string[]> Hellos = new()
        {
            [Phase.Morning] = new[] { "Morning, Satria!", "Morning, courier.", "Up with the bread?", "Lovely morning." },
            [Phase.Midday] = new[] { "Afternoon, Satria.", "Warm one, eh?", "Busy, busy!", "Mind the sun, lad." },
            [Phase.Dusk] = new[] { "Evening, Satria.", "Home before dark, mind.", "Lovely light tonight.", "Evening, courier." },
            [Phase.Night] = new[] { "Still up, courier?", "Mind your step.", "Quiet night.", "Night, Satria." },
        };
        static readonly string[] ChildHellos = { "Hi, courier!", "Satria! Hi!", "Race you!", "Got any post?" }, RainHellos = { "Wet one, isn't it?", "Mind the puddles!" };

        Person def;
        Ant ant;
        Place place;
        int at; // the stop they are at, or walking to
        float wait;
        bool walking, talking, leaving;
        string listening; // the pose they stopped in to listen
        // the pose they keep, the way they face in it (0: no side of their own), whether turned away, and to the courier
        string rest = "idle";
        int restFacing;
        bool restAway, restWatch;
        float beat, aside, greeted = -GreetAgain, since, expecting;
        Ant company;
        // A job (Person.Laps): how far it has got, kept by place, person, chapter and phase (in the post-game, by day), so
        // walking out and back in finds it as it was; the loads still on the pile and those laid at the drop; whether one
        // is on its way.
        static readonly Dictionary<string, int> Progress = new();
        string job;
        int done;
        bool holding;
        readonly List<GameObject> pile = new(), drops = new();

        /// <summary>Their job is done: they keep <see cref="Person.Then"/> for the rest of the phase.</summary>
        public bool Finished => def.Laps > 0 && done >= def.Laps;
        public int LapsDone => done;
        /// <summary>Loads still waiting on the pile.</summary>
        public int Piled => pile.Count;
        /// <summary>Loads laid at the drop.</summary>
        public int Dropped => drops.Count;
        /// <summary>A load of the job is on its way, taken off the pile and not yet put down.</summary>
        public bool Holding => holding;
        /// <summary>The load laid at the drop on lap <paramref name="i"/>.</summary>
        public GameObject Laid(int i) => drops[i];

        /// <summary>Forgets how far every job has got (a new game, and tests).</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Forget() => Progress.Clear();

        public static Villager Add(Ant ant, Person def, Place place)
        {
            var v = ant.gameObject.AddComponent<Villager>();
            (v.def, v.ant, v.place) = (def, ant, place);
            ant.Strolls = true;
            ant.Pace = Young.Contains(def.Id) ? 1.2f : Old.Contains(def.Id) ? .8f : Random.Range(.9f, 1.05f);
            if (def.Holds != null) ant.Held = Keepsakes.Art(def.Holds, "xs");
            if (def.Round == null)
            {
                ant.Feet = def.At;
                ant.Seat = def.Seat;
                ant.Floor = def.Floor;
                v.Hold();
                return v;
            }
            ant.Feet = def.Round[0].At;
            if (def.Laps > 0) v.Lay();
            if (v.Finished && def.Then != null) ant.Feet = def.Then.At;
            v.Keep();
            v.wait = Random.Range(0f, v.wait); // so no two rounds keep step
            return v;
        }

        /// <summary>Comes into the place by a way out, walking on to what they do now. Someone up on a deck is just there.</summary>
        public void Arrive(Vector2 from)
        {
            if (def.Floor > 0) return;
            var to = ant.Feet;
            ant.Feet = from;
            Go();
            if (!walking) ant.Feet = to; // no way in from there: they are simply there
        }

        /// <summary>Walks off by a way out, done here for now (no more rounds or beats), and leaves the place there.</summary>
        public void Leave(Vector2 exit)
        {
            leaving = true;
            talking = walking = false;
            ant.Running = false;
            var points = def.Floor > 0 ? new List<Vector2>() : place.Walk.Path(ant.Feet, exit);
            if (points.Count == 0) place.Gone(ant);
            else _ = ant.Walk(points);
        }

        /// <summary>Goes on to what they do at the new time of day, from where they are; a job they carry goes on as it was.</summary>
        public void Become(Person next)
        {
            if (next == def) return;
            var was = def;
            def = next;
            (ant.Seat, ant.Floor) = (next.Seat, next.Floor);
            if (next.Holds != was.Holds) ant.Held = next.Holds != null ? Keepsakes.Art(next.Holds, "xs") : null;
            ant.Running = false;
            if (next.Laps == 0) ant.Carrying = holding = false;
            else if (job == null) Lay();
            at = 0;
            if (next.Round != null)
                for (var i = 0; i < next.Round.Length; i++)
                    if (Vector2.Distance(ant.Feet, next.Round[i].At) < Vector2.Distance(ant.Feet, next.Round[at].At)) at = i;
            if (!talking) Go();
        }

        /// <summary>Stops whatever they are doing and turns to the courier; someone sitting stays seated.</summary>
        public void Talk(float courierX)
        {
            talking = true;
            aside = 0;
            ant.Stop();
            ant.Pose = listening = ant.Carrying ? "carry" : ant.Pose == "sit" ? "sit" : "idle";
            ant.FaceTo(courierX);
        }

        /// <summary>The courier is coming to them: they keep the stop they are at, or reach next, for a while.</summary>
        public void Expect() => expecting = Time.time + ExpectFor;

        /// <summary>Stops their activity where they are and stands by, for a scene to move them; someone sitting stays seated.</summary>
        public void Cue()
        {
            if (talking) return;
            talking = true;
            walking = false;
            aside = 0;
            ant.Stop();
            ant.Running = false;
            ant.Pose = listening = ant.Carrying ? "carry" : ant.Pose == "sit" ? "sit" : "idle";
        }

        /// <summary>Back to their activity from the nearest stop, unless the story has given them another pose meanwhile.</summary>
        public void Done()
        {
            if (!talking) return;
            talking = false;
            if (def.Round != null)
                for (var i = 0; i < def.Round.Length; i++)
                    if (Vector2.Distance(ant.Feet, def.Round[i].At) < Vector2.Distance(ant.Feet, def.Round[at].At)) at = i;
            if (ant.Pose == listening) Go();
        }

        // Keeps their activity where they stand.
        void Hold()
        {
            Settle(def.Pose, def.Facing, def.Away, false);
        }

        void Update()
        {
            if (leaving)
            {
                if (!ant.Walking) place.Gone(ant);
                return;
            }
            if (talking) return;
            if (since == 0 && !walking)
            {
                // everyone is in the place now: who keeps them company
                company = Company();
                Resume();
            }
            since += Time.deltaTime;
            if (walking)
            {
                if (ant.Walking) return;
                walking = false;
                Keep();
            }
            else Live();
            if (!walking && def.Round != null && !Finished && (wait -= Time.deltaTime) <= 0 && Time.time > expecting)
            {
                aside = 0;
                var stop = def.Round[at];
                if (def.Laps > 0)
                {
                    // a job: the load comes off the pile, and is put down where it goes at the next stop that does not carry
                    if (stop.Carry && !holding)
                    {
                        holding = true;
                        if (pile.Count > 0)
                        {
                            Destroy(pile[^1]);
                            pile.RemoveAt(pile.Count - 1);
                        }
                    }
                    else if (!stop.Carry && holding) Deliver(stop);
                    if (at == def.Round.Length - 1 && System.Array.TrueForAll(def.Round, s => s.Carry)) Lap(); // a round with the load all the way: a lap a round
                }
                ant.Carrying = stop.Carry;
                ant.Running = stop.Run;
                at = (at + 1) % def.Round.Length;
                Go();
            }
        }

        // Walks on to the stop they are bound for (or back to their place); already there, keeps it.
        void Go()
        {
            var to = Finished && def.Then != null ? def.Then.At : def.Round != null ? def.Round[at].At : def.At;
            var points = Vector2.Distance(ant.Feet, to) < 1f ? new List<Vector2>() : place.Walk.Path(ant.Feet, to);
            if (points.Count == 0)
            {
                Keep();
                return;
            }
            walking = true;
            _ = ant.Walk(points);
        }

        void Keep()
        {
            if (def.Round == null)
            {
                Hold();
                return;
            }
            var stop = Finished && def.Then != null ? def.Then : def.Round[at];
            ant.Carrying = ant.Running = false;
            Settle(stop.Pose, stop.Facing, stop.Away, stop.Watch);
            wait = stop.Wait * Random.Range(.75f, 1.35f);
        }

        // Lays out the job as far as it has got: the pile still waiting, the drops already made.
        void Lay()
        {
            job = Game.Chapter == Game.PostGame ? $"{place.Def.Id}/{def.Id}/{Game.Day}" : $"{place.Def.Id}/{def.Id}/{Game.Chapter}/{Game.Phase}";
            done = Progress.GetValueOrDefault(job);
            foreach (var s in def.Round)
            {
                var side = s.Facing != 0 ? s.Facing : 1;
                if (s.Pile != null)
                    for (var i = 0; i < s.Pile.Length - done; i++) pile.Add(ant.SetDown(side, s.Pile[i]));
                if (s.Drops != null)
                    for (var i = 0; i < Mathf.Min(done, s.Drops.Length); i++) drops.Add(ant.SetDown(side, s.Drops[i]));
            }
        }

        // Puts the load down where this lap's goes, or takes it in, and counts the lap.
        void Deliver(Stop stop)
        {
            if (stop.Drops != null && done < stop.Drops.Length) drops.Add(ant.SetDown(restFacing, stop.Drops[done]));
            holding = false;
            Lap();
        }

        void Lap() => Progress[job] = ++done;

        // Takes up a pose to keep, turned to whoever keeps them company there.
        void Settle(string pose, int facing, bool away, bool watch)
        {
            (rest, restFacing, restAway, restWatch) = (pose, facing != 0 ? facing : ant.Facing, away, watch);
            company = Company();
            aside = 0;
            beat = Random.Range(BeatMin, BeatMax);
            Resume();
        }

        // Back to the pose they keep, after a beat.
        void Resume()
        {
            ant.Pose = rest;
            if (restAway) ant.FaceAway();
            else if (restWatch && place.Player) ant.FaceTo(place.Player.Feet.x);
            else if (company && (rest is "talk" or "idle" or "sit")) ant.FaceTo(company.Feet.x);
            else ant.FaceTo(ant.Feet.x + restFacing * 8);
        }

        // Someone standing still near enough to keep them company, the nearest.
        Ant Company()
        {
            Ant best = null;
            var near = CompanyNear;
            foreach (var other in place.People)
            {
                var d = Vector2.Distance(other.Feet, ant.Feet);
                if (other == ant || other.Walking || !other.isActiveAndEnabled || d >= near) continue;
                (best, near) = (other, d);
            }
            return best;
        }

        // Their pose in between the stops: turning to the courier coming by, and a beat now and then.
        void Live()
        {
            if (aside > 0 && (aside -= Time.deltaTime) <= 0) Resume();
            if (place.Player is { } courier && Notice(courier)) return;
            if (aside > 0) return;
            if (restWatch && place.Player) Watch(place.Player.Feet.x);
            if ((beat -= Time.deltaTime) > 0) return;
            beat = Random.Range(BeatMin, BeatMax);
            Beat();
        }

        // The courier comes close: they look up from what they are doing and turn to them, now and then with a word or a
        // note of hello.
        bool Notice(Ant courier)
        {
            if (since < Settling || Time.time - greeted < GreetAgain || Vector2.Distance(courier.Feet, ant.Feet) > NoticeNear) return false;
            greeted = Time.time;
            Aside(rest == "sit" || !Work.Contains(rest) ? rest : "idle", courier.Feet.x, 1.6f);
            var r = Random.value;
            if (r < .4f && Main.Instance && Main.Instance.Hud) Main.Instance.Hud.Bark(ant, Hello());
            else if (r < .7f) Bubble("smile");
            return true;
        }

        // One small thing, as their pose and company allow.
        void Beat()
        {
            var r = Random.value;
            company = Company();
            if (company && rest == "talk")
            {
                // a pause in the talk: they listen while the other answers, and now and then they laugh
                Aside("idle", company.Feet.x, Random.Range(1.5f, 3f));
                if (company.TryGetComponent<Villager>(out var other)) other.Answer(ant);
                if (r < .3f) Bubble("smile");
            }
            else if (company && rest is "idle" or "look" && r < .5f && ant.Has("talk")) Aside("talk", company.Feet.x, Random.Range(2f, 3.5f));
            else if (company && rest == "sit" && r < .3f) Bubble("smile"); // a word on the bench
            else if (Work.Contains(rest) && r < .45f) Aside("idle", ant.Feet.x + ant.Facing * 8, Random.Range(1.5f, 2.5f)); // a breath from the work, still facing it
            else if (Work.Contains(rest) && r < .6f) Bubble("smile"); // humming at it
            // otherwise they keep at it: turning round with nothing to turn to read as a twitch
        }

        // Their company has paused to listen: they answer, if they are free to.
        void Answer(Ant to)
        {
            if (talking || walking || aside > 0 || rest == "talk" || !ant.Has("talk")) return;
            Aside("talk", to.Feet.x, Random.Range(1.5f, 2.5f));
        }

        // A pose for a moment, turned toward x, then back to the pose they keep.
        void Aside(string pose, float x, float seconds)
        {
            if (ant.Has(pose)) ant.Pose = pose;
            ant.FaceTo(x);
            aside = seconds;
        }

        string Hello()
        {
            var hellos = def.Id is "pip" or "kid" or "grandkid" or "gigi" or "kiko" or "lulu" ? ChildHellos
                : Main.Raining && Game.Phase != Phase.Night && Random.value < .5f ? RainHellos
                : Hellos[Game.Phase];
            return hellos[Random.Range(0, hellos.Length)];
        }

        void Bubble(string mood)
        {
            if (Main.Instance && Main.Instance.Hud) Main.Instance.Hud.Emote(ant, mood);
        }

        // Turns to the courier when they pass to the other side, not at every step in front.
        void Watch(float x)
        {
            if (Mathf.Abs(x - ant.Feet.x) > 4f && (x > ant.Feet.x ? 1 : -1) != ant.Facing) ant.FaceTo(x);
        }
    }
}
