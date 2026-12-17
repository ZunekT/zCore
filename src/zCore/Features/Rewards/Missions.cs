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
        public event Action<PlayerProfile, int> Completed;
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
        public bool IsAvailable(PlayerProfile profile) => (config.MissionsPerDay > 0 || config.WeeklyCount > 0) && profile.IsPersistent;

        public static List<Mission> WeeklyDefaults() => new()
        {
            new() { Id = "w_time", Name = "Graj aktywnie przez 180 minut", Stat = MissionStat.PlayMinutes, Goal = 180, Coins = 16, Xp = 220 },
            new() { Id = "w_wins", Name = "Wygraj 8 rund", Stat = MissionStat.Wins, Goal = 8, Coins = 18, Xp = 240 },
            new() { Id = "w_hack", Name = "Ukończ 12 hakowań", Stat = MissionStat.Hacks, Goal = 12, Coins = 16, Xp = 200 },
            new() { Id = "w_exit", Name = "Ucieknij 4 razy", Stat = MissionStat.Escapes, Goal = 4, Coins = 18, Xp = 250 },
            new() { Id = "w_kills", Name = "Pokonaj 35 przeciwników", Stat = MissionStat.Kills, Goal = 35, Coins = 16, Xp = 230 },
            new() { Id = "w_coin", Name = "Rzuć monetą 18 razy", Stat = MissionStat.CoinFlips, Goal = 18, Coins = 14, Xp = 200 },
        };

        public static DateTime Monday(DateTime date) => date.Date.AddDays(-((int)date.DayOfWeek + 6) % 7);
        public List<KeyValuePair<Mission, MissionProgress>> GetToday(PlayerProfile profile, DateTime today, bool weekly = false)
        {
            int count = weekly ? config.WeeklyCount : config.MissionsPerDay;
            if (!profile.IsPersistent || count <= 0) return new();
            var catalog = weekly ? config.WeeklyMissions : config.Missions;
            string key = (weekly ? Monday(today) : today).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            if (string.CompareOrdinal(weekly ? profile.MissionWeek : profile.MissionDay, key) < 0)
            {
                var drawn = Draw(catalog, count).Select(m => new MissionProgress { Id = m.Id }).ToList();
                if (weekly) { profile.MissionWeek = key; profile.Weekly = drawn; }
                else { profile.MissionDay = key; profile.Missions = drawn; }
                profile.IsDirty = true;
            }

            return (weekly ? profile.Weekly : profile.Missions)
                .Select(p => new KeyValuePair<Mission, MissionProgress>(catalog.FirstOrDefault(m => m.Id == p.Id), p))
                .Where(p => p.Key != null)
                .ToList();
        }

        /// <summary>Dodaje postęp, wypłaca zCoiny i zwraca właśnie ukończone misje.</summary>
        public List<Mission> Advance(PlayerProfile profile, MissionStat stat, int amount, DateTime today, out bool allDone, bool weekly = false)
        {
            List<KeyValuePair<Mission, MissionProgress>> missions = GetToday(profile, today, weekly);
            List<Mission> completed = new List<Mission>();

            foreach (KeyValuePair<Mission, MissionProgress> pair in missions.Where(m => m.Key.Stat == stat && !m.Value.IsDone))
            {
                pair.Value.Progress += amount;
                profile.IsDirty = true;

                if (pair.Value.Progress < pair.Key.Goal)
                    continue;

                pair.Value.IsDone = true;
                profile.MissionsDone++;
                wallet.Change(profile, config.Reward(pair.Key.Coins), $"Misja: {pair.Key.Name}");
                completed.Add(pair.Key);
            }

            allDone = completed.Count > 0 && missions.All(m => m.Value.IsDone);

            if (allDone)
                wallet.Change(profile, config.Reward(weekly ? config.WeeklyBonus : config.MissionsBonus), weekly ? "Misje tygodnia" : "Misje dnia");

            return completed;
        }

        public void Add(Player player, MissionStat stat, int amount = 1)
        {
            if (Plugin.Instance?.Staff?.On("missions", player) == false) return;
            PlayerProfile profile = profiles.Get(player);

            if (profile == null)
                return;

            var now = DateTime.Now;
            Grant(player, profile, stat, amount, now, false);
            Grant(player, profile, stat, amount, now, true);
        }

        private void Grant(Player player, PlayerProfile profile, MissionStat stat, int amount, DateTime now, bool weekly)
        {
            List<Mission> completed = Advance(profile, stat, amount, now, out bool allDone, weekly);
            int bonus = config.Reward(weekly ? config.WeeklyBonus : config.MissionsBonus);

            foreach (Mission mission in completed)
            {
                Ui.Notify(player, Overlay.Green, "MISJA WYKONANA", $"{mission.Name}  <color={Overlay.Gold}>+{config.Reward(mission.Coins)} zCoin</color>");
                levels.GiveXp(player, skills.AddPercent(profile, SkillEffect.MissionXp, mission.Xp), "misja");
            }

            if (allDone && bonus > 0)
                Ui.Notify(player, Overlay.Gold, weekly ? "MISJE TYGODNIA" : "MISJE DNIA", $"Bonus: +{bonus} zCoin");

            if (completed.Count > 0)
            {
                Completed?.Invoke(profile, completed.Count);
                profiles.Save(profile);
            }
        }

        /// <summary>Losuje misje, w miarę możliwości każdą innego rodzaju.</summary>
        private List<Mission> Draw(List<Mission> catalog, int count)
        {
            List<Mission> shuffled = catalog
                .Where(m => m.Goal > 0 && (config.HackingEnabled || m.Stat != MissionStat.Hacks) && (config.CoinEnabled || m.Stat != MissionStat.CoinFlips))
                .OrderBy(m => random.Next())
                .ToList();

            List<Mission> different = shuffled.GroupBy(m => m.Stat).Select(g => g.First()).ToList();
            return different.Concat(shuffled.Except(different)).Take(count).ToList();
        }
    }
}
