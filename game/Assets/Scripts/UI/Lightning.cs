using UnityEngine;
using UnityEngine.UI;

namespace Shop
{
    /// <summary>
    /// Lightning in a storm (Sky): every 8 to 20 seconds the whole screen flashes pale blue-white and falls off in four
    /// steps, with a smaller second blink, and the thunder rolls in a beat later. Through a room's walls it is fainter.
    /// Over the world and its rain, under everything else on the screen.
    /// </summary>
    public sealed class Lightning : MonoBehaviour
    {
        const float Fade = .35f, Outdoors = .6f, Indoors = .2f;
        static readonly Color Flash = new(.92f, .94f, 1f);

        /// <summary>How much storm there is, 0 to 1: it strikes from half on.</summary>
        public static float Strength;
        /// <summary>The flashes and the thunder so far (tests count them).</summary>
        public static int Flashes, Rolls;
        /// <summary>The flash's strength on screen this frame, 0-1 (the fishing view draws it into its own picture).</summary>
        public static float Glare;
        /// <summary>Si Gigi Batu's calm: the storm holds its lightning and its thunder.</summary>
        public static bool Held;

        Image sheet;
        float next = -1, age = 99, thunder = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => (Strength, Flashes, Rolls, Glare, Held) = (0, 0, 0, 0, false);

        public static Lightning Create(Transform parent)
        {
            var lightning = Look.Node("Lightning", parent).gameObject.AddComponent<Lightning>();
            lightning.sheet = Look.Block("Flash", lightning.transform, new Rect(0, 0, 1, 1), Color.clear);
            lightning.sheet.enabled = false;
            return lightning;
        }

        void Update()
        {
            var main = Main.Instance;
            if (Strength < .5f || Held || !main || !main.Place)
            {
                (next, thunder, age, Glare) = (-1, -1, 99, 0);
                sheet.enabled = false;
                return;
            }
            var dt = Time.deltaTime;
            if (next < 0) next = Random.Range(8f, 20f);
            if ((next -= dt) <= 0)
            {
                Flashes++;
                (age, thunder, next) = (0, Random.Range(.3f, 1.5f), Random.Range(8f, 20f));
            }
            if (thunder > 0 && (thunder -= dt) <= 0)
            {
                Rolls++;
                Sound.Thunder();
            }
            age += dt;
            // the flash falling off, a dark beat, then a smaller blink
            var a = age < Fade ? 1 - age / Fade : age is > Fade + .1f and < Fade + .25f ? .5f : 0;
            a = Mathf.Round(a * 4) / 4 * (main.Place.Def.Indoors ? Indoors : Outdoors);
            Glare = a;
            sheet.enabled = a > 0;
            if (a <= 0) return;
            sheet.color = new Color(Flash.r, Flash.g, Flash.b, a);
            Look.Place(sheet.rectTransform, new Rect(Vector2.zero, Main.Size));
        }
    }
}
