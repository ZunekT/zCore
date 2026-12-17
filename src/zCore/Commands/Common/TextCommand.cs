using System;
using CommandSystem;
using Exiled.API.Features;
using zCore.Data;

namespace zCore.Commands
{
    /// <summary>.tekst [treść]: tekst dla panelu ekipy (własny powód, notatka, ogłoszenie, nazwa rangi). Zastępuje pole z zakładki serwera.</summary>
    [CommandHandler(typeof(ClientCommandHandler))]
    public class TextCommand : PlayerCommand
    {
        public override string Command => "tekst";

        public override string[] Aliases => Array.Empty<string>();

        public override string Description => "Tekst dla panelu ekipy: .tekst [treść]";

        protected override bool Run(Plugin plugin, Player player, PlayerProfile profile, ArraySegment<string> arguments, out string response)
        {
            string text = string.Join(" ", arguments).Trim();
            if (text.Length > 120) text = text.Substring(0, 120);
            PlayerSettings.SetPanelText(player, text);
            response = text.Length == 0 ? "Tekst wyczyszczony." : $"Zapisano: {Ui.Safe(text)}. Kliknij akcję w panelu ekipy.";
            return true;
        }
    }
}
