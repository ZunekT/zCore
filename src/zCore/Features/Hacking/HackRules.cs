using System;

namespace zCore.Features.Hacking
{
    public enum HackingDifficulty
    {
        Easy,
        Normal,
        Hard,
        Extreme,
    }

    /// <summary>Zasady minigry wynikające z poziomu trudności: szybkość znacznika i wielkość zielonego pola.</summary>
    public class HackRules
    {
        // Pole musi się zmieścić na pasku z prawej strony punktu startu.
        private const int MaxZone = 14;

        private HackRules(HackingDifficulty difficulty, double speed, int firstZone, int minZone, double lockTime, double margin, double connectTime = 1.5)
        {
            Difficulty = difficulty;
            Margin = margin;
            ConnectTime = connectTime;
            LockTime = lockTime;
            Speed = speed;
            FirstZone = firstZone;
            MinZone = minZone;
        }

        public double Speed { get; }

        public HackingDifficulty Difficulty { get; }

        public double Margin { get; }

        // Premia z drzewka jest dodawana dopiero po zastosowaniu limitu trudności.
        public int MissLimit(int configured, int bonus)
        {
            int cap = Difficulty == HackingDifficulty.Extreme ? 1 : Difficulty == HackingDifficulty.Hard ? 2 : 3;
            return Math.Max(1, Math.Min(configured, cap)) + Math.Max(0, bonus);
        }

        public static string Name(HackingDifficulty difficulty) => difficulty switch
        {
            HackingDifficulty.Easy => "Łatwy",
            HackingDifficulty.Hard => "Trudny",
            HackingDifficulty.Extreme => "Ekstremalny",
            _ => "Normalny",
        };

        /// <summary>Wielkość pola przy pierwszym zabezpieczeniu. Każde następne jest o 1 mniejsze.</summary>
        public int FirstZone { get; }

        public int MinZone { get; }

        /// <summary>Ile sekund trwa łączenie z zamkiem.</summary>
        public double ConnectTime { get; }

        /// <summary>Limit czasu na jedno zabezpieczenie. Chroni przed staniem w nieskończoność przy drzwiach.</summary>
        public double LockTime { get; }

        /// <summary>Te same zasady z ulepszeniami gracza: większe pole, wolniejszy znacznik, krótsze łączenie i więcej czasu.</summary>
        public HackRules With(int extraZone, int slowerPercent, int fasterConnectPercent, int extraSeconds) => new HackRules(
            Difficulty,
            Speed * (1 - Math.Max(0, Math.Min(80, slowerPercent)) / 100.0),
            Math.Max(1, Math.Min(MaxZone, FirstZone + extraZone)),
            Math.Max(1, Math.Min(MaxZone, MinZone + extraZone)),
            LockTime + Math.Max(0, extraSeconds),
            Margin,
            ConnectTime * (1 - Math.Max(0, Math.Min(80, fasterConnectPercent)) / 100.0));

        public static HackRules Get(HackingDifficulty difficulty, double speedMultiplier)
        {
            double multiplier = Math.Max(0.1, speedMultiplier);

            switch (difficulty)
            {
                case HackingDifficulty.Easy: return new HackRules(difficulty, multiplier, 7, 4, 10, 0.55);
                case HackingDifficulty.Hard: return new HackRules(difficulty, 1.8 * multiplier, 4, 2, 7, 0.2);
                case HackingDifficulty.Extreme: return new HackRules(difficulty, 2.3 * multiplier, 2, 1, 5, 0.08);
                default: return new HackRules(difficulty, 1.35 * multiplier, 5, 3, 9, 0.35);
            }
        }
    }
}
