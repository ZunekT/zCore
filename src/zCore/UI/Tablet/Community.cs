using System;
using System.Collections.Generic;
using System.Linq;
using Exiled.API.Features;
using zCore.Commands;
using zCore.Data;

namespace zCore.Features
{
    public sealed partial class Tablet
    {
        private List<Entry> Social(Player player, PlayerProfile p, Panel panel)
        {
            var rows = new List<Entry>();
            var others = Player.List.Where(x => x != player && x.IsConnected && !x.IsHost && !x.IsNPC &&
                !string.IsNullOrEmpty(x.UserId) && !x.DoNotTrack).OrderBy(x => x.Id).ToArray();
            if (panel.Tabs[panel.Tab] == "Honor")
            {
                if (panel.Page == "")
                {
                    rows.Add(Info("Reputacja", p.Career.Reputation.ToString()));
                    foreach (var target in others)
                    {
                        var other = plugin.Profiles.Get(target);
                        if (other?.Career.Ballot == null || other.Career.Ballot != p.Career.Ballot ||
                            p.Career.VoteUntil < DateTime.UtcNow.Ticks || p.Career.Voted == p.Career.Ballot) continue;
                        rows.Add(Link(panel, target.Nickname, target.UserId + "/Wyróżnij"));
                    }
                    foreach (string reason in Honor.Categories)
                        rows.Add(Info(reason, p.Career.Honor.TryGetValue(reason, out int n) ? n.ToString() : "0"));
                }
                else
                {
                    var target = others.FirstOrDefault(x => x.UserId + "/Wyróżnij" == panel.Page);
                    if (target == null) return rows;
                    foreach (var name in Honor.Categories)
                        rows.Add(new Entry(target.UserId + name, name, "＋1", () =>
                        {
                            if (!plugin.Honor.Vote(p, plugin.Profiles.Get(target), Array.IndexOf(Honor.Categories, name), DateTime.UtcNow))
                                return "Nie można wyróżnić tej osoby.";
                            Ui.Notify(target, Overlay.Green, "WYRÓŻNIENIE", name);
                            return "Przyznano wyróżnienie.";
                        }, true, "Wyróżnij • " + target.Nickname));
                }
                return rows;
            }
            var service = plugin.Guilds;
            var guild = service.Of(p);
            if (panel.Page == "Liga")
                return service.Top(p.Season).Select(g => Info(g.Label, $"{g.Score} pkt")).ToList();
            if (panel.Page == "Historia") return guild?.Activity.Select(s => Info(s)).ToList() ?? rows;
            if (panel.Page == "Zaproszenia")
            {
                if (guild?.Owner == p.UserId)
                    foreach (var target in others.Where(t => service.Of(plugin.Profiles.Get(t)) == null))
                        rows.Add(new Entry(target.UserId, target.Nickname, "Zaproś", () =>
                        {
                            if (!service.Invite(p, plugin.Profiles.Get(target))) return "Brak wolnych miejsc lub zaproszenie już wysłane.";
                            Ui.Notify(target, Overlay.Blue, "GILDIA", $"{guild.Label} • .gildia dolacz");
                            return "Wysłano zaproszenie.";
                        }, true));
                return rows;
            }
            if (guild == null)
            {
                var tag = service.Invitation(p);
                if (tag != null) rows.Add(new Entry("join" + tag, "Dołącz do " + tag, "", () =>
                    service.Join(p) ? "Dołączono" : "Nie udało się dołączyć do gildii", true));
                string input = panel.Entry ?? "";
                rows.Add(new Entry("new" + input, "Utwórz gildię", $"{plugin.Config.GuildPrice} zC", () =>
                {
                    var parts = input.Split(new[] { ' ' }, 2);
                    return parts.Length == 2 && service.Create(p, parts[0], parts[1]) ? "Utworzono gildię" : "Sprawdź tag, nazwę i saldo.";
                }, true, input == "" ? "Wpisz • TAG Nazwa gildii" : input));
            }
            else
            {
                rows.Add(Info(guild.Label, "LVL " + guild.Level));
                rows.Add(Info("Kontrakty tygodnia", $"{guild.Weekly(DateTime.Today)}/{plugin.Config.GuildWeeklyGoal}"));
                rows.Add(Info("Premia bojowa", $"{service.Combat(p)}%"));
                rows.Add(Info("Kolekcja", $"{guild.Collection.Count}/4"));
                if (guild.Owner == p.UserId) rows.Add(Link(panel, "Zaproszenia"));
                rows.Add(Link(panel, "Historia"));
                rows.Add(new Entry("leave" + guild.Tag, "Opuść " + guild.Tag, "", () =>
                    service.Leave(p) ? "Opuszczono gildię" : "Nie udało się opuścić gildii", true,
                    "Ostatni członek rozwiązuje gildię. Właściciela zastąpi następca."));
            }
            rows.Add(Link(panel, "Liga"));
            return rows;
        }

        private string AdminRun(Player player, params string[] args)
        {
            if (!IsAdmin(player)) return "Brak uprawnienia.";
            AdminCommand.Run(plugin, new ArraySegment<string>(args), player, player.Nickname, out string response);
            return response;
        }

        private List<Entry> AdminEntries(Player player, Panel panel)
        {
            var rows = new List<Entry>();
            if (!IsAdmin(player)) return rows;
            if (panel.Page.StartsWith("api/", StringComparison.Ordinal)) return ExtensionAdmin(player, panel.Page);
            switch (panel.Page)
            {
                case "":
                    foreach (var tab in new[] { "Ekonomia", "Gracze", "Wydarzenia", "Kody", "Wydajność", "Audyt", "Konfiguracja" })
                        rows.Add(Link(panel, tab));
                    foreach (var extension in plugin.Api.AdminTabs.Items)
                        rows.Add(Link(panel, extension.Name, "api/" + extension.InstanceKey));
                    break;
                case "Wydajność":
                    rows.Add(Info("Czasy w ms • wybierz moduł"));
                    foreach (var metric in plugin.Admin.Measurements())
                        rows.Add(new Entry("time:" + metric.Label, metric.Label, hint: metric.Text));
                    rows.Add(Info("Kolejka profili", plugin.Profiles.PendingSaves.ToString()));
                    rows.Add(Info("Otwarte tablety", panels.Count.ToString()));
                    rows.Add(Info("Profile w pamięci", plugin.Profiles.LoadedProfiles.Count.ToString()));
                    rows.Add(Info("Pamięć zarządzana", $"{GC.GetTotalMemory(false) / 1048576} MB"));
                    break;
                case "Ekonomia":
                    return plugin.Economy.Lines().Select(x => Info(x)).ToList();
                case "Audyt":
                    return plugin.Admin.Recent.Select(x => Info(x)).ToList();
                case "Gracze":
                    foreach (var target in Player.List.Where(x => x.IsConnected && !x.IsNPC && !x.IsHost && !x.DoNotTrack && x.UserId != null).OrderBy(x => x.Id))
                        rows.Add(Link(panel, target.Nickname, target.UserId + "/Profil", "#" + target.Id));
                    break;
                case "Wydarzenia":
                    rows.Add(new Entry("stop", "Zakończ incydent", "", () => AdminRun(player, "incydent", "stop"), true));
                    foreach (var kv in plugin.Config.Incidents)
                        rows.Add(new Entry(kv.Key.ToString(), kv.Value.Name, kv.Value.Duration + " s", () =>
                            AdminRun(player, "incydent", kv.Key.ToString()), true, kv.Value.Goal));
                    foreach (var app in plugin.Api.Events.Items)
                        rows.Add(new Entry(app.Id, app.Name, "API", () => AdminRun(player, "incydent", app.Id), true));
                    rows.Add(new Entry("stop-round", "Zakończ event rundy", "", () => AdminRun(player, "runda", "stop"), true));
                    foreach (RoundEventType kind in Enum.GetValues(typeof(RoundEventType)))
                        if (kind != RoundEventType.None)
                            rows.Add(new Entry("round" + kind, RoundEvents.GetName(kind), "Runda", () =>
                                AdminRun(player, "runda", ((int)kind).ToString()), true));
                    break;
                case "Kody":
                    string input = panel.Entry ?? "";
                    rows.Add(new Entry("add" + input, "Dodaj kod", "", () =>
                    {
                        var parts = input.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                        return parts.Length == 4 ? AdminRun(player, "kod", "dodaj", parts[0], parts[1], parts[2], parts[3]) :
                            "Wpisz • KOD kwota limit dni";
                    }, true, input.Length == 0 ? "Wpisz • KOD kwota limit dni" : input));
                    foreach (var code in plugin.Promotions.List())
                        rows.Add(new Entry("del" + code.Name, "Usuń " + code.Name, code.Remaining, () =>
                            AdminRun(player, "kod", "usun", code.Name), true, code.Description));
                    break;
                case "Konfiguracja":
                    rows.Add(new Entry("mode", "Zapis ustawień", panel.SaveFlags ? "YAML" : "Sesja", () =>
                    {
                        panel.SaveFlags = !panel.SaveFlags;
                        return panel.SaveFlags ? "Kolejne zmiany trafią do YAML." : "Kolejne zmiany wygasną po restarcie.";
                    }));
                    void Toggle(string key, string name, bool enabled, Action<bool> set)
                    {
                        bool persist = panel.SaveFlags;
                        string target = enabled ? "Wył." : "Wł.";
                        rows.Add(new Entry(key + enabled + persist, name, (enabled ? "Wł." : "Wył.") + " → " + target, () =>
                        {
                            if (!IsAdmin(player)) return "Brak uprawnień.";
                            string actor = player.DoNotTrack ? "DNT" : player.Nickname;
                            string change = $"{key}={!enabled} • {(persist ? "YAML" : "sesja")}";
                            try
                            {
                                if (persist) SystemSettings.SaveTabletFlag(System.IO.Path.Combine(Paths.Configs, "zCore"), key, !enabled);
                                set(!enabled);
                            }
                            catch (Exception ex)
                            {
                                plugin.Admin.Audit(actor, change, false);
                                Log.Error($"Zapis ustawienia {key}: {ex.Message}");
                                return "Błąd zapisu. Ustawienie pozostało bez zmian.";
                            }
                            plugin.Admin.Audit(actor, change, true);
                            return persist ? "Zapisano w YAML." : "Zmieniono do restartu serwera.";
                        }, true, persist ? "Trwała zmiana w YAML" : "Zmiana działa do restartu serwera"));
                    }
                    var c = plugin.Config;
                    Toggle(nameof(Config.IncidentsEnabled), "Losowe incydenty", c.IncidentsEnabled, x => c.IncidentsEnabled = x);
                    Toggle(nameof(Config.SummaryEnabled), "Raport rundy", c.SummaryEnabled, x => c.SummaryEnabled = x);
                    Toggle(nameof(Config.ShowXpHints), "Informacje XP", c.ShowXpHints, x => c.ShowXpHints = x);
                    Toggle(nameof(Config.ShowTopOnRoundEnd), "Ranking po rundzie", c.ShowTopOnRoundEnd, x => c.ShowTopOnRoundEnd = x);
                    break;
                default:
                    bool writing = panel.Page.EndsWith("/Wiadomość", StringComparison.Ordinal);
                    var subject = Player.List.FirstOrDefault(x => x.IsConnected && !x.DoNotTrack && !x.IsNPC &&
                        !x.IsHost && x.UserId != null && x.UserId + (writing ? "/Wiadomość" : "/Profil") == panel.Page);
                    var p = plugin.Profiles.Get(subject);
                    if (p?.IsPersistent != true) return rows;
                    if (writing)
                    {
                        string message = panel.Entry;
                        rows.Add(Info("Do • " + subject.Nickname));
                        rows.Add(new Entry("write", "Treść wiadomości", "Edytuj", () =>
                        {
                            panel.Editor = new TabletKeyboard(panel.Entry);
                            return null;
                        }, hint: message ?? "Wybierz Wpisz, aby otworzyć klawiaturę."));
                        if (!string.IsNullOrWhiteSpace(message))
                            rows.Add(new Entry("send/" + p.UserId + "/" + message, "Wyślij do " + subject.Nickname, "", () =>
                            {
                                if (!IsAdmin(player) || !subject.IsConnected || subject.DoNotTrack ||
                                    subject.UserId != p.UserId || !TabletKeyboard.Valid(message, plugin.Config.TabletBlockedWords))
                                    return "Wiadomość niedostępna.";
                                bool ok = DeliverMail(plugin.Profiles, p, message, DateTime.Now);
                                plugin.Admin.Audit(player.DoNotTrack ? "DNT" : player.Nickname, "Poczta • " + subject.Id, ok);
                                if (!ok) return "Błąd zapisu wiadomości.";
                                panel.Entry = null;
                                Ui.Notify(subject, Overlay.Blue, "POCZTA", "Nowa wiadomość w tablecie.");
                                return "Wiadomość wysłana.";
                            }, true, message));
                        break;
                    }
                    rows.Add(Info(subject.Nickname, "LVL " + p.Level));
                    rows.Add(Info("Saldo", p.Coins + " zC"));
                    rows.Add(Info("Reputacja", p.Career.Reputation.ToString()));
                    rows.Add(Info("Specjalizacja", p.Specialization ?? "—"));
                    rows.Add(new Entry("message/" + p.UserId, "Napisz wiadomość", "›", () =>
                    {
                        panel.Entry = null;
                        return panel.Navigate(p.UserId + "/Wiadomość");
                    }));
                    if (!int.TryParse(panel.Entry ?? "10", out int amount) || amount < 1 || amount > 1000000)
                    {
                        rows.Add(Info("Nieprawidłowa kwota", "", ".tablet wpisz [kwota od 1 do 1000000]"));
                        break;
                    }
                    foreach (string op in new[] { "dodaj", "usun", "xp" })
                        rows.Add(new Entry(op + p.UserId + "/" + amount, op + " • " + subject.Nickname, amount.ToString(), () =>
                        {
                            if (!subject.IsConnected || subject.UserId != p.UserId || subject.DoNotTrack) return "Profil niedostępny.";
                            return AdminRun(player, op, subject.Id.ToString(), amount.ToString());
                        }, true, "Wpisz • kwota, domyślnie 10"));
                    break;
            }
            return rows;
        }
    }
}
