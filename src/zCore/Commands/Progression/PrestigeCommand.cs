using System;
using System.Linq;
using CommandSystem;
using Exiled.API.Features;
using zCore.Data;

namespace zCore.Commands
{
    [CommandHandler(typeof(ClientCommandHandler))]
    public class PrestigeCommand : PlayerCommand
    {
        public override string Command => "prestiz";

        public override string[] Aliases => new[] { "prestiż", "prestige" };

        public override string Description => "Resetuje LVL w zamian za stały bonus do XP.";

        protected override bool Run(Plugin plugin, Player player, PlayerProfile profile, ArraySegment<string> arguments, out string response)
        {
            Config config = plugin.Config;

            if (!string.Equals(arguments.FirstOrDefault(), "tak", StringComparison.OrdinalIgnoreCase))
            {
                response = string.Join("\n",
                    Ui.Title("PRESTIŻ"),
                    Ui.Row("Twój prestiż", $"{profile.Prestige}/{config.MaxPrestige}"),
                    Ui.Row("Bonus XP", $"+{profile.Prestige * config.PrestigeXpBonusPercent}% {Ui.Muted($"(każdy prestiż daje +{config.PrestigeXpBonusPercent}%)")}"),
                    Ui.Row("Wymagany LVL", $"{profile.Level}/{config.MaxLevel}"),
                    Ui.Row("Tracisz", "LVL i XP"),
                    Ui.Row("Zostają", "zCoiny, ulepszenia, osiągnięcia i statystyki"),
                    $"\n{Ui.Muted("Potwierdzenie:")} {Ui.Highlight(".prestiz tak")}");
                return true;
            }

            if (!plugin.Levels.TryPrestige(profile, out response))
                return false;

            plugin.Levels.UpdateBadge(player);
            plugin.Achievements.Check(player);
            response = $"{Ui.Good("Gratulacje!")} Masz prestiż {Ui.Highlight(profile.Prestige.ToString())} i stały bonus {Ui.Highlight($"+{profile.Prestige * config.PrestigeXpBonusPercent}% XP")}.";
            foreach (var item in config.Cosmetics)
                if (item.Prestige == profile.Prestige && item.Owned(profile))
                    response += $"\nOdblokowano {item.Name}  •  .styl {item.Id}";
            return true;
        }
    }
}
