using System;
using System.Collections.Generic;
using System.Linq;
using Exiled.API.Features;
using zCore.Data;

namespace zCore.Features
{
    internal static class Basket
    {
        internal const int Limit = 8;

        internal static string Toggle(List<string> cart, string id)
        {
            if (cart.Remove(id)) return "Usunięto z koszyka.";
            if (cart.Count >= Limit) return "Koszyk jest pełny.";
            cart.Add(id);
            return $"W koszyku • {cart.Count}/{Limit}";
        }

        internal static bool Matches(ShopProduct item, string query) => string.IsNullOrWhiteSpace(query) ||
            item.Name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
            item.Id.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;

        internal static string Quote(IEnumerable<(string Id, long Price)> lines) =>
            string.Concat(lines.Select(x => $"{x.Id.Length}:{x.Id}/{x.Price};"));

        internal static int Buy(List<string> cart, (string Id, long Price)[] lines,
            Func<string, long> current, Func<string, bool> deliver)
        {
            if (cart.Count != lines.Length || lines.Length == 0 ||
                lines.Where((x, i) => x.Id != cart[i] || current(x.Id) != x.Price).Any()) return 0;
            int done = 0;
            foreach (var line in lines)
            {
                // Pierwszy zakup może zużyć jednorazową zniżkę lub zmienić warunki kolejnego.
                if (cart.Count == 0 || cart[0] != line.Id || current(line.Id) != line.Price || !deliver(line.Id)) break;
                cart.RemoveAt(0);
                done++;
            }
            return done;
        }
    }

    public sealed partial class Tablet
    {
        private List<Entry> CartEntries(Player player, PlayerProfile p, Panel panel)
        {
            if (panel.Cart.Count == 0) return new() { Info("Koszyk jest pusty") };
            long Price(string id) => plugin.Shop.Find(id) is ShopProduct item && item.Id == id
                ? plugin.Shop.GetPrice(p, item) : -1;
            var lines = panel.Cart.Select(id => (Id: id, Price: Price(id))).ToArray();
            var rows = new List<Entry>();
            if (lines.All(x => x.Price >= 0))
            {
                long total = lines.Sum(x => x.Price);
                rows.Add(new Entry("pay/" + Basket.Quote(lines), $"Kup kolejno • {lines.Length} szt.", $"{total} zC", () =>
                {
                    if (p.Coins < total) return "Za mało zCoin na całość.";
                    string reason = "Zmieniła się cena.";
                    int done = Basket.Buy(panel.Cart, lines, Price, id =>
                        plugin.Shop.TryBuy(player, plugin.Shop.Find(id), out reason));
                    if (done > 0) plugin.Achievements.Check(player);
                    return done == lines.Length ? $"Kupiono {done} • {total} zCoin" : $"Kupiono {done}/{lines.Length} • {reason}";
                }, true, "Przy błędzie kupione pozycje zostają u Ciebie."));
            }
            foreach (var line in lines)
            {
                var item = plugin.Shop.Find(line.Id);
                rows.Add(new Entry("remove/" + line.Id, "− " + (item?.Name ?? line.Id),
                    line.Price < 0 ? "Brak" : $"{line.Price} zC", () => Basket.Toggle(panel.Cart, line.Id),
                    hint: "Wybierz, aby usunąć z koszyka"));
            }
            return rows;
        }
    }
}
