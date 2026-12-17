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
            if (arguments.At(0).Equals("kursor", StringComparison.OrdinalIgnoreCase))
            {
                string mode = arguments.Count == 2 ? arguments.At(1).ToLowerInvariant() : "";
                if (mode is not ("direct" or "smooth"))
                {
                    response = ".menu kursor direct | .menu kursor smooth";
                    return false;
                }
                bool smooth = mode == "smooth";
                profile.Career.SmoothPointer = smooth;
                plugin.Menu.SetPointerMode(player, smooth);
                plugin.Profiles.Save(profile);
                response = smooth ? "Kursor z wygladzaniem" : "Kursor bezposredni";
                return true;
            }
            response = ".menu [gora|dol|lewo|prawo|wybierz|wstecz|kursor direct|kursor smooth]";
            return plugin.Menu.Input(player, arguments.At(0).ToLowerInvariant());
        }
    }
}
