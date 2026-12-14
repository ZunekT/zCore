using System;
using System.Globalization;
using zCore.Data;

namespace zCore.Features
{
    public class DailyReward
    {
        private const string DateFormat = "yyyy-MM-dd";

        private readonly Config config;
        private readonly ProfileStore profiles;
        private readonly LevelSystem levels;
        private readonly Wallet wallet;
        private readonly SkillTree skills;

        public DailyReward(Config config, ProfileStore profiles, LevelSystem levels, Wallet wallet, SkillTree skills)
        {
            this.config = config;
            this.profiles = profiles;
            this.levels = levels;
            this.wallet = wallet;
            this.skills = skills;
        }

        public long GetReward(PlayerProfile profile, int streak)
        {
            int day = Math.Max(1, Math.Min(streak, config.DailyMaxStreak));
            return config.Reward(config.DailyReward + (day - 1) * config.DailyStreakBonus) + skills.GetBonus(profile, SkillEffect.DailyCoins);
        }

        public bool CanClaim(PlayerProfile profile, DateTime today) =>
            profile.IsPersistent && levels.MeetsLevel(profile, config.DailyRequiredLevel) && !WasClaimed(profile, today);

        public bool TryClaim(PlayerProfile profile, DateTime today, out long reward, out string error)
        {
            reward = 0;
            error = null;

            if (!profile.IsPersistent)
                error = "Twój profil nie jest zapisywany (Do Not Track), więc nagroda dzienna jest niedostępna.";
            else if (!levels.MeetsLevel(profile, config.DailyRequiredLevel))
                error = $"Nagroda dzienna jest dostępna od {config.DailyRequiredLevel} LVL.";
            else if (WasClaimed(profile, today))
                error = "Dzisiejsza nagroda jest już odebrana. Wróć jutro!";

            if (error != null)
                return false;

            bool keepsStreak = GetLastClaim(profile) == today.Date.AddDays(-1);
            profile.DailyStreak = keepsStreak ? profile.DailyStreak + 1 : 1;
            profile.BestDailyStreak = Math.Max(profile.BestDailyStreak, profile.DailyStreak);
            profile.LastDaily = today.ToString(DateFormat, CultureInfo.InvariantCulture);
            profile.IsDirty = true;

            reward = wallet.Change(profile, GetReward(profile, profile.DailyStreak), $"Nagroda dzienna (dzień {profile.DailyStreak})");
            profiles.Save(profile);
            return true;
        }

        // ">=" zamiast "==", żeby cofnięcie zegara nie pozwoliło odebrać nagrody drugi raz.
        private static bool WasClaimed(PlayerProfile profile, DateTime today) => GetLastClaim(profile) >= today.Date;

        private static DateTime? GetLastClaim(PlayerProfile profile) =>
            DateTime.TryParseExact(profile.LastDaily, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime date)
                ? date
                : (DateTime?)null;
    }
}
