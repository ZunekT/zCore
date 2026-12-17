using System;
using System.Linq;
using CommandSystem;
using Exiled.API.Features;
using zCore.Data;

namespace zCore.Commands
{
    /// <summary>.zglos [nick albo id] [powod]: zgłoszenie trafia do kolejki w panelu ADMIN, a bez ekipy online na webhook Discorda.</summary>
    [CommandHandler(typeof(ClientCommandHandler))]
    public class ReportCommand : PlayerCommand
    {
        public override string Command => "zglos";

        public override string[] Aliases => new[] { "zgloszenie" };

        public override string Description => "Zgłasza gracza ekipie: .zglos [nick] [powód]";

        protected override bool Run(Plugin plugin, Player player, PlayerProfile profile, ArraySegment<string> arguments, out string response)
        {
            if (arguments.Count == 0)
            {
                response = ".zglos [nick albo id] [powód]\nPowody: " + string.Join(", ", plugin.Config.ReportReasons);
                return false;
            }

            Player target = Player.Get(arguments.At(0)) ?? Player.List.FirstOrDefault(p => p.Nickname.IndexOf(arguments.At(0), StringComparison.OrdinalIgnoreCase) >= 0);
            if (target == null || target == player)
            {
                response = "Nie ma takiego gracza.";
                return false;
            }

            string reason = arguments.Count > 1 ? string.Join(" ", arguments.Skip(1)) : plugin.Config.ReportReasons.FirstOrDefault() ?? "inne";
            return plugin.Reports.File(player, target, reason, out response);
        }
    }
}
