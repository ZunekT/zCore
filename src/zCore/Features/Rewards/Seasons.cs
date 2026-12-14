using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Exiled.API.Features;
using YamlDotNet.Serialization;
using zCore.Data;

namespace zCore.Features
{
    /// <summary>
    /// Sezony: po ustalonej liczbie dni ranking sezonu i battle pass ruszają od zera, a najlepsi dostają zCoiny.
    /// Zwykły LVL, zCoiny i ulepszenia zostają.
    /// </summary>
    public class Seasons
    {
        private readonly Config config;
        private readonly string path;
        private readonly ProfileStore profiles;
        private readonly Wallet wallet;
        private readonly BattlePass pass;
        private State state;

        public Seasons(Config config, string path, ProfileStore profiles, Wallet wallet, BattlePass pass)
        {
            this.config = config;
            this.path = path;
            this.profiles = profiles;
            this.wallet = wallet;
            this.pass = pass;

            Load();
            profiles.Season = Number;
            profiles.Loaded += Sync;
        }

        public int Number => state.Number;

        public bool HasEnd => config.SeasonDays > 0;

        public TimeSpan TimeLeft
        {
            get
            {
                TimeSpan left = new DateTime(state.StartedAtUtcTicks, DateTimeKind.Utc).AddDays(config.SeasonDays) - DateTime.UtcNow;
                return left > TimeSpan.Zero ? left : TimeSpan.Zero;
            }
        }

        public string TimeLeftText => !HasEnd ? "bez daty końca"
            : TimeLeft.TotalDays >= 1 ? $"zostało {(int)TimeLeft.TotalDays} dni"
            : TimeLeft > TimeSpan.Zero ? $"zostało {Math.Max(1, (int)TimeLeft.TotalHours)} h"
            : "kończy się po tej rundzie";

        /// <summary>Wywoływane między rundami, żeby sezon nie zmienił się graczom w trakcie gry.</summary>
        public void CheckEnd()
        {
            if (HasEnd && TimeLeft <= TimeSpan.Zero)
                End();
        }

        /// <summary>Kończy sezon, nagradza najlepszych i zaczyna następny.</summary>
        public void End()
        {
            List<RankingEntry> ranking = profiles.GetRanking(RankingType.Season);
            int finished = Number;

            // Nowy sezon jest zapisywany przed nagrodami, żeby awaria w trakcie nie wypłaciła ich drugi raz.
            state = new State { Number = finished + 1, StartedAtUtcTicks = DateTime.UtcNow.Ticks };
            Save();
            profiles.Season = Number;

            for (int i = 0; i < ranking.Count; i++)
            {
                if (config.SeasonRewards.TryGetValue(i + 1, out int reward))
                    Reward(ranking[i], finished, i + 1, config.Reward(reward));
            }

            foreach (PlayerProfile profile in profiles.LoadedProfiles)
                Sync(profile);

            profiles.SaveAll();
            Log.Info($"Sezon {finished} zakończony. Zaczyna się sezon {Number}.");
        }

        /// <summary>Przenosi profil do obecnego sezonu, jeśli pochodzi z wcześniejszego.</summary>
        public void Sync(PlayerProfile profile)
        {
            if (profile.Season == Number)
                return;

            if (profile.Season > 0)
                pass.GiveLeftovers(profile);

            profile.Season = Number;
            profile.SeasonXp = 0;
            profile.HasPremiumPass = false;
            profile.ClaimedRewards.Clear();
            profile.IsDirty = true;
        }

        private void Reward(RankingEntry entry, int season, int place, int reward)
        {
            bool wasLoaded = profiles.IsLoaded(entry.UserId);
            PlayerProfile profile = profiles.Get(entry.UserId, entry.Nickname, false);

            if (profile.IsPersistent)
            {
                wallet.Change(profile, reward, $"Sezon {season}, miejsce {place}");
                profile.Notices.Add($"Sezon {season} zakończony! Miejsce {place} daje Ci {reward} zCoin.");
                profiles.Save(profile);
            }

            if (!wasLoaded)
                profiles.Unload(entry.UserId);
        }

        private void Load()
        {
            if (File.Exists(path))
            {
                try
                {
                    state = new DeserializerBuilder().Build().Deserialize<State>(File.ReadAllText(path));
                }
                catch (Exception e)
                {
                    Log.Error($"Nie udało się odczytać sezonu z {path}: {e.Message}");
                }
            }

            if (state != null && state.Number > 0)
                return;

            // Numer z profili, żeby zgubiony plik nie wyzerował graczom trwającego sezonu.
            state = new State { Number = Math.Max(1, profiles.GetHighestSeason()), StartedAtUtcTicks = DateTime.UtcNow.Ticks };
            Save();
        }

        private void Save()
        {
            try
            {
                AtomicFile.Write(path, new SerializerBuilder().Build().Serialize(state));
            }
            catch (Exception e)
            {
                Log.Error($"Nie udało się zapisać sezonu: {e.Message}");
            }
        }

        public class State
        {
            public int Number { get; set; }

            public long StartedAtUtcTicks { get; set; }
        }
    }
}
