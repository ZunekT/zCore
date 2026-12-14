using System;
using System.IO;
using System.Linq;
using Exiled.API.Features;
using zCore.Data;

namespace zCore.Features
{
    /// <summary>Jedyne miejsce, w którym zmienia się stan zCoinów. Dzięki temu każda zmiana trafia do historii.</summary>
    public class Wallet
    {
        internal event Action<long> Flow;
        internal event Action<long> Fee;
        public event Action<PlayerProfile, long> Changed;
        private const int HistoryLength = 20;

        private readonly string logDirectory;

        public Wallet(string logDirectory)
        {
            this.logDirectory = logDirectory;
            Directory.CreateDirectory(logDirectory);
        }

        /// <summary>Zmienia stan konta (nie schodzi poniżej zera) i zwraca faktyczną zmianę.</summary>
        public long Change(PlayerProfile profile, long delta, string description)
        {
            long before = profile.Coins;
            profile.Coins = delta > 0 && before > long.MaxValue - delta ? long.MaxValue : Math.Max(0, before + delta);
            long change = profile.Coins - before;

            if (change == 0)
                return 0;

            profile.IsDirty = true;
            profile.History.Add($"{DateTime.Now:yyyy-MM-dd HH:mm} | {change:+0;-0} | {description}");

            if (profile.History.Count > HistoryLength)
                profile.History.RemoveRange(0, profile.History.Count - HistoryLength);

            if (profile.IsPersistent) Flow?.Invoke(change);
            Publish(profile, change, description);
            return change;
        }

        private void Publish(PlayerProfile profile, long change, string description)
        {
            // Graczy z Do Not Track nie zapisujemy na dysku, więc także w logu.
            if (profile.IsPersistent)
                WriteLog($"{DateTime.Now:yyyy-MM-dd HH:mm:ss} | {profile.UserId} | {profile.Nickname} | {change:+0;-0} | stan: {profile.Coins} | {description}");

            Changed?.Invoke(profile, change);
        }

        // Przed zatwierdzeniem nie ogłaszamy zmian ani nie dopisujemy ich do logu.
        internal bool Settle(ProfileStore store, string description, string sideFile, string yaml,
            params (PlayerProfile Profile, long Delta)[] entries)
        {
            if (entries.Any(e => e.Profile == null || !e.Profile.IsPersistent ||
                e.Delta < -e.Profile.Coins || e.Delta > long.MaxValue - e.Profile.Coins)) return false;
            var before = entries.Select(e => (e.Profile, e.Profile.Coins, History: e.Profile.History.ToList())).ToList();
            foreach (var entry in entries)
            {
                var p = entry.Profile;
                p.Coins += entry.Delta;
                p.History.Add($"{DateTime.Now:yyyy-MM-dd HH:mm} | {entry.Delta:+0;-0} | {description}");
                if (p.History.Count > HistoryLength) p.History.RemoveAt(0);
            }
            if (!store.Commit(entries.Select(e => e.Profile).ToArray(), sideFile, yaml))
            {
                foreach (var old in before)
                {
                    old.Profile.Coins = old.Coins;
                    old.Profile.History = old.History;
                }
                return false;
            }
            // Rozliczenia między kontami zmieniają podaż tylko o podatek.
            // Pula loterii jest depozytem. Podatek raportuje loteria przy wypłacie.
            if (sideFile != "lottery.yml")
            {
                if (entries.Length == 1) Flow?.Invoke(entries[0].Delta);
                else Fee?.Invoke(-entries.Sum(e => e.Delta));
            }
            foreach (var e in entries) Publish(e.Profile, e.Delta, description);
            return true;
        }

        private void WriteLog(string line)
        {
            try
            {
                File.AppendAllText(Path.Combine(logDirectory, $"{DateTime.Now:yyyy-MM}.log"), line + Environment.NewLine);
            }
            catch (Exception e)
            {
                Log.Error($"Nie udało się zapisać historii transakcji: {e.Message} | {line}");
            }
        }
    }
}
