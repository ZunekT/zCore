using System;
using System.Collections.Generic;
using System.Linq;
using Exiled.API.Features;
using zCore.Data;

namespace zCore.Features
{
    public sealed partial class Tablet
    {
        private readonly Dictionary<Player, List<string>> notices = new();
        internal static string[] Order(IEnumerable<string> requested)
        {
            // Pulpit jest zawsze pierwszy, Admin zawsze ostatni i wymaga osobnego sprawdzenia uprawnień.
            var movable = Sections.Skip(1).Take(Sections.Length - 2).ToArray();
            return new[] { Sections[0] }.Concat(requested.Where(movable.Contains))
                .Concat(movable).Distinct().Concat(new[] { "Admin" }).ToArray();
        }

        internal static TabletScreen LockScreen(string nick, string emblem, string tag, DateTime now,
            string color, int mail, int notifications)
        {
            var s = new TabletScreen();
            s.Add(0, 0, 70, Ui.Color("<b>zCORE</b>   /   TERMINAL", color));
            s.Add(0, 93, 100, " × ", TabletAction.Close);
            s.Add(1, 38, 90, Ui.Color(now.ToString("dd.MM.yyyy"), Muted));
            s.Add(2, 39, 90, "<size=32><b>" + now.ToString("HH:mm") + "</b></size>");
            s.Add(3, 29, 100, Ui.Color("<b>" + Clip(nick, 26) + "</b>", color));
            s.Add(4, 36, 100, tag == null ? "Bez gildii" : Clip(emblem + "  [" + tag + "]", 20));
            s.Add(5, 23, 100, $"Poczta   {mail}     /     Powiadomienia   {notifications}");
            s.Add(6, 32, 68, Ui.Color("<b>   ODBLOKUJ   ›   </b>", color), TabletAction.Unlock);
            s.Add(7, 21, 100, Ui.Color("<size=14>Wskaż przycisk i kliknij lub naciśnij Enter</size>", Muted));
            return s;
        }

        private List<Entry> OrderEntries(PlayerProfile p, Panel panel)
        {
            var rows = new List<Entry>();
            foreach (var name in panel.Tabs.Skip(1).Take(panel.Tabs.Length - 2))
            {
                rows.Add(new Entry("pin/" + name, name, "↑", () =>
                {
                    int i = Array.IndexOf(panel.Tabs, name);
                    if (i <= 1) return "Aplikacja jest już pierwsza po pulpicie.";
                    (panel.Tabs[i], panel.Tabs[i - 1]) = (panel.Tabs[i - 1], panel.Tabs[i]);
                    panel.Tab = Array.IndexOf(panel.Tabs, "Ustawienia");
                    panel.Row = i - 2;
                    p.Career.AppOrder = panel.Tabs.Skip(1).Take(panel.Tabs.Length - 2).ToList();
                    plugin.Profiles.Save(p);
                    return "Przeniesiono wyżej.";
                }, hint: "Wybierz aplikację, aby przesunąć ją wyżej."));
            }
            rows.Add(new Entry("reset-order", "Przywróć układ", "", () =>
            {
                p.Career.AppOrder.Clear();
                panel.Tabs = Order(p.Career.AppOrder);
                panel.Tab = Array.IndexOf(panel.Tabs, "Ustawienia");
                plugin.Profiles.Save(p);
                return "Przywrócono kolejność.";
            }, true));
            return rows;
        }

        internal static bool DeliverMail(ProfileStore store, PlayerProfile target, string message, DateTime now)
        {
            if (target?.IsPersistent != true || store.Cached(target.UserId) != target ||
                string.IsNullOrWhiteSpace(message) || !TabletKeyboard.Valid(message, null)) return false;
            var previous = target.Career.Mail;
            target.Career.Mail = new[] { $"{now:dd.MM HH:mm} • {message}" }.Concat(previous).Take(20).ToList();
            if (store.Commit(new[] { target })) return true;
            target.Career.Mail = previous;
            return false;
        }

        internal void Remember(Player player, string title, string body)
        {
            if (player == null || !player.IsConnected || player.IsNPC || player.IsHost) return;
            if (!notices.TryGetValue(player, out var feed)) notices.Add(player, feed = new());
            feed.Insert(0, $"{DateTime.Now:HH:mm} • {Clip(title, 24)} • {Clip(body, 95)}");
            if (feed.Count > 20) feed.RemoveRange(20, feed.Count - 20);
        }

        private List<Entry> MailEntries(Player player, PlayerProfile p, Panel panel)
        {
            var feed = notices.TryGetValue(player, out var log) ? log : new List<string>();
            if (panel.Page == "")
                return new()
                {
                    Link(panel, "Od administracji", "Poczta", p.Career.Mail.Count.ToString()),
                    Link(panel, "Powiadomienia rundy", "Powiadomienia", feed.Count.ToString())
                };
            bool mail = panel.Page.StartsWith("Poczta", StringComparison.Ordinal);
            var messages = mail ? p.Career.Mail : feed;
            if (panel.Page.Contains("/"))
            {
                var rows = new List<Entry>();
                string body = panel.ReadMessage ?? "";
                for (int i = 0; i < body.Length; i += 28)
                    rows.Add(Info(body.Substring(i, Math.Min(28, body.Length - i))));
                return rows;
            }
            var entries = messages.Select(x => new Entry("read/" + x, x, "›", () =>
            {
                panel.ReadMessage = x;
                return panel.Navigate(panel.Page + "/Treść");
            })).ToList();
            if (entries.Count > 0) entries.Add(new Entry("clear/" + panel.Page + "/" + messages.Count + "/" + messages[0], "Wyczyść", "", () =>
            {
                messages.Clear();
                if (mail) plugin.Profiles.Save(p);
                return "Wyczyszczono.";
            }, true));
            return entries;
        }
    }
}
