using System;
using System.Collections.Generic;
using System.Linq;
using CommandSystem;
using Exiled.API.Features;
using zCore.Data;
using zCore.Features;

namespace zCore.Commands
{
    [CommandHandler(typeof(ClientCommandHandler))]
    public class PassCommand : PlayerCommand
    {
        // Tyle najbliższych poziomów widać bez ".pass lista".
        private const int Preview = 5;

        public override string Command => "pass";

        public override string[] Aliases => new[] { "battlepass", "karnet" };

        public override string Description => "Battle pass: .pass [odbierz/premium/lista]";

        protected override bool Run(Plugin plugin, Player player, PlayerProfile profile, ArraySegment<string> arguments, out string response)
        {
            if (!plugin.Staff.On("pass", player)) { response = "Battle pass jest chwilowo wyłączony."; return false; }
            if (!plugin.Config.PassEnabled)
            {
                response = "Battle pass jest wyłączony.";
                return false;
            }

            switch (arguments.FirstOrDefault()?.ToLowerInvariant())
            {
                case null:
                    response = Format(plugin, profile, false);
                    return true;

                case "lista":
                    response = Format(plugin, profile, true);
                    return true;

                case "odbierz":
                    return Claim(plugin, player, profile, out response);

                case "premium":
                    if (arguments.Count < 2 || !string.Equals(arguments.Last(), "tak", StringComparison.OrdinalIgnoreCase))
                    {
                        response = $"Premium kosztuje {Ui.Coins(plugin.Config.PassPremiumPrice)} i działa do końca sezonu ({plugin.Seasons.TimeLeftText}). Potwierdzenie: {Ui.Highlight(".pass premium tak")}";
                        return true;
                    }

                    if (!plugin.Pass.TryBuyPremium(profile, out response))
                        return false;

                    response = $"{Ui.Good("Masz premium!")} Nagrody do odebrania: {plugin.Pass.GetAvailable(profile).Count}. {Ui.Highlight(".pass odbierz")}";
                    return true;

                default:
                    response = "Użycie: .pass, .pass odbierz, .pass premium, .pass lista";
                    return false;
            }
        }

        private static bool Claim(Plugin plugin, Player player, PlayerProfile profile, out string response)
        {
            List<PassReward> claimed = plugin.Pass.Claim(player, profile, out string itemProblem);

            if (claimed.Count == 0)
            {
                response = itemProblem == null ? "Nie masz nic do odebrania." : $"Nie udało się odebrać nagród: {itemProblem}";
                return false;
            }

            List<string> lines = new List<string> { Ui.Title("ODEBRANE NAGRODY") };
            lines.AddRange(claimed.Select(r => $"  {Ui.Muted($"Poziom {r.Tier}:")} {Ui.Good(r.Describe())}"));

            if (itemProblem != null)
                lines.Add($"\n{Ui.Bad(itemProblem)}");

            response = string.Join("\n", lines);
            return true;
        }

        private static string Format(Plugin plugin, PlayerProfile profile, bool all)
        {
            BattlePass pass = plugin.Pass;
            int tier = pass.GetTier(profile);
            int perTier = Math.Max(1, plugin.Config.PassXpPerTier);
            long progress = tier >= pass.MaxTier ? perTier : profile.SeasonXp - (long)tier * perTier;

            List<string> lines = new List<string>
            {
                Ui.Title($"BATTLE PASS, SEZON {plugin.Seasons.Number}"),
                Ui.Row("Koniec", plugin.Seasons.TimeLeftText),
                Ui.Row("Poziom", $"<b>{tier}/{pass.MaxTier}</b> {Ui.Bar((double)progress / perTier)} {progress}/{perTier} XP"),
                Ui.Row("Premium", profile.HasPremiumPass ? Ui.Good("tak") : $"nie {Ui.Muted($"({plugin.Config.PassPremiumPrice} zCoin:")} {Ui.Highlight(".pass premium")}{Ui.Muted(")")}"),
                Ui.Section(all ? "Wszystkie nagrody" : "Najbliższe nagrody"),
            };

            IEnumerable<IGrouping<int, PassReward>> tiers = pass.Rewards(profile).Where(r => r.Tier > 0).GroupBy(r => r.Tier).OrderBy(g => g.Key);

            if (!all)
                tiers = tiers.Where(g => g.Key > tier).Take(Preview);

            foreach (IGrouping<int, PassReward> group in tiers)
            {
                IEnumerable<string> rewards = group.OrderBy(r => r.Premium).Select(r =>
                    (r.Premium ? Ui.Highlight("[premium] ") : string.Empty)
                    + (profile.ClaimedRewards.Contains(r.GetKey()) ? Ui.Muted(r.Describe() + " (odebrane)") : Ui.Color(r.Describe(), "#ffffff")));

                lines.Add($"  {Ui.Accent(group.Key + ".")} {string.Join("   ", rewards)}");
            }

            int available = pass.GetAvailable(profile).Count;

            if (available > 0)
                lines.Add($"\n{Ui.Good($"Do odebrania: {available}")} {Ui.Highlight(".pass odbierz")}");

            lines.Add($"\n{Ui.Muted("Wszystkie nagrody:")} {Ui.Highlight(".pass lista")}   {Ui.Muted("Ranking sezonu:")} {Ui.Highlight(".top sezon")}");
            return string.Join("\n", lines);
        }
    }
}
