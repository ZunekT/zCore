using System;
using Exiled.API.Features;
using zCore.Data;

namespace zCore.Features
{
    public class LevelSystem
    {
        private readonly Config config;
        private readonly ProfileStore profiles;
        private readonly Wallet wallet;
        private readonly XpEvent xpEvent;

        public LevelSystem(Config config, ProfileStore profiles, Wallet wallet, XpEvent xpEvent)
        {
            this.config = config;
            this.profiles = profiles;
            this.wallet = wallet;
            this.xpEvent = xpEvent;
        }

        /// <summary>Wywoływane przy każdym XP zdobytym grą, także na maksymalnym LVL.</summary>
        public event Action<Player, PlayerProfile, long> Earned;

        /// <summary>Mnożnik z eventu rundy.</summary>
        public double RoundMultiplier { get; set; } = 1;

        public Func<PlayerProfile, bool> ReturnBonus { get; set; } = _ => false;

        public Func<PlayerProfile, int> GetXpBonus { get; set; } = profile => 0;

        /// <summary>Wszystkie punkty umiejętności gracza, razem z wydanymi. Prestiż ich nie zabiera.</summary>
        public int GetSkillPoints(PlayerProfile profile)
        {
            if (config.SkillPointInterval <= 0)
                return 0;

            return (profile.Prestige * config.MaxLevel + profile.Level) / config.SkillPointInterval + profile.BonusSkillPoints;
        }

        /// <summary>XP potrzebne, żeby awansować z podanego poziomu na następny.</summary>
        public long GetRequiredXp(int level) =>
            Math.Max(1, (long)Math.Ceiling(config.BaseXp * Math.Pow(level, config.XpGrowth)));

        public bool IsMaxLevel(PlayerProfile profile) => profile.Level >= config.MaxLevel;

        /// <summary>Wymagania poziomu są zawsze spełnione po prestiżu, bo prestiż zeruje LVL.</summary>
        public bool MeetsLevel(PlayerProfile profile, int level) => profile.Prestige > 0 || profile.Level >= level;

        /// <summary>Nagroda w zCoinach za osiągnięcie poziomu (0, jeśli to nie checkpoint).</summary>
        public long GetCheckpointReward(int level)
        {
            if (config.CheckpointInterval <= 0 || level % config.CheckpointInterval != 0)
                return 0;

            return Math.Min(config.CheckpointCap, (long)(level / config.CheckpointInterval) * config.Reward(config.CheckpointReward));
        }

        /// <summary>XP po uwzględnieniu prestiżu, umiejętności i eventów.</summary>
        public long ApplyBonuses(PlayerProfile profile, int amount) =>
            (long)Math.Round(amount * (config.GameplayXpPercent / 100.0) * (ReturnBonus(profile) ? 2 : 1) * (1 + (profile.Prestige * config.PrestigeXpBonusPercent + GetXpBonus(profile)) / 100.0) * xpEvent.Multiplier * RoundMultiplier);

        /// <summary>Dodaje XP do profilu i zwraca zCoiny zdobyte na checkpointach. Zero tylko przelicza LVL, np. po zmianie wymagań w configu.</summary>
        public long ApplyXp(PlayerProfile profile, long amount)
        {
            TryApplyXp(profile, amount, "bezpośrednie XP", out long reward);
            return reward;
        }

        internal bool TryApplyXp(PlayerProfile profile, long amount, string reason, out long reward)
        {
            reward = 0;
            if (amount > 0 && profiles.Extensions?.CanGrant(profile, amount, reason) == false) return false;
            reward = ApplyApprovedXp(profile, amount);
            return true;
        }

        private long ApplyApprovedXp(PlayerProfile profile, long amount)
        {
            if (amount < 0 || IsMaxLevel(profile))
                return 0;

            long total = 0;
            profile.Xp += amount;

            while (!IsMaxLevel(profile) && profile.Xp >= GetRequiredXp(profile.Level))
            {
                profile.Xp -= GetRequiredXp(profile.Level);
                profile.Level++;

                long reward = GetCheckpointReward(profile.Level);

                if (reward > 0)
                    total += wallet.Change(profile, reward, $"Checkpoint {profile.Level} LVL");
            }

            if (IsMaxLevel(profile))
                profile.Xp = 0;

            profile.IsDirty = true;
            return total;
        }

        public bool GiveXp(Player player, int amount, string reason, bool withBonuses = true)
        {
            PlayerProfile profile = profiles.Get(player);

            if (profile == null || amount <= 0 || profiles.Extensions?.CanGrant(profile, amount, reason) == false)
                return false;

            long gained = withBonuses ? ApplyBonuses(profile, amount) : amount;

            // XP od administracji i z nagród nie nabija battle passa ani rankingu sezonu.
            if (withBonuses)
                Earned?.Invoke(player, profile, gained);

            if (IsMaxLevel(profile))
                return true;

            int oldLevel = profile.Level;
            int oldPoints = GetSkillPoints(profile);
            long reward = ApplyApprovedXp(profile, gained);

            if (profile.Level > oldLevel)
            {
                int points = GetSkillPoints(profile) - oldPoints;
                string pointsText = points > 0 ? $"  +{points} pkt umiejętności" : string.Empty;

                // Awans ma własny baner na środku ekranu. Wpis trafia też do tabletu i konsoli.
                Overlay.LevelUp(player, profile.Level, profile.Prestige, points, Plugin.Instance?.Skills?.GetFree(profile) ?? 0);
                Wardrobe.Animate(config, profile, player, $"LVL {profile.Level}");
                Ui.Remember(player, Overlay.Gold, "AWANS", $"Masz teraz {profile.Level} LVL{pointsText}");

                if (reward > 0)
                    Ui.Notify(player, Overlay.Green, "CHECKPOINT", $"+{reward} zCoin");

                if (IsMaxLevel(profile) && profile.Prestige < config.MaxPrestige)
                    Ui.Notify(player, Overlay.Purple, "MAKSYMALNY LVL", "Wpisz w konsoli .prestiz");

                profiles.Save(profile);
            }
            else if (config.ShowXpHints)
            {
                Overlay.AddFeed(player, Overlay.Blue, $"+{gained} XP", reason);
            }
            return true;
        }

        public bool TryPrestige(PlayerProfile profile, out string error)
        {
            error = null;

            if (profile.Prestige >= config.MaxPrestige)
                error = $"Masz już najwyższy prestiż ({profile.Prestige}).";
            else if (!IsMaxLevel(profile))
                error = $"Prestiż wymaga {config.MaxLevel} LVL. Masz {profile.Level}.";

            if (error != null)
                return false;

            profile.Prestige++;
            profile.Level = 1;
            profile.Xp = 0;
            profiles.Save(profile);
            return true;
        }

        /// <summary>Pokazuje prestiż jako rangę, ale tylko graczom bez rangi serwerowej i globalnej.</summary>
        public void UpdateBadge(Player player)
        {
            PlayerProfile profile = profiles.Get(player);

            if (!config.ShowPrestigeBadge || profile == null || profile.Prestige <= 0 || player.Group != null || player.GlobalBadge != null)
                return;

            player.RankName = $"Prestiż {profile.Prestige}";
            player.RankColor = config.PrestigeBadgeColor;
        }
    }
}
