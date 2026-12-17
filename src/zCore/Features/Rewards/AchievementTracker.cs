using System.Collections.Generic;
using System.Linq;
using Exiled.API.Features;
using zCore.Data;

namespace zCore.Features
{
    public enum AchievementStat
    {
        Kills,
        ScpKills,
        Deaths,
        Escapes,
        Wins,
        PlayMinutes,
        Level,
        Prestige,
        Hacks,
        CoinFlips,
        MythicCoins,
        BestStreak,
        Rounds,
        Missions,
        DailyStreak,
        Crates,
        Purchases,
        SkillPoints,
        Ultimates,
        UpgradedCoins,
    }

    /// <summary>Jedno osiągnięcie, które po każdym zdobytym poziomie ewoluuje w trudniejsze.</summary>
    public class Achievement
    {
        public string Id { get; set; } = string.Empty;

        public AchievementStat Stat { get; set; }

        /// <summary>Poziomy od najłatwiejszego.</summary>
        public List<AchievementTier> Tiers { get; set; } = new List<AchievementTier>();

        /// <summary>Pod tym kluczem profil pamięta zdobyty poziom. Pasuje do id osiągnięć sprzed wersji 1.7, np. kills_100.</summary>
        public string GetKey(AchievementTier tier) => $"{Id}_{tier.Goal}";
    }

    public class AchievementTier
    {
        public string Name { get; set; } = string.Empty;

        public int Goal { get; set; }

        public int Reward { get; set; }
    }

    public class UnlockedAchievement
    {
        public Achievement Achievement { get; set; }

        /// <summary>Najwyższy z właśnie zdobytych poziomów.</summary>
        public AchievementTier Tier { get; set; }

        public int TierNumber { get; set; }

        /// <summary>Nagroda za wszystkie właśnie zdobyte poziomy.</summary>
        public long Reward { get; set; }
    }

    public class AchievementTracker
    {
        private readonly Config config;
        private readonly ProfileStore profiles;
        private readonly Wallet wallet;
        private readonly SkillTree skills;

        public AchievementTracker(Config config, ProfileStore profiles, Wallet wallet, SkillTree skills)
        {
            this.config = config;
            this.profiles = profiles;
            this.wallet = wallet;
            this.skills = skills;
        }

        public int TotalTiers => config.AchievementPaths.Sum(a => a.Tiers.Count);

        public int GetUnlockedTiers(PlayerProfile profile) => config.AchievementPaths.Sum(a => GetTierNumber(profile, a));

        /// <summary>Ile poziomów osiągnięcia ma gracz.</summary>
        public int GetTierNumber(PlayerProfile profile, Achievement achievement) =>
            achievement.Tiers.Count(t => profile.Achievements.Contains(achievement.GetKey(t)));

        public int GetProgress(PlayerProfile profile, AchievementStat stat)
        {
            switch (stat)
            {
                case AchievementStat.Kills: return profile.Kills;
                case AchievementStat.ScpKills: return profile.ScpKills;
                case AchievementStat.Deaths: return profile.Deaths;
                case AchievementStat.Escapes: return profile.Escapes;
                case AchievementStat.Wins: return profile.Wins;
                case AchievementStat.PlayMinutes: return profile.PlayMinutes;
                case AchievementStat.Level: return profile.Prestige > 0 ? config.MaxLevel : profile.Level;
                case AchievementStat.Prestige: return profile.Prestige;
                case AchievementStat.Hacks: return profile.Hacks;
                case AchievementStat.CoinFlips: return profile.CoinFlips;
                case AchievementStat.MythicCoins: return profile.MythicCoins;
                case AchievementStat.BestStreak: return profile.BestStreak;
                case AchievementStat.Rounds: return profile.RoundsPlayed;
                case AchievementStat.Missions: return profile.MissionsDone;
                case AchievementStat.DailyStreak: return profile.BestDailyStreak;
                case AchievementStat.Crates: return profile.CratesOpened;
                case AchievementStat.Purchases: return profile.ItemsBought;
                case AchievementStat.SkillPoints: return skills.GetSpent(profile);
                case AchievementStat.Ultimates: return profile.UltimatesUsed;
                case AchievementStat.UpgradedCoins: return profile.UpgradedCoins;
                default: return 0;
            }
        }

        /// <summary>Przyznaje wszystkie nowo spełnione poziomy. Kilka poziomów jednego osiągnięcia zwraca jako jeden wpis.</summary>
        public List<UnlockedAchievement> Unlock(PlayerProfile profile)
        {
            List<UnlockedAchievement> unlocked = new List<UnlockedAchievement>();

            foreach (Achievement achievement in config.AchievementPaths)
            {
                int progress = GetProgress(profile, achievement.Stat);
                List<AchievementTier> tiers = achievement.Tiers.Where(t => progress >= t.Goal && !profile.Achievements.Contains(achievement.GetKey(t))).ToList();

                if (tiers.Count == 0)
                    continue;

                long reward = 0;

                foreach (AchievementTier tier in tiers)
                {
                    profile.Achievements.Add(achievement.GetKey(tier));
                    reward += wallet.Change(profile, config.Reward(tier.Reward), $"Osiągnięcie: {tier.Name}");
                }

                unlocked.Add(new UnlockedAchievement
                {
                    Achievement = achievement,
                    Tier = tiers.OrderBy(t => t.Goal).Last(),
                    TierNumber = GetTierNumber(profile, achievement),
                    Reward = reward,
                });
            }

            if (unlocked.Count > 0)
            {
                profile.IsDirty = true;
                profiles.Save(profile);
            }

            return unlocked;
        }

        public void Check(Player player)
        {
            PlayerProfile profile = profiles.Get(player);

            if (profile == null)
                return;

            var api = profiles.Extensions;
            if (profile.IsPersistent && api != null)
                foreach (var entry in api.Achievements.Items)
                    if (api.UnlockAchievement(profile, player, entry))
                        Ui.Notify(player, Overlay.Gold, "OSIĄGNIĘCIE", $"{Ui.Safe(entry.Name)}  +{entry.Coins} zCoin");

            foreach (UnlockedAchievement unlocked in Unlock(profile))
            {
                string title = unlocked.TierNumber > 1 ? "OSIĄGNIĘCIE EWOLUOWAŁO" : "OSIĄGNIĘCIE";
                Ui.Notify(player, Overlay.Gold, title, $"{unlocked.Tier.Name} ({unlocked.TierNumber}/{unlocked.Achievement.Tiers.Count})  <color={Overlay.Green}>+{unlocked.Reward} zCoin</color>");
            }
        }
    }
}
