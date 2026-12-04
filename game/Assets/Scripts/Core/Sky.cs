using UnityEngine;

namespace Shop
{
    /// <summary>
    /// The post-game's weather shown in the places (Main hands it the almanac's mix every frame): cloud greys the
    /// colours and thickens the cloud shadows; rain falls (Rain) and greys them more; a storm drives its rain harder,
    /// darkens the light, flashes lightning (Lightning) and blows its own wind (amb_storm); fog lies pale over the place,
    /// thinner round the courier (Pixel.shader). A room's floor keeps its own light under its roof. Every chapter starts
    /// clear (<see cref="Clear"/>), so the story's weather stays its own.
    /// </summary>
    public static class Sky
    {
        static readonly int RainId = Shader.PropertyToID("_Rain");
        static readonly int StormId = Shader.PropertyToID("_Storm");
        static readonly int FogId = Shader.PropertyToID("_Fog");
        static readonly int FogAtId = Shader.PropertyToID("_FogAt");
        /// <summary>How far a whole overcast drains the colours, as a share of the rain's.</summary>
        public const float CloudGrey = .45f;

        public static WeatherMix Now { get; private set; }
        public static bool Stormy => Now.Storm >= .5f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => Now = default;

        /// <summary>Shows a mix of weather, the fog thinning round <paramref name="courier"/> (art px).</summary>
        public static void Show(WeatherMix mix, Vector2 courier)
        {
            var (raining, stormy) = (Main.Raining, Stormy);
            Now = mix;
            Rain.Amount = mix.Rain;
            Rain.Heavy = mix.Rain > 0 ? mix.Storm / mix.Rain : 0;
            Shader.SetGlobalFloat(RainId, Mathf.Max(mix.Rain, mix.Overcast * CloudGrey));
            Shader.SetGlobalFloat(StormId, mix.Storm);
            Shader.SetGlobalFloat(FogId, mix.Fog);
            Shader.SetGlobalVector(FogAtId, courier);
            Grade.Overcast = mix.Overcast;
            Lightning.Strength = mix.Storm;
            if (Main.Raining != raining || Stormy != stormy) Sound.Weather();
        }

        /// <summary>No weather: every chapter starts clear, and a rainy one says so (Main.Raining).</summary>
        public static void Clear() => Show(default, Vector2.zero);
    }
}
