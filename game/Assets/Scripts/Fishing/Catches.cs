using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using UnityEngine;

namespace Shop
{
    /// <summary>What the journal knows of one species: its first catch, its record and the colours found.</summary>
    public sealed class Record
    {
        public int Count;
        public int FirstChapter;
        public Phase FirstPhase;
        public Bait FirstBait;
        public int BestCm;
        public FishSize BestSize;
        public HashSet<Morph> Morphs = new();
        /// <summary>Who kept Satria company at the first catch: "arlo" or "satria".</summary>
        public string Who;
        /// <summary>True while every catch of it was made by an idle rod.</summary>
        public bool OnlyAfk;
    }

    /// <summary>A mythic met: the day it was, and how many times he has been seen again since.</summary>
    public sealed class Mythic
    {
        public int MetDay;
        public int SeenAgain;
        /// <summary>The day he was last seen (Senandung Senja's last song).</summary>
        public int LastDay;
    }

    /// <summary>
    /// Every catch and the chosen tackle, in their own PlayerPrefs key apart from the story's save: written at once,
    /// kept across New Game, and empty, never broken, when the key cannot be read.
    /// </summary>
    public static class Catches
    {
        public const string Key = "fishing";

        sealed class State
        {
            public Dictionary<string, Record> Fish = new();
            public string Kept;
            public Bait Bait = Bait.Cacing;
            public string Rod = FishData.Rods[0], Float = FishData.Floats[0];
            public int Told, ToldDay, RodDay, EscapedDay, HookDay, Tales, TaleDay, Lost, LostHome, LostDay;
            public bool ToldGigi;
            public Dictionary<string, Mythic> Mythics = new();
        }

        static readonly JsonSerializerSettings Json = new() { Converters = { new StringEnumConverter() }, Error = Unknown };
        static State state;
        static State S => state ??= Read();

        /// <summary>One species' record, or null if it was never caught.</summary>
        public static Record Get(string id) => S.Fish.TryGetValue(id, out var r) ? r : null;

        /// <summary>Records a catch; true when it is the species' first.</summary>
        public static bool Add(Species s, FishSize size, int cm, Morph morph, Bait bait, string who, bool afk)
        {
            var first = !S.Fish.TryGetValue(s.Id, out var r);
            if (first)
                S.Fish[s.Id] = r = new Record
                {
                    FirstChapter = Game.Chapter, FirstPhase = Game.Phase, FirstBait = bait, BestSize = size, Who = who, OnlyAfk = true,
                };
            r.Count++;
            r.BestCm = Mathf.Max(r.BestCm, cm);
            if (size > r.BestSize) r.BestSize = size;
            r.Morphs.Add(morph);
            r.OnlyAfk &= afk;
            Write();
            return first;
        }

        /// <summary>The one fish kept back from release (a species id), or null.</summary>
        public static string Kept => S.Kept;

        public static void Keep(string id)
        {
            S.Kept = id;
            Write();
        }

        /// <summary>The bait on the hook; a whole fish only while a fish is kept, else worms.</summary>
        public static Bait Bait
        {
            get => S.Bait == Bait.Ikan && S.Kept == null ? Bait.Cacing : S.Bait;
            set { S.Bait = value; Write(); }
        }

        public static string Rod
        {
            get => S.Rod;
            set { S.Rod = value; Write(); }
        }

        public static string Float
        {
            get => S.Float;
            set { S.Float = value; Write(); }
        }

        /// <summary>How many of Arlo's memories he has told (0 to <see cref="RajaMuara.MemoryCount"/>), and on which day the last.</summary>
        public static int Told => S.Told;
        public static int ToldDay => S.ToldDay;

        /// <summary>Arlo has told the next memory today.</summary>
        public static void Tell(int day)
        {
            S.Told++;
            S.ToldDay = day;
            Write();
        }

        /// <summary>Arlo has told the tale of Si Gigi Batu.</summary>
        public static bool ToldGigi => S.ToldGigi;

        /// <summary>Arlo has told the tale, to its last line.</summary>
        public static void TellTale()
        {
            S.ToldGigi = true;
            Write();
        }

        /// <summary>How many of the later mythics' tales Arlo has told (<see cref="Myths.All"/>), and on which day the last.</summary>
        public static int Tales => S.Tales;
        public static int TaleDay => S.TaleDay;

        /// <summary>Arlo has told the next mythic's tale today, to its last line.</summary>
        public static void TellMythTale(int day)
        {
            S.Tales++;
            S.TaleDay = day;
            Write();
        }

        /// <summary>The day Father's rod was given, or 0 while it is not Satria's.</summary>
        public static int RodDay => S.RodDay;

        /// <summary>Father's rod is Satria's from this day, and in his hand at once.</summary>
        public static void GiveRod(int day)
        {
            S.RodDay = day;
            S.Rod = FishData.FathersRod;
            Write();
        }

        /// <summary>The day Father's brass hook was tied on his rod, or 0 while it is not.</summary>
        public static int HookDay => S.HookDay;

        /// <summary>Father's rod carries the brass hook from this day.</summary>
        public static void FitHook(int day)
        {
            S.HookDay = day;
            Write();
        }

        /// <summary>Whether Satria has this rod: every rod but Father's, which only once it is given.</summary>
        public static bool Owns(string rod) => rod != FishData.FathersRod || S.RodDay > 0;

        /// <summary>The rods in the tackle box, in order.</summary>
        public static string[] Rods => FishData.Rods.Where(Owns).ToArray();

        /// <summary>A mythic as met (an id such as <see cref="RajaMuara.Id"/>), or null while he has not been.</summary>
        public static Mythic Met(string id) => S.Mythics.TryGetValue(id, out var m) ? m : null;

        /// <summary>A mythic is met today.</summary>
        public static void Meet(string id, int day)
        {
            S.Mythics[id] = new Mythic { MetDay = day };
            Write();
        }

        /// <summary>Writes what was changed on a record in place.</summary>
        public static void Save() => Write();

        /// <summary>A met mythic is seen again, passing as a friend.</summary>
        public static void SeeAgain(string id)
        {
            S.Mythics[id].SeenAgain++;
            Write();
        }

        /// <summary>How many of the things lost at sea (<see cref="LostThings.All"/>) have come up, how many are home with
        /// their owners, and the day the last came up.</summary>
        public static int Lost => S.Lost;
        public static int LostHome => S.LostHome;
        public static int LostDay => S.LostDay;

        /// <summary>The next lost thing has come up today.</summary>
        public static void FindLost(int day)
        {
            S.Lost++;
            S.LostDay = day;
            Write();
        }

        /// <summary>The lost thing Satria carries is home.</summary>
        public static void HomeLost()
        {
            S.LostHome++;
            Write();
        }

        /// <summary>The night Raja Muara last got away (0 for never): he does not rise again that night.</summary>
        public static int EscapedDay => S.EscapedDay;

        public static void Escape(int day)
        {
            S.EscapedDay = day;
            Write();
        }

        /// <summary>Reads the key again.</summary>
        public static void Reload() => state = Read();

        /// <summary>The key as stored, or null when there is none (tests put it back as they found it).</summary>
        public static string Raw
        {
            get => PlayerPrefs.HasKey(Key) ? PlayerPrefs.GetString(Key) : null;
            set
            {
                if (value == null) PlayerPrefs.DeleteKey(Key);
                else PlayerPrefs.SetString(Key, value);
                PlayerPrefs.Save();
                state = null;
            }
        }

        static State Read()
        {
            if (Raw is not { } raw) return new State();
            try
            {
                var read = JsonConvert.DeserializeObject<State>(raw, Json) ?? new State();
                return Known(read);
            }
            catch (JsonException e)
            {
                Debug.LogWarning($"The fishing journal could not be read, so it starts empty: {e.Message}");
                return new State();
            }
        }

        // A value of another build's (a bait, a colour, a size this one lacks) is dropped on its own, keeping the rest.
        static void Unknown(object sender, Newtonsoft.Json.Serialization.ErrorEventArgs e)
        {
            if (e.ErrorContext.Error is not JsonSerializationException || e.CurrentObject == null) return;
            Debug.LogWarning($"The fishing journal dropped a value it does not know: {e.ErrorContext.Path}");
            e.ErrorContext.Handled = true;
        }

        // Tackle this build does not have falls back to the starting tackle, so nothing later looks up what is not there.
        static State Known(State read)
        {
            read.Fish ??= new Dictionary<string, Record>();
            read.Mythics ??= new Dictionary<string, Mythic>();
            foreach (var id in read.Mythics.Where(m => m.Value == null).Select(m => m.Key).ToList()) read.Mythics.Remove(id);
            foreach (var id in read.Fish.Where(f => f.Value == null).Select(f => f.Key).ToList()) read.Fish.Remove(id);
            foreach (var r in read.Fish.Values)
            {
                r.Morphs ??= new HashSet<Morph>();
                r.Morphs.RemoveWhere(m => !Enum.IsDefined(typeof(Morph), m));
                if (!Enum.IsDefined(typeof(Bait), r.FirstBait)) r.FirstBait = Bait.Cacing;
                if (!Enum.IsDefined(typeof(Phase), r.FirstPhase)) r.FirstPhase = Phase.Morning;
                if (!Enum.IsDefined(typeof(FishSize), r.BestSize)) r.BestSize = FishSize.Kecil;
            }
            if (!Enum.IsDefined(typeof(Bait), read.Bait)) read.Bait = Bait.Cacing;
            read.Told = Mathf.Clamp(read.Told, 0, RajaMuara.MemoryCount);
            read.Tales = Mathf.Clamp(read.Tales, 0, Myths.All.Length);
            read.Lost = Mathf.Clamp(read.Lost, 0, LostThings.All.Length);
            read.LostHome = Mathf.Clamp(read.LostHome, 0, read.Lost);
            if (!FishData.Rods.Contains(read.Rod) || read.Rod == FishData.FathersRod && read.RodDay <= 0) read.Rod = FishData.Rods[0];
            if (!FishData.Floats.Contains(read.Float)) read.Float = FishData.Floats[0];
            return read;
        }

        static void Write()
        {
            PlayerPrefs.SetString(Key, JsonConvert.SerializeObject(S, Json));
            PlayerPrefs.Save();
        }
    }
}
