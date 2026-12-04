using UnityEngine;

namespace Shop
{
    /// <summary>
    /// The post-game's time of day, which runs on its own (Main ticks it): six real minutes a phase, the light turning to
    /// the next over a phase's last minute, and after the night the next day's morning. In the story chapters the story
    /// moves the time instead (Main.MovePhase), and this is not ticked.
    /// </summary>
    public static class Clock
    {
        public const float PhaseSeconds = 360f, TurnSeconds = 60f, DaySeconds = 4 * PhaseSeconds;
        /// <summary>How far into the day it is, in seconds.</summary>
        public static float Seconds;
        /// <summary>How fast it runs: 1 in play; tests freeze or hurry it.</summary>
        public static float Speed = 1f;

        const int Steps = 16; // the dial hand's drawn steps round the wheel

        public static Phase PhaseOf(float seconds) => (Phase)Mathf.Clamp((int)(seconds / PhaseSeconds), 0, 3);

        /// <summary>When a phase starts, in seconds into the day.</summary>
        public static float Start(Phase p) => (int)p * PhaseSeconds;

        public static Phase Next(Phase p) => (Phase)(((int)p + 1) % 4);

        /// <summary>How far the light has turned toward the next phase: 0 until the phase's last minute, then up to 1.</summary>
        public static float Turning(float seconds) => Mathf.Clamp01((seconds % PhaseSeconds - (PhaseSeconds - TurnSeconds)) / TurnSeconds);

        /// <summary>The dial hand's step at a phase's start: morning to the left, midday at the top, clockwise.</summary>
        public static int StepOf(Phase p) => (12 + 4 * (int)p) % Steps;

        /// <summary>The dial hand's step: on from the phase's start by one for every quarter of the phase gone.</summary>
        public static int Step(float seconds) => (StepOf(PhaseOf(seconds)) + (int)(seconds % PhaseSeconds / (PhaseSeconds / 4))) % Steps;

        /// <summary>Resting till a phase not later than now wakes on that phase tomorrow.</summary>
        public static bool Tomorrow(Phase now, Phase to) => to <= now;
    }
}
