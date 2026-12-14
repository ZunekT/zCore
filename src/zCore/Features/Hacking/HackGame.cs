using System;
using System.Collections.Generic;

namespace zCore.Features.Hacking
{
    public enum HackPhase
    {
        WaitingForKey,
        Connecting,
        Playing,
        Hit,
        Miss,
        Success,
        Failure,
    }

    /// <summary>
    /// Znacznik biega po pasku tam i z powrotem. Gracz potwierdza trafienie w zielonym polu.
    /// Każde kolejne zabezpieczenie jest szybsze i ma mniejsze pole. Czas podaje się z zewnątrz, w sekundach.
    /// </summary>
    public class HackGame
    {
        public const int Width = 24;

        private const double PauseTime = 0.8;

        // Gra przyjmuje najwyżej 257 punktów animacji.
        private const int MaxPathPoints = 250;

        private readonly Random random;
        private readonly HackRules rules;

        /// <param name="locks">Liczba zabezpieczeń do złamania.</param>
        /// <param name="maxMisses">Po ilu błędach gra się kończy.</param>
        /// <param name="rules">Szybkość i wielkość pól.</param>
        /// <param name="waitForKey">Czy gra ma ruszyć dopiero po pierwszym naciśnięciu klawisza.</param>
        /// <param name="random">Losuje położenie pól.</param>
        /// <param name="now">Aktualny czas.</param>
        public HackGame(int locks, int maxMisses, HackRules rules, bool waitForKey, Random random, double now)
        {
            Locks = Math.Max(1, locks);
            MaxMisses = Math.Max(1, maxMisses);
            this.rules = rules;
            this.random = random;
            SetPhase(waitForKey ? HackPhase.WaitingForKey : HackPhase.Connecting, now);
        }

        public int Locks { get; }

        public HackingDifficulty Difficulty => rules.Difficulty;

        public int MaxMisses { get; }

        public int Cracked { get; private set; }

        public int Misses { get; private set; }

        public HackPhase Phase { get; private set; }

        /// <summary>Kiedy zaczęła się obecna faza.</summary>
        public double PhaseStart { get; private set; }

        public int ZoneStart { get; private set; }

        public int ZoneSize { get; private set; }

        public bool IsFinished => Phase == HackPhase.Success || Phase == HackPhase.Failure;

        private double Speed => (9 + 2 * Math.Min(Cracked, 5)) * rules.Speed;

        /// <summary>Dokładne położenie znacznika: 0 to pierwsze pole, Width - 1 ostatnie.</summary>
        public double GetPointer(double now)
        {
            double distance = Math.Max(0, now - PhaseStart) * Speed % (2 * (Width - 1));
            return distance <= Width - 1 ? distance : 2 * (Width - 1) - distance;
        }

        /// <summary>Trasa znacznika w obecnej fazie: punkty (czas od początku fazy, położenie), między którymi ruch jest liniowy.</summary>
        public List<KeyValuePair<double, double>> GetPath()
        {
            List<KeyValuePair<double, double>> path = new List<KeyValuePair<double, double>> { new KeyValuePair<double, double>(0, 0) };

            if (Phase == HackPhase.Connecting)
            {
                path.Add(new KeyValuePair<double, double>(rules.ConnectTime, Width - 1));
                return path;
            }

            double pass = (Width - 1) / Speed;

            for (int i = 1; path[path.Count - 1].Key < rules.LockTime && i < MaxPathPoints; i++)
                path.Add(new KeyValuePair<double, double>(i * pass, i % 2 == 0 ? 0 : Width - 1));

            return path;
        }

        /// <summary>Przechodzi do następnej fazy, gdy minie jej czas.</summary>
        public void Update(double now)
        {
            double elapsed = now - PhaseStart;

            switch (Phase)
            {
                case HackPhase.Connecting when elapsed >= rules.ConnectTime:
                case HackPhase.Hit when elapsed >= PauseTime:
                case HackPhase.Miss when elapsed >= PauseTime:
                    StartLock(now);
                    break;

                case HackPhase.Playing when elapsed >= rules.LockTime:
                    AddMiss(now);
                    break;
            }
        }

        /// <param name="now">Aktualny czas.</param>
        /// <param name="delay">Opóźnienie łącza: gracz widział znacznik w miejscu sprzed tylu sekund.</param>
        public void Press(double now, double delay)
        {
            if (Phase == HackPhase.WaitingForKey)
            {
                SetPhase(HackPhase.Connecting, now);
                return;
            }

            // Naciśnięcia w przerwach nic nie robią, żeby podwójne kliknięcie nie było karane.
            if (Phase != HackPhase.Playing)
                return;

            if (now - PhaseStart >= rules.LockTime)
            {
                AddMiss(now);
                return;
            }

            double pointer = GetPointer(now - delay);

            // Porównujemy środek znacznika z brzegami zielonego pola i marginesem trudności.
            if (pointer < ZoneStart - 0.5 - rules.Margin || pointer > ZoneStart + ZoneSize - 0.5 + rules.Margin)
            {
                AddMiss(now);
                return;
            }

            Cracked++;
            SetPhase(Cracked >= Locks ? HackPhase.Success : HackPhase.Hit, now);
        }

        /// <summary>Łamie od razu wszystkie pozostałe zabezpieczenia.</summary>
        public void Finish(double now)
        {
            if (IsFinished)
                return;

            Cracked = Locks;
            SetPhase(HackPhase.Success, now);
        }

        private void AddMiss(double now)
        {
            Misses++;
            SetPhase(Misses >= MaxMisses ? HackPhase.Failure : HackPhase.Miss, now);
        }

        private void StartLock(double now)
        {
            ZoneSize = Math.Max(rules.MinZone, rules.FirstZone - Cracked);

            // Znacznik rusza z lewej strony, więc pole nie może być zaraz przy nim.
            ZoneStart = random.Next(6, Width - ZoneSize + 1);
            SetPhase(HackPhase.Playing, now);
        }

        private void SetPhase(HackPhase phase, double now)
        {
            Phase = phase;
            PhaseStart = now;
        }
    }
}
