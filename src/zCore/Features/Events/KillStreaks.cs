using System.Collections.Generic;
using System.Linq;
using Exiled.API.Features;
using zCore.Data;

namespace zCore.Features
{
    /// <summary>Serie zabójstw bez śmierci. Liczą się tylko w obrębie jednego życia.</summary>
    public class KillStreaks
    {
        private readonly Config config;
        private readonly LevelSystem levels;
        private readonly Dictionary<string, int> streaks = new Dictionary<string, int>();

        public KillStreaks(Config config, LevelSystem levels)
        {
            this.config = config;
            this.levels = levels;
        }

        public int Get(string userId) => userId != null && streaks.TryGetValue(userId, out int streak) ? streak : 0;

        public void ResetRound() => streaks.Clear();

        /// <summary>Kończy serię i zwraca, ile wynosiła.</summary>
        public int End(string userId)
        {
            int streak = Get(userId);

            if (streak > 0)
                streaks.Remove(userId);

            return streak;
        }

        /// <summary>Dolicza zabójstwo i zwraca bonus XP, jeśli właśnie wbito próg (inaczej 0).</summary>
        public int Add(PlayerProfile profile)
        {
            int streak = Get(profile.UserId) + 1;
            streaks[profile.UserId] = streak;

            if (streak > profile.BestStreak)
            {
                profile.BestStreak = streak;
                profile.IsDirty = true;
            }

            return config.KillStreakRewards.TryGetValue(streak, out int xp) ? xp : 0;
        }

        public void OnKill(Player killer, PlayerProfile profile, Player victim, int victimStreak)
        {
            if (!config.KillStreaksEnabled)
                return;

            if (victimStreak > 0 && victimStreak >= config.KillStreakRewards.Keys.DefaultIfEmpty(int.MaxValue).Min())
            {
                levels.GiveXp(killer, config.KillStreakEndXp, "przerwana seria");
                Announce(killer, Overlay.Blue, "SERIA PRZERWANA", $"{Ui.Safe(killer.Nickname)} przerywa serię {victimStreak} zabójstw gracza {Ui.Safe(victim?.Nickname)}");
            }

            // SCP zabija z natury dużo, więc domyślnie nie ma serii.
            if (killer.IsScp && !config.KillStreakForScp)
                return;

            int bonus = Add(profile);

            if (bonus <= 0)
                return;

            int streak = Get(profile.UserId);
            levels.GiveXp(killer, bonus, $"seria {streak}");
            Announce(killer, Overlay.Red, $"SERIA {streak}", $"{Ui.Safe(killer.Nickname)} ma {streak} zabójstw z rzędu");
        }

        private void Announce(Player killer, string color, string title, string text)
        {
            foreach (Player player in Player.List)
            {
                if (player == killer || config.KillStreakAnnounce)
                    Overlay.Toast(player, color, title, text, 5f);
            }
        }
    }
}
