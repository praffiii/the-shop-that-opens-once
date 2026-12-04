using UnityEngine;
using UnityEngine.UI;

namespace Shop
{
    /// <summary>
    /// Rain over the world (Night 4's drizzle, the post-game's rain and storm): thin streaks falling slant on the sea wind
    /// across the screen, and drops splashing where they land. In a storm, longer streaks driven harder fall among them,
    /// and more drops land. Under everything else on the screen; out of doors only, while there is any
    /// (<see cref="Amount"/>).
    /// </summary>
    public sealed class Rain : MonoBehaviour
    {
        const int Streaks = 90, StormStreaks = 160, Splashes = 16, StormSplashes = 24;
        /// <summary>How fast the streaks fall and drift west (canvas px a second), and a splash's frames a second.</summary>
        static readonly Vector2 Fall = new(-70f, 300f), StormFall = new(-280f, 560f);
        const float SplashFps = 14f;

        /// <summary>How much rain is falling, 0 to 1: the streaks and drops thin out toward 0 (Sky fades it in and out).</summary>
        public static float Amount;
        /// <summary>How much of it is the storm's, 0 to 1.</summary>
        public static float Heavy;

        /// <summary>Whether it is raining: most of the rain is falling. Setting it lets it all fall, or none (a chapter's own rain).</summary>
        public static bool Falling
        {
            get => Amount >= .5f;
            set => Amount = value ? 1 : 0;
        }

        Image[] streaks, splashes;
        Vector2[] at;
        float[] speed, splashTime;
        Sprite[] splash;

        public static Rain Create(Transform parent)
        {
            var rain = Look.Node("Rain", parent).gameObject.AddComponent<Rain>();
            var drizzle = new[] { Look.Frame("rain_streak", 0), Look.Frame("rain_streak", 1), Look.Frame("rain_streak", 2) };
            var storm = new[] { Look.Frame("rain_streak_storm", 0), Look.Frame("rain_streak_storm", 1), Look.Frame("rain_streak_storm", 2) };
            rain.splash = new[] { Look.Frame("rain_splash", 0), Look.Frame("rain_splash", 1), Look.Frame("rain_splash", 2), Look.Frame("rain_splash", 3) };
            const int all = Streaks + StormStreaks;
            rain.streaks = new Image[all];
            rain.at = new Vector2[all];
            rain.speed = new float[all];
            for (var i = 0; i < all; i++)
            {
                rain.streaks[i] = Look.Picture("Streak", rain.transform, (i < Streaks ? drizzle : storm)[i % 3]);
                rain.at[i] = new Vector2(Random.value, Random.value);
                rain.speed[i] = 0.8f + 0.4f * (i % 3) / 2f; // the long streaks are the near ones, and fall faster
            }
            rain.splashes = new Image[Splashes + StormSplashes];
            rain.splashTime = new float[rain.splashes.Length];
            for (var i = 0; i < rain.splashes.Length; i++)
            {
                rain.splashes[i] = Look.Picture("Splash", rain.transform, rain.splash[0]);
                rain.splashTime[i] = -Random.value; // staggered, so they never land together
            }
            return rain;
        }

        void Update()
        {
            var main = Main.Instance;
            var outdoors = Amount > 0 && main && main.Place && !main.Place.Def.Indoors;
            // how many of each are falling: the drizzle's by the amount, the storm's by its share of it
            var (light, heavy) = outdoors ? (Mathf.RoundToInt(Amount * Streaks), Mathf.RoundToInt(Amount * Heavy * StormStreaks)) : (0, 0);
            var drops = outdoors ? Mathf.RoundToInt(Amount * Splashes + Amount * Heavy * StormSplashes) : 0;
            for (var i = 0; i < streaks.Length; i++) streaks[i].enabled = i < Streaks ? i < light : i - Streaks < heavy;
            for (var i = drops; i < splashes.Length; i++) splashes[i].enabled = false;
            if (!outdoors) return;
            var view = Main.Size;
            var dt = Time.deltaTime;
            for (var i = 0; i < streaks.Length; i++)
            {
                if (!streaks[i].enabled) continue;
                var p = at[i] + (i < Streaks ? Fall : StormFall) * (speed[i] * dt) / view;
                if (p.y > 1f) p = new Vector2(Random.value * 1.5f, p.y - 1f); // back to the top, and east to keep up with the drift
                if (p.x < -0.05f) p.x += 1.1f;
                at[i] = p;
                Look.Move(streaks[i].rectTransform, new Vector2(p.x * view.x, p.y * view.y - 18f));
            }
            for (var i = 0; i < drops; i++)
            {
                splashTime[i] += dt;
                var frame = Mathf.FloorToInt(splashTime[i] * SplashFps);
                if (frame >= splash.Length)
                {
                    // a new drop lands somewhere on the ground (the lower part of the screen, where the ground is near)
                    splashTime[i] = -Random.value * 0.4f;
                    Look.Move(splashes[i].rectTransform, new Vector2(Random.value * view.x, view.y * (0.35f + 0.6f * Random.value)));
                    frame = 0;
                }
                splashes[i].enabled = frame >= 0;
                if (frame >= 0) splashes[i].sprite = splash[frame];
            }
        }
    }
}
