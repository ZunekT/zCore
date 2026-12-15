using System;
using System.Collections.Generic;
using System.Linq;
using Exiled.API.Features;
using zCore.API;
using zCore.Data;

namespace zCore.Features
{
    public sealed partial class Tablet
    {
        private static Entry Link(Panel panel, string title, string path = null, string value = "›", string hint = null) =>
            new(path ?? title, title, value, () => panel.Navigate(path ?? title), false, hint);
        private static Entry Info(string text, string value = "", string hint = null) =>
            new(text, text, value, null, false, hint ?? text + "  " + value);

        private List<Entry> Entries(Player player, PlayerProfile p, Panel panel)
        {
            if (panel.Tab >= Count(player))
            {
                panel.Tab = panel.Row = 0;
                panel.Page = "";
                panel.Back.Clear();
                panel.Entry = null;
                panel.MessageUntil = 0;
                panel.Pending = null;
            }
            var c = plugin.Config;
            var rows = new List<Entry>();
            string page = panel.Page;
            switch (panel.Tabs[panel.Tab])
            {
                case "Pulpit":
                    rows.Add(Info(Cosmetic.Signature(c, p), "P" + p.Prestige));
                    rows.Add(Info("Do awansu", plugin.Levels.IsMaxLevel(p) ? "MAX" : (plugin.Levels.GetRequiredXp(p.Level) - p.Xp) + " XP"));
                    rows.Add(Info("Specjalizacja", p.Specialization ?? "—", "Zmiana w lobby lub jako obserwator • .spec"));
                    rows.Add(new Entry("incident", plugin.Incidents.Status, "›", () =>
                    {
                        plugin.Incidents.Interact(player, out var response);
                        return response;
                    }, hint: plugin.Incidents.Current == Incident.None ? RoundEvents.GetName(plugin.RoundEvents.Current) :
                        c.Incidents[plugin.Incidents.Current].Goal));
                    rows.Add(new Entry("daily", "Nagroda dzienna", plugin.Daily.CanClaim(p, DateTime.Now) ? "Odbierz" : "—", () =>
                    {
                        if (!plugin.Daily.TryClaim(p, DateTime.Now, out long amount, out string error)) return error;
                        plugin.Achievements.Check(player);
                        return $"+{amount} zCoin";
                    }));
                    break;
                case "Sklep":
                    return ShopEntries(player, p, panel);
                case "Rozwój":
                    if (page == "")
                    {
                        rows.Add(Link(panel, "Mistrzostwo", value: p.Specialization == null ? "—" : $"M{Mastery.Level(c, p, p.Specialization)}"));
                        foreach (SkillBranch branch in Enum.GetValues(typeof(SkillBranch)))
                            rows.Add(Link(panel, SkillTree.GetName(branch), branch.ToString(), $"{plugin.Skills.GetSpent(p, branch)} pkt",
                                $"Wolne punkty • {plugin.Skills.GetFree(p)}"));
                    }
                    else if (page == "Mistrzostwo")
                    {
                        foreach (var spec in c.Specializations)
                        {
                            int level = Mastery.Level(c, p, spec.Id);
                            rows.Add(Info((spec.Id == p.Specialization ? "◆ " : "") + spec.Name, $"M{level}/50",
                                $"{Mastery.Points(p, spec.Id)} pkt • +{spec.Amount} {spec.Detail}"));
                        }
                    }
                    else if (Enum.TryParse(page, out SkillBranch branch))
                    {
                        foreach (var skill in c.SkillTree.Where(x => x.Branch == branch))
                        {
                            int rank = plugin.Skills.GetRank(p, skill);
                            rows.Add(new Entry(skill.Id + "/" + rank, skill.Name.Split(':')[0], $"{rank}/{skill.MaxRank}", () =>
                            {
                                if (!plugin.Skills.TryLearn(p, skill, out string error)) return error;
                                plugin.Upgrades.Apply(player);
                                plugin.Speed.Apply(player);
                                plugin.Achievements.Check(player);
                                return "Rozwinięto • " + skill.Name;
                            }, true, $"{rank + 1} pkt • {skill.Name}"));
                        }
                    }
                    break;
                case "Kontrakty":
                    var a = plugin.Contracts.Get(p.UserId);
                    if (a != null)
                    {
                        rows.Add(Info(a.Name, a.Status, plugin.Contracts.Describe(p.UserId)));
                        if (!a.Done && !a.Declined)
                        {
                            if (!a.Swapped) rows.Add(new Entry("reroll", "Przelosuj kontrakt", "1×", () =>
                                plugin.Contracts.Change(player, false) ? "Nowy kontrakt" : "Niedostępne", true));
                            rows.Add(new Entry("decline", "Odrzuć kontrakt", "", () =>
                                plugin.Contracts.Change(player, true) ? "Odrzucono" : "Niedostępne", true));
                        }
                    }
                    foreach (bool week in new[] { false, true })
                        foreach (var m in plugin.Missions.GetToday(p, DateTime.Now, week))
                            rows.Add(Info((week ? "T • " : "D • ") + m.Key.Name, m.Value.IsDone ? "✓" : $"{m.Value.Progress}/{m.Key.Goal}",
                                $"{m.Key.Name} • {c.Reward(m.Key.Coins)} zC + {m.Key.Xp} bazowych XP"));
                    break;
                case "Osiągnięcia":
                    foreach (var path in c.AchievementPaths)
                    {
                        var tier = path.Tiers.OrderBy(x => x.Goal).FirstOrDefault(t => !p.Achievements.Contains(path.GetKey(t)));
                        if (tier == null) rows.Add(Info(path.Tiers.LastOrDefault()?.Name ?? path.Id, "MAX"));
                        else rows.Add(Info(tier.Name, $"{plugin.Achievements.GetProgress(p, path.Stat)}/{tier.Goal}",
                            $"{path.Stat} • nagroda {c.Reward(tier.Reward)} zC"));
                    }
                    if (c.SecretsEnabled)
                        foreach (var secret in RoundReport.Secrets)
                            rows.Add(Info(p.Secrets.Contains(secret.Key) ? secret.Value : "Sekret  /  ? ? ?", p.Secrets.Contains(secret.Key) ? "✓" : "—"));
                    break;
                case "Battle Pass":
                    return PassEntries(player, p, panel);
                case "Wygląd":
                    return Styles(p, panel);
                case "Statystyki":
                    return Cards(player, p, panel);
                case "Honor":
                case "Gildia":
                    return Social(player, p, panel);
                case "Skrzynka":
                    return MailEntries(player, p, panel);
                case "Ustawienia":
                    if (page == "Kolejność") return OrderEntries(p, panel);
                    void Option(string key, string name, string value, Action change) =>
                        rows.Add(new Entry(key, name, value, () =>
                        {
                            change();
                            plugin.Profiles.Save(p);
                            return "Zapisano ustawienia";
                        }));
                    rows.Add(Link(panel, "Kolejność aplikacji", "Kolejność"));
                    Option("lock", "Ekran blokady", p.Career.SkipLockScreen ? "Wył." : "Wł.",
                        () => p.Career.SkipLockScreen = !p.Career.SkipLockScreen);
                    if (p.IsPersistent) Option("private", "Karta profilu", p.Career.HideCard ? "Prywatna" : "Publiczna",
                        () => p.Career.HideCard = !p.Career.HideCard);
                    Option("beep", "Dźwięki tabletu", p.Career.Quiet ? "Wył." : "Wł.", () => p.Career.Quiet = !p.Career.Quiet);
                    Option("hud", "Widoczność HUD", p.Career.HideHud ? "Ukryty" : "Z gry", () => p.Career.HideHud = !p.Career.HideHud);
                    Option("mode", "Układ HUD", p.Career.Compact ? "Mini" : "Z gry", () => p.Career.Compact = !p.Career.Compact);
                    Option("anchor", "Pozycja HUD", new[] { "Z gry", "Dół", "Góra" }[p.Career.HudAnchor],
                        () => p.Career.HudAnchor = (p.Career.HudAnchor + 1) % 3);
                    rows.Add(Info("Motywy • zakładka Wygląd"));
                    break;
                case "Aplikacje":
                    foreach (var app in plugin.Api.Tablet.Items.Where(x => CoreApi.Safe(() => x.Available(player), false)))
                    {
                        var detail = CoreApi.Safe(() => app.Read(player), "Aplikacja niedostępna");
                        rows.Add(new Entry(app.Id, app.Name, "›", () =>
                            plugin.Api.Tablet.Has(app) && CoreApi.Safe(() => app.Available(player), false) && app.Activate != null
                                ? CoreApi.Safe(() => app.Activate(player), "Błąd aplikacji") : detail, app.Activate != null, detail));
                    }
                    if (rows.Count == 0) rows.Add(Info("Brak dodatkowych aplikacji"));
                    break;
                case "Admin": return AdminEntries(player, panel);
            }
            return rows;
        }

        private List<Entry> Styles(PlayerProfile p, Panel panel)
        {
            var c = plugin.Config;
            var rows = new List<Entry>();
            if (panel.Page == "")
            {
                rows.Add(Link(panel, "Oferta tygodnia"));
                rows.Add(Link(panel, "Kolekcja sezonu"));
                foreach (StyleSlot slot in Enum.GetValues(typeof(StyleSlot)))
                    rows.Add(Link(panel, slot == StyleSlot.Tytul ? "Tytuł" : slot == StyleSlot.Hud ? "HUD" : slot.ToString(), slot.ToString()));
                rows.Add(new Entry("reset", "Przywróć wygląd", "", () =>
                {
                    p.TitleId = p.BadgeId = p.ColorId = null;
                    p.Career.Styles.Clear();
                    plugin.Profiles.Save(p);
                    return "Przywrócono wygląd";
                }, true));
                return rows;
            }
            var date = DateTime.Today;
            foreach (var x in c.Cosmetics.Where(x => x.Secret == null || p.Secrets.Contains(x.Secret)))
            {
                bool offered = Wardrobe.OnSale(x, date, p.Season);
                if (panel.Page == "Oferta tygodnia" ? !offered || !x.Rotating :
                    panel.Page == "Kolekcja sezonu" ? !offered || x.SeasonCycle == 0 : x.Slot.ToString() != panel.Page) continue;
                string state = Wardrobe.Requirement(x, p, c, date);
                rows.Add(new Entry(x.Id + "/" + state, x.Name, state, () =>
                {
                    Wardrobe.Equip(plugin, p, x, true, out string result);
                    return result;
                }, true, $"{x.Slot} • {x.Rarity} • {state}") { Style = x });
            }
            return rows;
        }

        private List<Entry> ShopEntries(Player player, PlayerProfile p, Panel panel)
        {
            string Category(ShopProduct item) => item.IsPermanent() ? "Ulepszenia" : item.Audience == Audience.Scp ? "SCP" :
                item.Type == ProductType.Item || item.Type == ProductType.HackingDevice || item.Type == ProductType.Mine ? "Ekwipunek" : "Efekty";
            var rows = new List<Entry>();
            if (panel.Page == "")
            {
                rows.Add(new Entry("search", "Wyszukaj", "›", () =>
                {
                    panel.Navigate("Szukaj");
                    panel.Entry = null;
                    panel.Editor = new TabletKeyboard("");
                    return null;
                }));
                rows.Add(Link(panel, "Koszyk", value: $"{panel.Cart.Count}/{Basket.Limit}"));
                foreach (var category in new[] { "Ekwipunek", "Efekty", "Ulepszenia", "SCP", "Ulubione", "Promocje" })
                    rows.Add(Link(panel, category));
                return rows;
            }
            if (panel.Page == "Koszyk") return CartEntries(player, p, panel);
            if (panel.Page == "Szukaj")
                rows.Add(new Entry("edit-query", "Szukaj • " + (panel.Entry ?? "wszystko"), "Edytuj", () =>
                {
                    panel.Editor = new TabletKeyboard(panel.Entry);
                    return null;
                }));
            foreach (var item in plugin.Shop.Products)
            {
                bool favorite = p.Career.Favorites.Contains(item.Id);
                bool promotion = plugin.Shop.Promotion(item);
                if (panel.Page == "Szukaj" ? !Basket.Matches(item, panel.Entry) :
                    panel.Page == "Ulubione" ? !favorite : panel.Page == "Promocje" ? !promotion : Category(item) != panel.Page) continue;
                long price = plugin.Shop.GetPrice(p, item);
                int wait = Math.Max(0, item.AvailableAfter - (int)Round.ElapsedTime.TotalSeconds);
                string value = item.Limit > 0 && plugin.Shop.GetPurchaseCount(p, item) >= item.Limit ? "MAX" :
                    !plugin.Levels.MeetsLevel(p, item.RequiredLevel) ? "L" + item.RequiredLevel :
                    wait > 0 && !item.IsPermanent() ? $"{wait / 60}:{wait % 60:00}" : price + " zC";
                bool ready = value.EndsWith(" zC", StringComparison.Ordinal);
                rows.Add(new Entry(item.Id + "/" + price, (favorite ? "★ " : "") + item.Name, value, () =>
                {
                    if (!ready) return "Produkt niedostępny • " + value;
                    if (plugin.Shop.GetPrice(p, item) != price) return "Cena uległa zmianie.";
                    if (!plugin.Shop.TryBuy(player, item, out string result)) return result;
                    panel.Cart.Remove(item.Id);
                    plugin.Achievements.Check(player);
                    return $"Kupiono {item.Name} • {price} zCoin";
                }, ready, $"{(promotion ? "Promocja • " : "")}{item.Name} • F6 ulubione") { Product = item });
            }
            if (panel.Page == "Szukaj" && rows.Count == 1) rows.Add(Info("Brak wyników"));
            return rows;
        }
    }
}
