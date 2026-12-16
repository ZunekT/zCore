using System;
using CommandSystem;
using Exiled.API.Features;
using zCore.Data;

namespace zCore.Commands
{
    [CommandHandler(typeof(ClientCommandHandler))]
    public sealed class MenuCommand : PlayerCommand
    {
        public override string Command => "menu";
        public override string[] Aliases => Array.Empty<string>();
        public override string Description => "Otwórz lub schowaj menu lobby zCore.";

        protected override bool Run(Plugin plugin, Player player, PlayerProfile profile, ArraySegment<string> arguments, out string response)
        {
            if (arguments.Count == 0) return plugin.Menu.Toggle(player, out response);
            response = ".menu [gora|dol|lewo|prawo|wybierz|wstecz]";
            return plugin.Menu.Input(player, arguments.At(0).ToLowerInvariant());
        }
    }
}
