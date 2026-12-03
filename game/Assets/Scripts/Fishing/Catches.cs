using System.Collections.Generic;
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
        }

        static readonly JsonSerializerSettings Json = new() { Converters = { new StringEnumConverter() } };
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

        public static Bait Bait
        {
            get => S.Bait;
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
                read.Fish ??= new Dictionary<string, Record>();
                return read;
            }
            catch (JsonException e)
            {
                Debug.LogWarning($"The fishing journal could not be read, so it starts empty: {e.Message}");
                return new State();
            }
        }

        static void Write()
        {
            PlayerPrefs.SetString(Key, JsonConvert.SerializeObject(S, Json));
            PlayerPrefs.Save();
        }
    }
}
