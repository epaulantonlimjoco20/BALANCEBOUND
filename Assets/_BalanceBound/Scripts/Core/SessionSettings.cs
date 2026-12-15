using System;
using UnityEngine;

namespace BalanceBound.Core
{
    public enum GameMode { Classic = 0, Competitive = 3 }
    public enum Difficulty { Balanced, Wobbly, Volatile, Extreme }

    public static class SessionSettings
    {
        public static GameMode Mode { get; set; }
        public static Difficulty Difficulty { get; set; } = Difficulty.Balanced;
        public static int ClassicRounds { get; set; } = 5;
        public static int CompetitiveRounds { get; set; } = 3;
        public static int SelectedMap { get; set; }
        public static int ActiveMap { get; private set; }
        public static void ResolveMapForMatch() { ActiveMap = MapCatalog.Resolve(SelectedMap, UnityEngine.Random.Range(0, MapCatalog.Count)); }
        public static int RoundCount => Mode == GameMode.Classic ? ClassicRounds : CompetitiveRounds;
        public static int WinsRequired => Mathf.Max(1, CompetitiveRounds / 2 + 1);
        public static float RoundDuration(int round) => 30 + Mathf.Max(0, round - 1) * 15;
        public static string DifficultyName => new[] { "BALANCED (EASY)", "WOBBLY (MEDIUM)", "VOLATILE (HARD)", "EXTREME (SUPER DUPER HARD)" }[(int)Difficulty];
        // -1 denotes this player's own keyboard bindings; gamepad IDs are unique.
        public static readonly int[] Devices = { -1, -1 };
        public static readonly bool[] Ready = new bool[2];
        public static bool CanShareDevices(int first, int second) => first < 0 || second < 0 || first != second;
        public static string BestKey => "BalanceBound.Best." + Mode;
        public static float Best => PlayerPrefs.GetFloat(BestKey, 0);
        public static void SaveBest(float seconds)
        {
            if (seconds <= Best) return;
            PlayerPrefs.SetFloat(BestKey, seconds);
            PlayerPrefs.Save();
        }
        public static string FormatTime(float seconds)
        {
            int whole = Math.Max(0, (int)seconds);
            return (whole / 60).ToString("00") + ":" + (whole % 60).ToString("00");
        }
    }
}
