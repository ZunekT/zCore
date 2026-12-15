using System;
using System.Collections.Generic;
using System.Linq;
using static zCore.Features.TabletAction;
using Exiled.API.Features;
using Exiled.API.Extensions;
using Exiled.Permissions.Extensions;
using Mirror;
using zCore.Commands;
using zCore.Data;

namespace zCore.Features
{
    public sealed partial class Tablet
    {
        private sealed class Entry
        {
            public string Key, Label, Value, Hint;
            public Func<string> Run;
            public bool Confirm;
            public ShopProduct Product;
            public Cosmetic Style;
            public string Identity => Key + "\u001f" + Label + "\u001f" + Value;

            public Entry(string key, string label, string value = "", Func<string> run = null, bool confirm = false, string hint = null)
            {
                Key = key;
                Label = label;
                Value = value;
                Run = run;
                Confirm = confirm;
                Hint = hint;
            }
        }

        private static bool IsAdmin(Player p) => p.CheckPermission(AdminCommand.Permission);
        internal static int VisibleCount(bool admin) => Sections.Length - (admin ? 0 : 1);
        private static int Count(Player p) => VisibleCount(IsAdmin(p));
        private static int Next(int index, int size, int direction) => (index + size + direction) % size;

        public bool Input(Player player, string action, out string response)
        {
            double now = NetworkTime.time;
            response = ".tablet • lewo/prawo • gora/dol • kup • wstecz • ulubione • tekst • koszyk";
            if (!panels.TryGetValue(player, out var panel))
            {
                if (action != null) return false;
                if (!plugin.Config.TabletEnabled || !Round.InProgress || !player.IsAlive || player.CameraTransform == null ||
                    Observe == null || !(player.Connection is NetworkConnectionToClient))
                {
                    response = "Tablet jest dostępny dla żywej postaci podczas rundy.";
                    return false;
                }
                if (nextOpen.TryGetValue(player, out double until) && now < until) return false;
                nextOpen[player] = now + 1;
                try
                {
                    Open(player);
                    bool opened = panels.ContainsKey(player);
                    response = opened ? "Tablet otwarty." : "Brak miejsca na tablet.";
                    return opened;
                }
                catch (Exception e)
                {
                    Close(player);
                    Log.Error($"Tablet: {e}");
                    response = "Panel niedostępny. Komendy znajdziesz pod .zcore.";
                    return false;
                }
            }

            if (panel.Closing > 0 || !player.IsConnected) return false;
            if (action == null)
            {
                panel.Closing = now;
                response = "Tablet schowany.";
                return true;
            }
            TabletAction input = action switch
            {
                "lewo" => PreviousTab, "prawo" => NextTab,
                "gora" => PreviousPage, "dol" => NextPage,
                "wstecz" => Back, "ulubione" => Favorite, "tekst" => OpenEditor, "koszyk" => Cart,
                "kup" or "wybierz" => panel.Locked ? Unlock : panel.Editor != null ? Accept : panel.Pending != null ? Confirm : Row,
                _ => None
            };
            if (input == None || (input == Cart && panel.Pending == null)) return false;
            return Select(player, panel, new TabletScreen.Cell(0, 0, 0, input, panel.Row, panel.LastKey, 0, 0),
                -1, out response);
        }

        private bool Select(Player player, Panel panel, TabletScreen.Cell cell, float v, out string response)
        {
            double now = NetworkTime.time;
            response = "Wybór niedostępny.";
            if (panel.Closing > 0 || !Round.InProgress || !player.IsAlive || now < panel.NextInput) return false;
            if (panel.Tab >= Count(player))
            {
                Render(player, panel);
                return false;
            }
            panel.NextInput = now + .16;
            if (cell.Action == TabletAction.Close)
            {
                panel.Closing = now;
                response = "Tablet schowany.";
                return true;
            }
            var p = plugin.Profiles.Get(player);
            if (p == null) return false;
            panel.MessageUntil = 0;
            string message = null;
            if (panel.Locked)
            {
                if (cell.Action != Unlock) return false;
                panel.Locked = false;
            }
            else if (panel.Editor != null)
            {
                if (cell.Action == Accept)
                {
                    Click(player, p, panel);
                    return SetText(player, panel.Editor.Draft, out response);
                }
                if (cell.Action is Back or Cancel) panel.Editor = null;
                else panel.Editor.Edit(cell.Action, cell.Index);
            }
            else if (panel.Pending != null)
            {
                if (cell.Action is not (Confirm or Cancel or Back or Cart)) return false;
                string quote = panel.Pending;
                panel.Pending = null;
                if (cell.Action is Confirm or Cart)
                {
                    var current = Entries(player, p, panel).ElementAtOrDefault(panel.Row);
                    if (!TabletScreen.Matches(quote, current?.Identity, current?.Confirm == true))
                        message = "Wybór lub cena uległy zmianie. Sprawdź ponownie.";
                    else if (cell.Action == Cart && current.Product != null)
                        message = Basket.Toggle(panel.Cart, current.Product.Id);
                    else if (cell.Action == Confirm)
                        message = current.Run?.Invoke();
                }
            }
            else
            {
                switch (cell.Action)
                {
                    case PreviousTab: case NextTab: case Tab:
                        int count = Count(player);
                        var tab = cell.Action == Tab ? cell.Index : Next(panel.Tab, count, cell.Action == PreviousTab ? -1 : 1);
                        if (tab < 0 || tab >= count) return false;
                        panel.Tab = tab;
                        panel.Page = "";
                        panel.Back.Clear();
                        panel.Entry = null;
                        panel.Row = 0;
                        break;
                    case Back:
                        panel.Entry = null;
                        if (panel.Back.Count > 0) (panel.Page, panel.Row) = panel.Back.Pop();
                        else { panel.Tab = 0; panel.Row = 0; panel.Page = ""; }
                        break;
                    case PreviousPage: case NextPage: case Scroll:
                        int total = Entries(player, p, panel).Count;
                        int delta = cell.Action == PreviousPage ? -1 : 1;
                        if (total > 0) panel.Row = cell.Action == Scroll ? TabletScreen.ScrollTarget(total, v) :
                            v < 0 ? Next(panel.Row, total, delta) : TabletScreen.Page(panel.Row, total, delta);
                        break;
                    case Less: case More:
                        if (!IsAdmin(player) || panel.Tabs[panel.Tab] != "Admin" || !panel.Page.EndsWith("/Profil")) return false;
                        if (!int.TryParse(panel.Entry, out int amount)) amount = 10;
                        amount = Math.Max(1, Math.Min(1000000, amount));
                        panel.Entry = Math.Max(1, Math.Min(1000000, amount + (cell.Action == More ? 1 : -1))).ToString();
                        break;
                    case OpenEditor:
                        if (panel.Tabs[panel.Tab] == "Sklep" && panel.Page != "Szukaj")
                        {
                            panel.Navigate("Szukaj");
                            panel.Entry = null;
                        }
                        panel.Editor = new TabletKeyboard(panel.Entry);
                        break;
                    case Row: case Favorite:
                        int row = cell.Action == Favorite ? panel.Row : cell.Index;
                        var rows = Entries(player, p, panel);
                        var entry = rows.ElementAtOrDefault(row);
                        if (entry == null || entry.Identity != cell.Key)
                        {
                            message = "Lista się zmieniła. Sprawdź wybór.";
                            break;
                        }
                        panel.Row = row;
                        if (cell.Action == Favorite)
                        {
                            if (entry.Product == null) return false;
                            string id = entry.Product.Id;
                            if (!p.Career.Favorites.Remove(id)) p.Career.Favorites.Add(id);
                            plugin.Profiles.Save(p);
                            message = "Zmieniono ulubione";
                        }
                        else if (entry.Confirm)
                        {
                            panel.Pending = entry.Identity;
                            response = "Potwierdź lub anuluj operację.";
                            Click(player, p, panel);
                            Render(player, panel, rows);
                            return true;
                        }
                        else message = entry.Run == null ? entry.Hint ?? (entry.Label + " " + entry.Value) : entry.Run();
                        break;
                    default: return false;
                }
            }
            response = string.IsNullOrEmpty(message) ? "OK" : Ui.StripTags(message);
            if (!string.IsNullOrEmpty(message))
            {
                panel.Message = response;
                panel.MessageUntil = now + 3;
            }
            Click(player, p, panel);
            Render(player, panel);
            return true;
        }

        public void SettingsText(Player player, string input)
        {
            if (!panels.TryGetValue(player, out var panel) || panel.Editor == null || panel.Closing > 0) return;
            if (!TabletKeyboard.Valid(input, plugin.Config.TabletBlockedWords)) return;
            // Klient może wysyłać zmiany cząstkowe. Zatwierdzenie następuje dopiero w tablecie.
            panel.Editor = new TabletKeyboard(input);
            panel.MessageUntil = 0;
        }

        public bool SetText(Player player, string input, out string response)
        {
            response = "Otwórz tablet i wpisz do 80 znaków.";
            if (!panels.TryGetValue(player, out var panel) || panel.Closing > 0 ||
                !player.IsAlive || !Round.InProgress || panel.Pending != null) return false;
            if (panel.Locked) { response = "Najpierw odblokuj tablet."; return false; }
            if (panel.Tab >= Count(player)) { Render(player, panel); return false; }
            if (!TabletKeyboard.Valid(input, plugin.Config.TabletBlockedWords))
            {
                panel.Message = response = "Niedozwolony tekst lub przekroczony limit 80 znaków.";
                panel.MessageUntil = NetworkTime.time + 3;
                Render(player, panel);
                return false;
            }
            panel.Entry = input.Trim();
            panel.Editor = null;
            panel.Row = 0;
            panel.MessageUntil = 0;
            Render(player, panel);
            response = "Zapisano tekst w tablecie.";
            return true;
        }

        private void Render(Player player, Panel panel, List<Entry> rows = null)
        {
            panel.NextRender = NetworkTime.time + .6;
            var p = plugin.Profiles.Get(player);
            if (p == null) { Close(player); return; }
            string message = panel.MessageUntil > NetworkTime.time ? panel.Message : null;
            string accent = Wardrobe.Equipped(plugin.Config, p, StyleSlot.Tablet)?.Color ?? Accent;
            if (panel.Locked)
            {
                var guild = plugin.Guilds.Of(p);
                panel.Screen = LockScreen(p.Nickname, guild?.Emblem, guild?.Tag, DateTime.Now, accent,
                    p.Career.Mail.Count, notices.TryGetValue(player, out var feed) ? feed.Count : 0);
                panel.Paint(panel.Screen.Hit(panel.U, panel.V));
                return;
            }
            if (panel.Editor != null && panel.Tab < Count(player))
            {
                panel.Screen = panel.Editor.Draw(EditTitle(panel.Tabs[panel.Tab], panel.Page), accent, message);
                panel.Paint(panel.Screen.Hit(panel.U, panel.V));
                return;
            }
            panel.Editor = null;
            rows ??= Entries(player, p, panel);
            panel.Row = Math.Max(0, Math.Min(rows.Count - 1, panel.Row));
            var selected = rows.ElementAtOrDefault(panel.Row);
            panel.LastKey = selected?.Identity;
            if (panel.Pending != null && !TabletScreen.Matches(panel.Pending, panel.LastKey, selected?.Confirm == true))
            {
                // Zostaw okno nad listą, aby spóźnione kliknięcie nie wybrało innej pozycji.
                panel.Pending = "";
                panel.Screen = Expired();
                panel.Paint(panel.Screen.Hit(panel.U, panel.V));
                return;
            }
            string title = panel.Page.Length == 0 ? panel.Tabs[panel.Tab] : panel.Page.Split('/').Last();
            if (panel.Tabs[panel.Tab] == "Admin" && panel.Page.StartsWith("api/", StringComparison.Ordinal))
                title = plugin.Api.AdminTabs.Items.FirstOrDefault(x => x.InstanceKey == title)?.Name ?? "Rozszerzenie";
            if (panel.Tabs[panel.Tab] == "Rozwój" && Enum.TryParse(title, out SkillBranch branch))
                title = SkillTree.GetName(branch);
            if (title == "Tytul") title = "Tytuł";
            if (title == "Hud") title = "HUD";
            panel.Screen = panel.Pending != null
                ? Confirmation(selected.Label, selected.Value, selected.Product != null,
                    selected.Product != null && panel.Cart.Contains(selected.Product.Id), accent, selected.Hint,
                    selected.Style == null ? null : Wardrobe.Preview(selected.Style, Clip(p.Nickname, 18), (int)(NetworkTime.time * 2 % 4)))
                : Layout(panel.Tabs.Take(Count(player)).ToArray(), title, panel.Tab, panel.Row, p.Level,
                    p.Coins, rows, accent, message ?? selected?.Hint, panel.Back.Count > 0, panel.Entry);
            panel.Paint(panel.Screen.Hit(panel.U, panel.V));
        }

        private static string EditTitle(string section, string page) => section switch
        {
            "Sklep" => "Szukaj w sklepie", "Gildia" => "TAG i nazwa gildii",
            "Admin" when page == "Kody" => "KOD  kwota  limit  dni",
            "Admin" when page.EndsWith("/Wiadomość") => "Wiadomość do gracza",
            "Admin" => "Kwota", _ => "Wpisz tekst"
        };

        private static string Clip(string text, int limit)
        {
            text = Ui.Safe(Ui.StripTags(text ?? "")).Replace('\n', ' ').Replace('\r', ' ');
            return text.Length <= limit ? text : text.Substring(0, limit - 1) + "…";
        }

        private static TabletScreen Expired()
        {
            var s = new TabletScreen();
            s.Add(0, 0, 100, "zCORE  /  ZMIANA OFERTY");
            s.Add(3, 5, 95, "Wybór lub cena uległy zmianie.");
            s.Add(5, 70, 96, "  Wróć  ", Cancel);
            s.Add(7, 0, 100, "Sprawdź pozycję ponownie.");
            return s;
        }

        internal static TabletScreen Confirmation(string label, string value, bool product, bool inCart,
            string color, string hint, string preview = null)
        {
            var s = new TabletScreen();
            s.Add(0, 1, 80, Ui.Color("<b>zCORE   /   POTWIERDZENIE</b>", color));
            s.Add(0, 93, 100, " × ", TabletAction.Close);
            s.Add(1, 0, 100, preview ?? " ");
            s.Add(2, 8, 92, "<b>" + Clip(label, 38) + "</b>");
            s.Add(3, 8, 92, Ui.Color(Clip(value, 38), color));
            s.Add(4, 8, 95, "<size=15>" + Clip(hint, 51) + "</size>");
            s.Add(5, 6, 35, Ui.Color("  Potwierdź  ", color), Confirm);
            if (product) s.Add(5, 36, 67, inCart ? " Usuń z koszyka " : " Do koszyka ", Cart);
            s.Add(5, 70, 96, "  Anuluj  ", Cancel);
            s.Add(6, 0, 100, " ");
            s.Add(7, 1, 100, Ui.Color("<size=14>Enter   Potwierdź       /       Backspace   Anuluj</size>", Muted));
            return s;
        }

        private static TabletScreen Layout(string[] tabs, string title, int tab, int row, int level, long balance,
            List<Entry> items, string color, string message, bool nested, string input = null)
        {
            int start = row / 5 * 5, firstTab = Math.Max(0, Math.Min(tab - 2, tabs.Length - 5));
            var s = new TabletScreen();
            s.Add(0, 0, 52, Ui.Color("<b>zCORE</b>", color) + "   /   " + Clip(title, 17));
            s.Add(0, 52, 67, "LVL " + level);
            s.Add(0, 67, 83, Ui.Color(balance + " zC", color));
            s.Add(0, 83, 93, "<size=14>" + DateTime.Now.ToString("HH:mm") + "</size>");
            s.Add(0, 93, 100, " × ", TabletAction.Close);
            s.Add(1, 0, 7, " ‹ ", PreviousTab);
            s.Add(1, 7, 19, Ui.Color("<size=13>APKI</size>", Muted));
            s.Add(1, 19, 27, " › ", NextTab);
            s.Add(1, 28, 47, nested ? "‹ Wstecz" : "‹ Start", Back);
            if (tabs[tab] is "Sklep" or "Gildia" || tabs[tab] == "Admin" && title is "Kody" or "Profil" or "Wiadomość")
                s.Add(1, 47, 63, tabs[tab] == "Sklep" ? "Szukaj" : "Wpisz", OpenEditor);
            var active = items.ElementAtOrDefault(row);
            if (active?.Product != null) s.Add(1, 64, 72, " ★ ", Favorite, row, active.Identity);
            if (tabs[tab] == "Admin" && title == "Profil")
            {
                s.Add(1, 63, 70, " − ", Less);
                s.Add(1, 70, 87, Clip(input ?? "10", 7), OpenEditor);
                s.Add(1, 87, 94, " + ", More);
            }
            else s.Add(1, 74, 94, $"<size=15>{(items.Count == 0 ? 0 : row + 1)} / {items.Count}</size>");
            if (start > 0) s.Add(1, 94, 100, "▲", PreviousPage);
            for (int i = 0; i < 5; i++)
            {
                int k = firstTab + i;
                if (k < tabs.Length) s.Add(i + 2, 0, 26, Ui.Color(tabs[k], k == tab ? color : Muted), Tab, k);
                if (start + i < items.Count)
                {
                    var item = items[start + i];
                    bool selected = start + i == row;
                    var name = Clip(item.Label, string.IsNullOrEmpty(item.Value) ? 34 : 23);
                    string line = (selected ? "› " : "  ") + name + "<pos=76%><size=15>" + Clip(item.Value, 11) + "</size>";
                    s.Add(i + 2, 28, 94, Ui.Color(line, selected ? color : "#E8F0F6"), Row, start + i, item.Identity);
                }
                else if (items.Count == 0 && i == 0) s.Add(2, 28, 94, "Brak pozycji");
                if (items.Count > 5)
                    s.Add(i + 2, 94, 100, Ui.Color(i == (int)Math.Round(row * 4d / (items.Count - 1)) ? "■" : "│",
                        color), Scroll);
            }
            s.Add(7, 0, 94, "<size=14>" + Clip(message ?? "Wskaż przycisk i kliknij   /   Strzałki i Enter   /   .tablet", 64) + "</size>");
            if (start + 5 < items.Count) s.Add(7, 94, 100, "▼", NextPage);
            return s;
        }

        public static string Layout(int tab, int row, int level, long balance, IReadOnlyList<ShopProduct> items,
            Func<ShopProduct, string> value, string message) =>
            ProductScreen(tab, row, level, balance, items, value, message).Text;

        internal static TabletScreen ProductScreen(int tab, int row, int level, long balance, IReadOnlyList<ShopProduct> items,
            Func<ShopProduct, string> value, string message) =>
            Layout(Sections, "Sklep", tab, row, level, balance, items.Select(x => new Entry(x.Id, x.Name, value(x)) { Product = x }).ToList(),
                Accent, items.Count == 0 ? "Brak produktów" : message, false);
    }
}
