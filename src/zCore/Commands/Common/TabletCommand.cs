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
        public override string Description => "Pokaż lub schowaj tablet sklepu.";
        protected override bool Run(Plugin plugin, Player player, PlayerProfile profile, ArraySegment<string> arguments, out string response)
            => plugin.Tablet.Input(player, arguments.FirstOrDefault()?.ToLowerInvariant(), out response);
    }
}
