using System;
using System.Linq;
using CommandSystem;
using Exiled.API.Features;
using zCore.Data;
using zCore.Features;

namespace zCore.Commands
{
    [CommandHandler(typeof(ClientCommandHandler))]
    public sealed class TabletCommand : PlayerCommand
    {
        public override string Command => "tablet";
        public override string[] Aliases => Array.Empty<string>();
        public override string Description => "Otwórz lub schowaj tablet 2.0.";
        protected override bool Run(Plugin plugin, Player player, PlayerProfile profile, ArraySegment<string> arguments, out string response)
        {
            string action = arguments.FirstOrDefault()?.ToLowerInvariant();
            return action == "wpisz"
                ? plugin.Tablet.SetText(player, string.Join(" ", arguments.Skip(1)), out response)
                : plugin.Tablet.Input(player, action, out response);
        }
    }
}
