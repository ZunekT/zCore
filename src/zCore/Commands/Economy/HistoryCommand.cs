using System;
using System.Linq;
using CommandSystem;
using Exiled.API.Features;
using zCore.Data;

namespace zCore.Commands
{
    [CommandHandler(typeof(ClientCommandHandler))]
    public class HistoryCommand : PlayerCommand
    {
        public override string Command => "historia";

        public override string[] Aliases => new[] { "history" };

        public override string Description => "Pokazuje ostatnie zmiany stanu zCoinów.";

        /// <summary>Wspólne dla gracza i dla komendy administratora.</summary>
        public static string Format(PlayerProfile profile)
        {
            string title = Ui.Title($"HISTORIA: {Ui.Safe(profile.Nickname)}") + "\n" + Ui.Row("Stan", Ui.Coins(profile.Coins));

            if (profile.History.Count == 0)
                return title + "\n  " + Ui.Muted("Brak transakcji.");

            return title + "\n" + string.Join("\n", Enumerable.Reverse(profile.History).Select(FormatEntry));
        }

        protected override bool Run(Plugin plugin, Player player, PlayerProfile profile, ArraySegment<string> arguments, out string response)
        {
            response = Format(profile);
            return true;
        }

        private static string FormatEntry(string entry)
        {
            // Wpis ma postać "data | zmiana | opis".
            string[] parts = Ui.Safe(entry).Split(new[] { " | " }, 3, StringSplitOptions.None);

            if (parts.Length < 3)
                return "  " + Ui.Muted(entry);

            string change = parts[1].StartsWith("-") ? Ui.Bad(parts[1]) : Ui.Good(parts[1]);
            return $"  {Ui.Muted(parts[0])}  <b>{change}</b>  {Ui.Color(parts[2], "#ffffff")}";
        }
    }
}
