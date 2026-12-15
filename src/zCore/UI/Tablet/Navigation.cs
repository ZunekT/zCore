using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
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
        private static int Count(Player p) => Sections.Length - (IsAdmin(p) ? 0 : 1);
        private static int Next(int index, int size, int direction) => (index + size + direction) % size;

        public bool Input(Player player, string action, out string response)
        {
            double now = NetworkTime.time;
            response = ".tablet • lewo/prawo • gora/dol • kup • wstecz • ulubione";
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
                try { Open(player); return true; }
                catch (Exception e)
                {
                    Close(player);
                    Log.Error($"Tablet: {e}");
                    response = "Panel niedostępny. Komendy znajdziesz pod .zcore.";
                    return false;
                }
            }

            if (panel.Closing > 0) return false;
            if (action == null)
            {
                panel.Closing = now;
                response = "Tablet schowany.";
                return true;
            }
            var p = plugin.Profiles.Get(player);
            if (p == null || !Round.InProgress || !player.IsAlive || now < panel.NextInput) return false;
            panel.NextInput = now + .16;
            var rows = action is "lewo" or "prawo" or "wstecz" ? null : Entries(player, p, panel);
            var entry = rows?.ElementAtOrDefault(panel.Row);
            panel.MessageUntil = 0;
            string message = null;
            switch (action)
            {
                case "lewo": case "prawo":
                    panel.Tab = Next(panel.Tab, Count(player), action == "lewo" ? -1 : 1);
                    panel.Page = "";
                    panel.Back.Clear();
                    panel.Entry = null;
                    panel.Row = 0;
                    break;
                case "wstecz":
                    panel.Entry = null;
                    if (panel.Back.Count > 0) (panel.Page, panel.Row) = panel.Back.Pop();
                    else { panel.Tab = 0; panel.Row = 0; }
                    break;
                case "gora": case "dol":
                    if (rows.Count > 0) panel.Row = Next(panel.Row, rows.Count, action == "gora" ? -1 : 1);
                    break;
                case "ulubione":
                    if (entry?.Product == null || entry.Key != panel.LastKey) return false;
                    string id = entry.Product.Id;
                    if (!p.Career.Favorites.Remove(id)) p.Career.Favorites.Add(id);
                    plugin.Profiles.Save(p);
                    message = "Zmieniono ulubione";
                    break;
                case "kup": case "wybierz":
                    if (entry == null || entry.Key != panel.LastKey)
                    {
                        message = "Lista się zmieniła. Sprawdź wybór.";
                        break;
                    }
                    if (entry.Confirm && (panel.Pending != entry.Key || now >= panel.ConfirmUntil))
                    {
                        panel.Pending = entry.Key;
                        panel.ConfirmUntil = panel.MessageUntil = now + 5;
                        panel.Message = response = $"Potwierdź • {entry.Label}  {entry.Value}";
                        Render(player, panel, rows);
                        return true;
                    }
                    panel.Pending = null;
                    message = entry.Run == null ? entry.Hint ?? (entry.Label + " " + entry.Value) : entry.Run();
                    break;
                default: return false;
            }
            panel.Pending = null;
            if (!string.IsNullOrEmpty(message))
            {
                panel.Message = response = Ui.StripTags(message);
                panel.MessageUntil = now + 3;
            }
            if (!p.Career.Quiet) player.PlayBeepSound();
            Render(player, panel, action is "gora" or "dol" ? rows : null);
            return true;
        }

        public bool SetText(Player player, string input, out string response)
        {
            response = "Otwórz tablet i wpisz do 80 znaków.";
            if (!panels.TryGetValue(player, out var panel) || string.IsNullOrWhiteSpace(input) || input.Length > 80) return false;
            panel.Entry = input.Trim();
            panel.MessageUntil = 0;
            panel.Pending = null;
            Render(player, panel);
            response = "Uzupełniono pole tabletu.";
            return true;
        }

        private void Render(Player player, Panel panel, List<Entry> rows = null)
        {
            panel.NextRender = NetworkTime.time + .6;
            var p = plugin.Profiles.Get(player);
            if (p == null) { Close(player); return; }
            rows ??= Entries(player, p, panel);
            panel.Row = Math.Max(0, Math.Min(rows.Count - 1, panel.Row));
            var selected = rows.ElementAtOrDefault(panel.Row);
            panel.LastKey = selected?.Key;
            string message = panel.MessageUntil > NetworkTime.time ? panel.Message : selected?.Hint;
            string accent = Wardrobe.Equipped(plugin.Config, p, StyleSlot.Tablet)?.Color ?? Accent;
            string title = panel.Page.Length == 0 ? Sections[panel.Tab] : panel.Page.Split('/').Last();
            if (Sections[panel.Tab] == "Rozwój" && Enum.TryParse(title, out SkillBranch branch))
                title = SkillTree.GetName(branch);
            if (title == "Tytul") title = "Tytuł";
            if (title == "Hud") title = "HUD";
            string output = Layout(Sections.Take(Count(player)).ToArray(), title, panel.Tab, panel.Row, p.Level,
                p.Coins, rows, accent, message, panel.Back.Count > 0);
            if (panel.Text.TextFormat != output) panel.Text.TextFormat = output;
        }

        private static string Clip(string text, int limit)
        {
            text = Ui.Safe(Ui.StripTags(text ?? "")).Replace('\n', ' ').Replace('\r', ' ');
            return text.Length <= limit ? text : text.Substring(0, limit - 1) + "…";
        }

        private static string Layout(string[] tabs, string title, int tab, int row, int level, long balance,
            List<Entry> items, string color, string message, bool nested)
        {
            int start = row / 5 * 5, firstTab = Math.Max(0, Math.Min(tab - 2, tabs.Length - 5));
            var text = new StringBuilder("<align=left><size=18><line-height=2.3em>")
                .AppendLine($"<color={color}><b>zCORE</b></color>    /    {Clip(title, 19)}<pos=52%>LVL {level}<pos=69%><color={color}>{balance} zC</color><pos=91%><size=14>{DateTime.Now:HH:mm}</size>")
                .AppendLine($"<size=14><color={Muted}>APLIKACJE<pos=28%>{(nested ? "‹  WSTECZ" : "WYBÓR")}<pos=84%>{(items.Count == 0 ? 0 : row + 1)} / {items.Count}</color></size>");
            for (int i = 0; i < 5; i++)
            {
                int k = firstTab + i;
                if (k < tabs.Length) text.Append(Ui.Color(tabs[k], k == tab ? color : Muted));
                if (start + i < items.Count)
                {
                    var item = items[start + i];
                    bool selected = start + i == row;
                    var name = Clip(item.Label, string.IsNullOrEmpty(item.Value) ? 36 : 24);
                    text.Append($"<pos=28%><color={(selected ? color : "#E8F0F6")}>{(selected ? "› " : "  ")}{name}<pos=80%><size=15>{Clip(item.Value, 11)}</size></color>");
                }
                else if (items.Count == 0 && i == 0) text.Append("<pos=28%>Brak pozycji");
                text.AppendLine();
            }
            string footer = message ?? "← →  Aplikacja      ↑ ↓  Wybór      Enter  Otwórz      .tablet  Schowaj";
            text.Append($"<size=14><color={color}>{Clip(footer, 70)}</color></size></line-height></size></align>");
            return text.ToString();
        }

        public static string Layout(int tab, int row, int level, long balance, IReadOnlyList<ShopProduct> items,
            Func<ShopProduct, string> value, string message) =>
            Layout(Sections, "Sklep", tab, row, level, balance, items.Select(x => new Entry(x.Id, x.Name, value(x))).ToList(),
                Accent, items.Count == 0 ? "Brak produktów" : message, false);
    }
}
