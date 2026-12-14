using System;
using CommandSystem;
using Exiled.API.Features;
using zCore.Data;

namespace zCore.Commands
{
    /// <summary>Baza komend gracza: pobiera jego profil i pilnuje jednolitego wyglądu odpowiedzi.</summary>
    public abstract class PlayerCommand : ICommand
    {
        public abstract string Command { get; }

        public abstract string[] Aliases { get; }

        public abstract string Description { get; }

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            if (Plugin.Instance == null)
            {
                response = "zCore jest wyłączony.";
                return false;
            }

            Player player = Player.Get(sender);
            PlayerProfile profile = Plugin.Instance.Profiles.Get(player);

            if (profile == null)
            {
                response = "Tej komendy może użyć tylko gracz na serwerze.";
                return false;
            }

            bool success = Run(Plugin.Instance, player, profile, arguments, out response);

            if (!success)
                response = Ui.Bad(response);

            if (!Plugin.Instance.Config.ConsoleColors)
                response = Ui.StripTags(response);

            return success;
        }

        protected abstract bool Run(Plugin plugin, Player player, PlayerProfile profile, ArraySegment<string> arguments, out string response);
    }
}
