using System.Collections.Generic;
using Exiled.API.Features;
using zCore.API;
using zCore.Data;

namespace zCore.Features
{
    public sealed partial class Tablet
    {
        private List<Entry> ExtensionActions(Player player, Panel panel)
        {
            var api = plugin.Api;
            var rows = new List<Entry>();
            void Group<T>(string title, string verb, Registry<T> registry) where T : PlayerAction
            {
                if (registry.Items.Count == 0) return;
                if (panel.Page == "") rows.Add(Link(panel, title));
                if (panel.Page != title) return;
                foreach (var item in registry.Items)
                    if (CoreApi.Available(registry, item, player))
                        rows.Add(new Entry(item.InstanceKey, item.Name, verb,
                            () => CoreApi.Run(registry, item, player), true, verb + " • " + item.Name));
                if (rows.Count == 0) rows.Add(Info("Brak dostępnych akcji"));
            }

            Group("Przedmioty", "Odbierz", api.Items);
            Group("Podklasy", "Wybierz", api.Subclasses);
            Group("Relikty", "Załóż", api.Relics);
            Group("Minigry", "Uruchom", api.Minigames);
            if (panel.Page == "")
            {
                foreach (var app in api.Tablet.Items)
                {
                    if (!api.Tablet.Has(app) || !CoreApi.Safe(() => app.Available(player), false) || !api.Tablet.Has(app)) continue;
                    var detail = CoreApi.Safe(() => app.Read(player), "Aplikacja niedostępna");
                    rows.Add(new Entry(app.InstanceKey, app.Name, "›", () =>
                        api.Tablet.Has(app) && CoreApi.Safe(() => app.Available(player), false) &&
                        api.Tablet.Has(app) && app.Activate != null
                            ? CoreApi.Safe(() => app.Activate(player), "Błąd aplikacji") : detail, app.Activate != null, detail));
                }
            }
            if (rows.Count == 0) rows.Add(Info("Brak dodatkowych aplikacji"));
            return rows;
        }

        private List<Entry> ExtensionShop(Player player, PlayerProfile p)
        {
            var api = plugin.Api;
            var rows = new List<Entry>();
            if (!p.IsPersistent) return rows;
            foreach (var currency in api.Currencies.Items)
            {
                p.Career.ExtensionBalances.TryGetValue(currency.Id, out long balance);
                rows.Add(Info(currency.Name, balance.ToString()));
            }
            foreach (var item in api.Products.Items)
            {
                if (p.Career.ExtensionProducts.Contains(item.Id))
                {
                    rows.Add(Info(item.Name, "Kupiono"));
                    continue;
                }
                var currency = api.Currencies.Find(item.CurrencyId);
                if (currency == null && item.CurrencyId != Currency.Coins) continue;
                string price = item.Price + " " + (currency?.Name ?? "zC");
                rows.Add(new Entry(item.InstanceKey + "/" + currency?.InstanceKey, item.Name, price,
                    () => api.TryPurchase(player, item) ? "Odblokowano na stałe." : "Zakup nieudany. Sprawdź saldo.",
                    true, $"Odblokuj na stałe • {item.Name} • {price}"));
            }
            if (rows.Count == 0) rows.Add(Info("Brak ofert"));
            return rows;
        }

        private List<Entry> ExtensionAdmin(Player player, string page)
        {
            var rows = new List<Entry>();
            var tabs = plugin.Api.AdminTabs;
            foreach (var tab in tabs.Items)
            {
                if (page != "api/" + tab.InstanceKey || !tabs.Has(tab) || !IsAdmin(player)) continue;
                rows.Add(Info(CoreApi.Safe(() => tab.Read(player), "Błąd rozszerzenia.")));
                if (tab.Activate == null) break;
                rows.Add(new Entry(tab.InstanceKey, tab.Name, "Wykonaj", () =>
                {
                    if (!IsAdmin(player) || !tabs.Has(tab)) return "Akcja niedostępna.";
                    var actor = player.DoNotTrack ? "DNT" : player.Nickname;
                    var result = CoreApi.Safe(() => tab.Activate(player), null);
                    plugin.Admin.Audit(actor, "API • " + tab.Id, result != null);
                    return result ?? "Błąd rozszerzenia.";
                }, true));
                break;
            }
            if (rows.Count == 0) rows.Add(Info("Zakładka niedostępna"));
            return rows;
        }
    }
}
