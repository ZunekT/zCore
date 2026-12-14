using System;
using System.IO;
using Exiled.API.Features;
using zCore.Data;

namespace zCore.Features
{
    /// <summary>Jedyne miejsce, w którym zmienia się stan zCoinów. Dzięki temu każda zmiana trafia do historii.</summary>
    public class Wallet
    {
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
            profile.Coins = Math.Max(0, before + delta);
            long change = profile.Coins - before;

            if (change == 0)
                return 0;

            profile.IsDirty = true;
            profile.History.Add($"{DateTime.Now:yyyy-MM-dd HH:mm} | {change:+0;-0} | {description}");

            if (profile.History.Count > HistoryLength)
                profile.History.RemoveRange(0, profile.History.Count - HistoryLength);

            // Graczy z Do Not Track nie zapisujemy na dysku, więc także w logu.
            if (profile.IsPersistent)
                WriteLog($"{DateTime.Now:yyyy-MM-dd HH:mm:ss} | {profile.UserId} | {profile.Nickname} | {change:+0;-0} | stan: {profile.Coins} | {description}");

            return change;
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
