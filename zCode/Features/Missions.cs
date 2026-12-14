using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Exiled.API.Features;
using zCore.Data;

namespace zCore.Features
{
    public enum MissionStat
    {
        Kills,
        ScpKills,
        Escapes,
        Wins,
        PlayMinutes,
        Hacks,
        CoinFlips,
    }

    public class Mission
    {
        public string Id { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public MissionStat Stat { get; set; }

        public int Goal { get; set; } = 1;

        public int Coins { get; set; }

        public int Xp { get; set; }
    }

    /// <summary>Codziennie losowane misje. Nagroda przychodzi sama, gdy gracz dobije do celu.</summary>
    public class Missions
    {
        private readonly Config config;
        private readonly ProfileStore profiles;
        private readonly LevelSystem levels;
        private readonly Wallet wallet;
        private readonly SkillTree skills;
        private readonly Random random = new Random();

        public Missions(Config config, ProfileStore profiles, LevelSystem levels, Wallet wallet, SkillTree skills)
        {
            this.config = config;
            this.profiles = profiles;
            this.levels = levels;
            this.wallet = wallet;
            this.skills = skills;
        }

        /// <summary>Profil bez zapisu mógłby losować misje od nowa po każdym wejściu, więc ich nie dostaje.</summary>
        public bool IsAvailable(PlayerProfile profile) => config.MissionsPerDay > 0 && profile.IsPersistent;

        /// <summary>Dzisiejsze misje razem z postępem. Misje usunięte z configu są pomijane.</summary>
        public List<KeyValuePair<Mission, MissionProgress>> GetToday(PlayerProfile profile, DateTime today)
        {
            if (!IsAvailable(profile))
                return new List<KeyValuePair<Mission, MissionProgress>>();

            string day = today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

            // Daty w tym formacie porównują się jak tekst. Cofnięcie zegara nie losuje nowych misji.
            if (string.CompareOrdinal(profile.MissionDay ?? string.Empty, day) < 0)
            {
                profile.MissionDay = day;
                profile.Missions = Draw().Select(m => new MissionProgress { Id = m.Id }).ToList();
                profile.IsDirty = true;
            }

            return profile.Missions
                .Select(p => new KeyValuePair<Mission, MissionProgress>(config.Missions.FirstOrDefault(m => m.Id == p.Id), p))
                .Where(p => p.Key != null)
                .ToList();
        }

        /// <summary>Dodaje postęp, wypłaca zCoiny i zwraca właśnie ukończone misje.</summary>
        public List<Mission> Advance(PlayerProfile profile, MissionStat stat, int amount, DateTime today, out bool allDone)
        {
            List<KeyValuePair<Mission, MissionProgress>> missions = GetToday(profile, today);
            List<Mission> completed = new List<Mission>();

            foreach (KeyValuePair<Mission, MissionProgress> pair in missions.Where(m => m.Key.Stat == stat && !m.Value.IsDone))
            {
                pair.Value.Progress += amount;
                profile.IsDirty = true;

                if (pair.Value.Progress < pair.Key.Goal)
                    continue;

                pair.Value.IsDone = true;
                profile.MissionsDone++;
                wallet.Change(profile, pair.Key.Coins, $"Misja: {pair.Key.Name}");
                completed.Add(pair.Key);
            }

            allDone = completed.Count > 0 && missions.All(m => m.Value.IsDone);

            if (allDone)
                wallet.Change(profile, config.MissionsBonus, "Wszystkie misje dnia");

            return completed;
        }

        public void Add(Player player, MissionStat stat, int amount = 1)
        {
            PlayerProfile profile = profiles.Get(player);

            if (profile == null)
                return;

            List<Mission> completed = Advance(profile, stat, amount, DateTime.Now, out bool allDone);

            foreach (Mission mission in completed)
            {
                Ui.Notify(player, Hints.Green, "MISJA WYKONANA", $"{mission.Name}  <color={Hints.Gold}>+{mission.Coins} zCoin</color>");
                levels.GiveXp(player, skills.AddPercent(profile, SkillEffect.MissionXp, mission.Xp), "misja");
            }

            if (allDone && config.MissionsBonus > 0)
                Ui.Notify(player, Hints.Gold, "WSZYSTKIE MISJE DNIA", $"Bonus: +{config.MissionsBonus} zCoin");

            if (completed.Count > 0)
                profiles.Save(profile);
        }

        /// <summary>Losuje misje, w miarę możliwości każdą innego rodzaju.</summary>
        private List<Mission> Draw()
        {
            List<Mission> shuffled = config.Missions
                .Where(m => m.Goal > 0 && (config.HackingEnabled || m.Stat != MissionStat.Hacks) && (config.CoinEnabled || m.Stat != MissionStat.CoinFlips))
                .OrderBy(m => random.Next())
                .ToList();

            List<Mission> different = shuffled.GroupBy(m => m.Stat).Select(g => g.First()).ToList();
            return different.Concat(shuffled.Except(different)).Take(config.MissionsPerDay).ToList();
        }
    }
}
