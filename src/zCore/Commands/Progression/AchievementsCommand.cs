using System;
using System.Collections.Generic;
using System.Linq;
using CommandSystem;
using Exiled.API.Features;
using zCore.Data;
using zCore.Features;

namespace zCore.Commands
{
    [CommandHandler(typeof(ClientCommandHandler))]
    public class AchievementsCommand : PlayerCommand
    {
        public override string Command => "osiagniecia";

        public override string[] Aliases => new[] { "osiągnięcia", "achievements" };

        public override string Description => "Pokazuje osiągnięcia i postęp.";

        protected override bool Run(Plugin plugin, Player player, PlayerProfile profile, ArraySegment<string> arguments, out string response)
        {
            AchievementTracker tracker = plugin.Achievements;
            List<string> lines = new List<string>
            {
                Ui.Title($"OSIĄGNIĘCIA {tracker.GetUnlockedTiers(profile)}/{tracker.TotalTiers}"),
                $"  {Ui.Muted("Każde osiągnięcie po zdobyciu ewoluuje w trudniejsze.")}",
            };

            foreach (Achievement achievement in plugin.Config.AchievementPaths)
                lines.Add(Format(tracker, profile, achievement));

            if (plugin.Config.SecretsEnabled)
            {
                lines.Add(Ui.Section($"Sekrety  {profile.Secrets.Count}/{RoundReport.Secrets.Count}"));
                foreach (var entry in RoundReport.Secrets)
                    lines.Add(profile.Secrets.Contains(entry.Key) ? Ui.Good("  ✓ " + entry.Value) : Ui.Muted("  ?  ?  ?"));
            }

            response = string.Join("\n", lines);
            return true;
        }

        private static string Format(AchievementTracker tracker, PlayerProfile profile, Achievement achievement)
        {
            List<AchievementTier> tiers = achievement.Tiers.OrderBy(t => t.Goal).ToList();
            string number = $"[{tracker.GetTierNumber(profile, achievement)}/{tiers.Count}]";
            AchievementTier current = tiers.LastOrDefault(t => profile.Achievements.Contains(achievement.GetKey(t)));
            AchievementTier next = tiers.FirstOrDefault(t => !profile.Achievements.Contains(achievement.GetKey(t)));

            if (next == null)
                return $"  {Ui.Good($"{number} {current?.Name} MAX")}";

            int progress = Math.Min(next.Goal, tracker.GetProgress(profile, achievement.Stat));
            string evolution = current == null ? string.Empty : $"{Ui.Good(current.Name)} {Ui.Muted("»")} ";

            return $"  {Ui.Muted(number)} {evolution}{Ui.Color(next.Name, "#ffffff")} {Ui.Muted($"({GetStatName(achievement.Stat)})")} "
                + $"{Ui.Bar((double)progress / Math.Max(1, next.Goal), 10)} {progress}/{next.Goal} {Ui.Highlight($"+{Plugin.Instance.Config.Reward(next.Reward)} zCoin")}";
        }

        private static string GetStatName(AchievementStat stat)
        {
            switch (stat)
            {
                case AchievementStat.Kills: return "zabójstwa";
                case AchievementStat.ScpKills: return "zabite SCP";
                case AchievementStat.Deaths: return "śmierci";
                case AchievementStat.Escapes: return "ucieczki";
                case AchievementStat.Wins: return "wygrane rundy";
                case AchievementStat.PlayMinutes: return "minuty gry";
                case AchievementStat.Level: return "LVL";
                case AchievementStat.Prestige: return "prestiż";
                case AchievementStat.Hacks: return "udane hakowania";
                case AchievementStat.CoinFlips: return "rzuty monetą";
                case AchievementStat.MythicCoins: return "mityczne efekty";
                case AchievementStat.BestStreak: return "zabójstwa z rzędu";
                case AchievementStat.Rounds: return "rozegrane rundy";
                case AchievementStat.Missions: return "wykonane misje";
                case AchievementStat.DailyStreak: return "nagrody dzienne z rzędu";
                case AchievementStat.Crates: return "otwarte skrzynki";
                case AchievementStat.Purchases: return "zakupy w sklepie";
                case AchievementStat.SkillPoints: return "wydane punkty umiejętności";
                case AchievementStat.Ultimates: return "użyte umiejętności ostateczne";
                case AchievementStat.UpgradedCoins: return "użyte monety z SCP-914";
                default: return stat.ToString();
            }
        }
    }
}
