using System.Collections.Generic;
using System.Linq;
using Exiled.API.Features;
using zCore.Data;

namespace zCore.Features
{
    public sealed partial class Tablet
    {
        private List<Entry> PassEntries(Player player, PlayerProfile p, Panel panel)
        {
            var c = plugin.Config;
            var pass = plugin.Pass;
            if (!c.PassEnabled) return new() { Info("Battle Pass jest wyłączony") };
            var rows = new List<Entry>();
            int level = pass.GetTier(p);
            if (panel.Page == "")
            {
                var ready = pass.GetAvailable(p);
                rows.Add(Info($"Sezon {p.Season} • {plugin.Seasons.TimeLeftText}", $"{level}/{pass.MaxTier}",
                    $"Postęp sezonu • {p.SeasonXp} XP"));
                if (ready.Count > 0)
                    rows.Add(new Entry("pass/" + p.Season + "/" + string.Join(",", ready.Select(x => x.Extension?.InstanceKey ?? x.GetKey())),
                        "Odbierz nagrody", ready.Count.ToString(), () =>
                        {
                            int claimed = pass.Claim(player, p, out var error).Count;
                            return $"Odebrano {claimed}/{ready.Count}" + (error == null ? "" : " • " + error);
                        }, true, "Nieodebrane przedmioty pozostaną dostępne."));
                else rows.Add(Info("Brak nagród do odebrania"));
                rows.Add(Link(panel, "Ścieżka darmowa"));
                rows.Add(Link(panel, "Ścieżka premium"));
                if (p.HasPremiumPass) rows.Add(Info("Premium", "Aktywne"));
                else rows.Add(new Entry("premium/" + p.Season, "Kup premium", c.PassPremiumPrice + " zC", () =>
                    pass.TryBuyPremium(p, out var error) ? "Premium aktywne." : error, true, "Ważne do końca tego sezonu."));
                return rows;
            }

            bool premium = panel.Page == "Ścieżka premium";
            foreach (var reward in pass.Rewards(p).Where(x => x.Tier > 0 && x.Premium == premium).OrderBy(x => x.Tier))
            {
                string state = p.ClaimedRewards.Contains(reward.GetKey()) ? "Odebrano" :
                    reward.Tier > level ? "Blokada" : premium && !p.HasPremiumPass ? "Premium" : "Gotowe";
                rows.Add(Info($"{reward.Tier}. {reward.Describe()}", state, reward.Describe()));
            }
            return rows;
        }
    }
}
