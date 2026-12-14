using System;
using CommandSystem;
using Exiled.API.Features;
using Exiled.Permissions.Extensions;
using zCore.Data;

namespace zCore.Commands
{
    [CommandHandler(typeof(ClientCommandHandler))]
    public class HelpCommand : PlayerCommand
    {
        public override string Command => "zcore";

        public override string[] Aliases => new[] { "pomoc" };

        public override string Description => "Lista komend zCore.";

        protected override bool Run(Plugin plugin, Player player, PlayerProfile profile, ArraySegment<string> arguments, out string response)
        {
            bool isAdmin = player.CheckPermission(AdminCommand.Permission);

            if (arguments.Count > 0)
            {
                if (isAdmin)
                    return AdminCommand.Run(plugin, arguments, player, player.Nickname, out response);

                response = $"Komendy administratora wymagają uprawnienia {AdminCommand.Permission}.";
                return false;
            }

            response = string.Join("\n",
                Ui.Title("KOMENDY"),
                Ui.Section("Twoje konto"),
                Ui.Command(".profil", "LVL, zCoiny i statystyki"),
                Ui.Command(".daily", "nagroda dzienna"),
                Ui.Command(".misje", "misje dnia i tygodnia"),
                Ui.Command(".mistrzostwo", "postęp i pasywka specjalizacji"),
                Ui.Command(".kontrakt", "osobiste zadanie rundy"),
                Ui.Command(".gildia", "organizacje i ranking"),
                Ui.Command(".honor", "reputacja i wyróżnienia"),
                Ui.Command(".paczka / .napraw", "interakcja z wydarzeniem"),
                Ui.Command(".spec", "wybór specjalizacji"),
                Ui.Command(".styl", "kolekcja, motywy i animacje"),
                Ui.Command(".tablet", "otwórz lub schowaj tablet 2.0"),
                Ui.Command(".kod [nazwa]", "odbierz nagrodę"),
                Ui.Command(".pojedynek [gracz] [stawka]", "zaproszenie na 30 s"),
                Ui.Command(".umiejetnosci", "drzewko umiejętności i zestawy"),
                Ui.Command(".ulti", "umiejętność ostateczna"),
                Ui.Command(".hakuj", "cele, sterowanie, trudność i miny"),
                Ui.Command(".pass", "battle pass i nagrody sezonu"),
                Ui.Command(".osiagniecia", "osiągnięcia i postęp"),
                Ui.Command(".historia", "ostatnie zmiany zCoinów"),
                Ui.Command(".prestiz", $"reset z {plugin.Config.MaxLevel} LVL za stały bonus XP"),
                Ui.Section("zCoiny"),
                Ui.Command(".sklep", "lista produktów"),
                Ui.Command(".kup [numer]", "zakup"),
                Ui.Command(".skrzynka", $"losowa nagroda za {plugin.Config.CratePrice} zCoin"),
                Ui.Command(".przelej [nick/ID] [kwota]", $"przelew, podatek {plugin.Config.TransferTaxPercent}%"),
                Ui.Command(".loteria", "losy i pula do wygrania"),
                Ui.Section("Monetka"),
                Ui.Command(".moneta", "szanse, a .moneta lista pokazuje wszystkie efekty"),
                Ui.Section("Ranking"),
                Ui.Command(".top [lvl/coins/kills/sezon]", "najlepsi gracze"));

            if (isAdmin)
                response += "\n" + Ui.Section("Administrator") + "\n" + Ui.Command(".zcore admin", "dodawanie zCoinów, XP i eventy");

            return true;
        }
    }
}
