using System;
using System.Collections.Generic;
using System.Linq;
using Exiled.API.Features;
using zCore.Data;

namespace zCore.Features
{
    public sealed partial class Tablet
    {
        private List<Entry> Cards(Player player, PlayerProfile self, Panel panel)
        {
            var c = plugin.Config;
            var rows = new List<Entry>();
            var page = panel.Page;
            if (page == "")
            {
                rows.Add(Link(panel, "Moja karta"));
                rows.Add(Link(panel, "Gablotka", value: $"{self.Career.Showcase.Count}/5"));
                rows.Add(Link(panel, "Gracze online"));
                rows.Add(Link(panel, "Historia rund", value: $"{self.Career.Rounds.Count}/30"));
                rows.Add(Info("Czas gry", $"{self.PlayMinutes} min"));
                rows.Add(Info("Rundy / zwycięstwa", $"{self.RoundsPlayed}/{self.Wins}"));
                rows.Add(Info("Zabójstwa / śmierci", $"{self.Kills}/{self.Deaths}"));
                rows.Add(Info("Kontrakty", self.Career.Contracts.ToString()));
                return rows;
            }
            if (page == "Historia rund") return self.Career.Rounds.Select(x => Info(x)).ToList();
            if (page == "Gablotka")
            {
                foreach (var badge in c.Cosmetics.Where(x => x.Slot == StyleSlot.Odznaka &&
                    (x.Owned(self) || self.Career.Showcase.Contains(x.Id))))
                {
                    bool pinned = self.Career.Showcase.Contains(badge.Id);
                    rows.Add(new Entry(badge.Id, badge.Name, pinned ? "Usuń" : "Przypnij", () =>
                    {
                        if (!self.Career.ToggleBadge(self, badge)) return "Wybierz do pięciu posiadanych odznak.";
                        plugin.Profiles.Save(self);
                        return "Zaktualizowano gablotkę.";
                    }));
                }
                return rows;
            }
            var owner = self;
            if (page != "Moja karta")
            {
                owner = null;
                foreach (var target in Player.List.Where(x => x != player && x.IsConnected && !x.IsHost &&
                    !x.IsNPC && !x.DoNotTrack && !string.IsNullOrEmpty(x.UserId)).OrderBy(x => x.Id))
                {
                    var p = plugin.Profiles.Cached(target.UserId);
                    if (!Career.Visible(p)) continue;
                    string path = p.Career.CardNumber + "/Karta";
                    if (page == "Gracze online") rows.Add(Link(panel, Ui.Safe(target.Nickname), path, "#" + target.Id));
                    else if (page == path) { owner = p; break; }
                }
                if (owner == null) return rows;
            }

            var career = owner.Career;
            string border = new[] { "◇", "◈", "◆", "◈" }[(int)(Mirror.NetworkTime.time * 2 % 4)];
            rows.Add(Info($"{border} {Cosmetic.Signature(c, owner)} {border}", $"LVL {owner.Level}"));
            rows.Add(Info("ID • " + (career.CardNumber ?? "sesja prywatna"), "P" + owner.Prestige));
            rows.Add(Info("Najczęściej • " + career.Favorite(c)));
            rows.Add(Info("Odznaki • " + career.Badges(c, owner)));
            rows.Add(Info("Reputacja", career.Reputation.ToString()));
            foreach (var award in plugin.Profiles.Rarest(owner, c))
                rows.Add(Info("★ " + award.Name, $"{award.Owners} os.", "Liczba profili z osiągnięciem • " + award.Owners));
            foreach (var pair in career.Roles.OrderByDescending(x => x.Value.Minutes))
            {
                var stats = pair.Value;
                rows.Add(Info(pair.Key, stats.Minutes + " min",
                    $"Eliminacje {stats.Kills}  /  zgony {stats.Deaths}  /  ucieczki {stats.Escapes}"));
            }
            return rows;
        }
    }
}
