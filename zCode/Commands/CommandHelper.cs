using System;
using System.Collections.Generic;
using System.Linq;
using Exiled.API.Features;

namespace zCore.Commands
{
    internal static class CommandHelper
    {
        /// <summary>
        /// Rozbiera argumenty w postaci "gracz kwota". Nick może zawierać spacje, bo kwota jest zawsze ostatnia.
        /// Gdy podano self, gracza można pominąć i komenda dotyczy wtedy wpisującego.
        /// </summary>
        public static bool TryParsePlayerAndAmount(ArraySegment<string> arguments, Player self, out Player target, out long amount, out string error)
        {
            target = null;
            amount = 0;

            if (arguments.Count == 0 || (arguments.Count == 1 && self == null))
            {
                error = "Podaj gracza i kwotę.";
                return false;
            }

            if (!long.TryParse(arguments.Last(), out amount) || amount < 0 || amount > 1000000000)
            {
                error = "Kwota musi być liczbą całkowitą od 0 do 1 000 000 000.";
                return false;
            }

            return TryFindPlayer(arguments.Take(arguments.Count - 1), self, out target, out error);
        }

        /// <summary>Szuka po ID, potem po pełnym nicku, a na końcu po fragmencie nicku (tylko jednoznacznym).</summary>
        public static bool TryFindPlayer(IEnumerable<string> words, Player self, out Player target, out string error)
        {
            string query = string.Join(" ", words);
            List<Player> players = Player.List.Where(p => Plugin.Instance.Profiles.Get(p) != null).ToList();
            target = null;
            error = null;

            if (query.Length == 0)
            {
                target = self;
                error = self == null ? "Podaj gracza." : null;
                return self != null;
            }

            if (int.TryParse(query, out int id))
                target = players.FirstOrDefault(p => p.Id == id);

            if (target != null)
                return true;

            List<Player> matches = players.Where(p => string.Equals(p.Nickname, query, StringComparison.OrdinalIgnoreCase)).ToList();

            if (matches.Count == 0)
                matches = players.Where(p => p.Nickname.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0).ToList();

            if (matches.Count == 1)
            {
                target = matches[0];
                return true;
            }

            error = matches.Count == 0
                ? $"Nie znaleziono gracza \"{Ui.Safe(query)}\"."
                : "Pasuje kilku graczy, podaj ID: " + string.Join(", ", matches.Select(p => $"{Ui.Safe(p.Nickname)} (ID {p.Id})"));
            return false;
        }
    }
}
