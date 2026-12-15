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
        private readonly ISerializer writer = new SerializerBuilder().Build();
        private State state;
        public int PendingCount => state.Pending.Count;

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
            Resume();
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
            Resume();
            if (PendingCount == 0 && HasEnd && TimeLeft <= TimeSpan.Zero)
                TryEnd();
        }

        /// <summary>Kończy sezon, nagradza najlepszych i zaczyna następny.</summary>
        public void End() => TryEnd();

        public bool TryEnd()
        {
            if (PendingCount > 0) return false;
            var ranking = profiles.GetRanking(RankingType.Season);
            int finished = Number;
            var next = new State { Number = checked(finished + 1), StartedAtUtcTicks = DateTime.UtcNow.Ticks };
            for (int i = 0; i < ranking.Count; i++)
            {
                if (!config.SeasonRewards.TryGetValue(i + 1, out int reward) || config.Reward(reward) <= 0) continue;
                next.Pending.Add(new Award
                {
                    UserId = ranking[i].UserId, Nickname = ranking[i].Nickname,
                    Place = i + 1, Coins = config.Reward(reward)
                });
            }

            // Poprzedni dziennik może zawierać jeszcze sezon. Zakończ go przed zapisem nowego.
            try
            {
                profiles.Recover();
                AtomicFile.Write(path, writer.Serialize(next));
            }
            catch (Exception e)
            {
                Log.Error($"Nie zmieniono sezonu. Błąd zapisu listy wypłat: {e.Message}");
                return false;
            }

            state = next;
            profiles.Season = Number;
            foreach (var profile in profiles.LoadedProfiles) Sync(profile);
            Resume();
            profiles.SaveAll();
            Log.Info($"Sezon {finished} zakończony. Zaczyna się sezon {Number}. Oczekujące wypłaty: {PendingCount}.");
            return true;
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

        // Saldo, komunikat i usunięcie wypłaty z listy są w tej samej transakcji.
        internal void Resume()
        {
            if (PendingCount == 0) return;
            foreach (var award in state.Pending.ToArray())
            {
                var cached = profiles.Cached(award.UserId);
                if (cached != null && !cached.IsPersistent) continue;
                var profile = cached ?? profiles.Get(award.UserId, award.Nickname, false);
                try
                {
                    if (!profile.IsPersistent) continue;
                    string reason = $"Sezon {Number - 1}, miejsce {award.Place}";
                    var next = new State
                    {
                        Number = Number, StartedAtUtcTicks = state.StartedAtUtcTicks,
                        Pending = state.Pending.Where(x => x != award).ToList()
                    };
                    string yaml = writer.Serialize(next);
                    profile.Notices.Add($"{reason} • przyznano {award.Coins} zCoin.");
                    if (!wallet.Settle(profiles, reason, "season.yml", yaml, (profile, award.Coins)))
                    {
                        profile.Notices.RemoveAt(profile.Notices.Count - 1);
                        continue;
                    }
                    state = next;
                }
                finally
                {
                    if (cached == null) profiles.Unload(award.UserId);
                }
            }
        }

        private void Load()
        {
            if (File.Exists(path))
            {
                state = new DeserializerBuilder().Build().Deserialize<State>(File.ReadAllText(path));
                if (state == null || state.Number < 1 || state.Pending == null ||
                    state.Pending.Any(x => x == null || string.IsNullOrEmpty(x.UserId) || x.Place < 1 || x.Coins < 0) ||
                    state.Pending.GroupBy(x => x.UserId).Any(g => g.Count() > 1))
                    throw new InvalidDataException("Nieprawidłowy stan sezonu. Zachowano plik " + path);
                return;
            }
            state = new State { Number = Math.Max(1, profiles.GetHighestSeason()), StartedAtUtcTicks = DateTime.UtcNow.Ticks };
            AtomicFile.Write(path, writer.Serialize(state));
        }

        public class Award
        {
            public string UserId { get; set; }
            public string Nickname { get; set; }
            public int Place { get; set; }
            public int Coins { get; set; }
        }

        public class State
        {
            public int Number { get; set; }
            public long StartedAtUtcTicks { get; set; }
            public List<Award> Pending { get; set; } = new();
        }
    }
}
