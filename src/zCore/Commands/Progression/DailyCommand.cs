using System;
using CommandSystem;
using Exiled.API.Features;
using zCore.Data;

namespace zCore.Commands
{
    [CommandHandler(typeof(ClientCommandHandler))]
    public class DailyCommand : PlayerCommand
    {
        public override string Command => "daily";

        public override string[] Aliases => new[] { "dzienna" };

        public override string Description => "Odbiera nagrodę dzienną.";

        protected override bool Run(Plugin plugin, Player player, PlayerProfile profile, ArraySegment<string> arguments, out string response)
        {
            if (!plugin.Daily.TryClaim(profile, DateTime.Now, out long reward, out response))
                return false;

            plugin.Achievements.Check(player);

            response = string.Join("\n",
                Ui.Title("NAGRODA DZIENNA"),
                Ui.Row("Dostajesz", Ui.Good($"+{reward} zCoin")),
                Ui.Row("Dni z rzędu", profile.DailyStreak.ToString()),
                Ui.Row("Jutro", Ui.Coins(plugin.Daily.GetReward(profile, profile.DailyStreak + 1))),
                Ui.Row("Masz", Ui.Coins(profile.Coins)));
            return true;
        }
    }
}
