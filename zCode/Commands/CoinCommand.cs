using System;
using System.Collections.Generic;
using System.Linq;
using CommandSystem;
using Exiled.API.Features;
using zCore.Data;
using zCore.Features.Coin;

namespace zCore.Commands
{
    [CommandHandler(typeof(ClientCommandHandler))]
    public class CoinCommand : PlayerCommand
    {
        public override string Command => "moneta";

        public override string[] Aliases => new[] { "monetka", "coin" };

        public override string Description => "Szanse i lista efektów monetki: .moneta lista";

        protected override bool Run(Plugin plugin, Player player, PlayerProfile profile, ArraySegment<string> arguments, out string response)
        {
            if (!plugin.Config.CoinEnabled)
            {
                response = "Monetka jest wyłączona na tym serwerze.";
                return false;
            }

            List<CoinEffect> effects = plugin.Coins.Enabled;
            Dictionary<CoinEffect, double> chances = plugin.Coins.GetChances(effects, profile);
            bool showList = string.Equals(arguments.FirstOrDefault(), "lista", StringComparison.OrdinalIgnoreCase);
            List<string> lines = new List<string> { Ui.Title(showList ? $"EFEKTY MONETKI ({chances.Count})" : "MONETKA") };

            if (showList)
            {
                foreach (IGrouping<CoinKind, KeyValuePair<CoinEffect, double>> kind in chances.GroupBy(c => c.Key.Kind).OrderBy(g => g.Key))
                {
                    lines.Add($"\n<b>{Ui.Color(CoinFlips.GetName(kind.Key).ToUpperInvariant(), CoinFlips.GetColor(kind.Key))}</b>");

                    foreach (KeyValuePair<CoinEffect, double> chance in kind.OrderBy(c => c.Key.Rarity))
                        lines.Add($"  {FormatRarity(chance.Key.Rarity)} {Ui.Color(chance.Key.Name, "#ffffff")} {Ui.Muted($"{chance.Value * 100:0.##}%")}");
                }

                response = string.Join("\n", lines);
                return true;
            }

            lines.Add($"  {Ui.Color("Rzuć monetą w trakcie rundy, a wylosujesz efekt.", "#ffffff")}");

            if (plugin.Config.CoinRequiresScp914)
                lines.Add($"  {Ui.Highlight("Zwykła moneta nic nie daje.")} {Ui.Color("Najpierw wrzuć ją do SCP-914 na ustawieniu Fine.", "#ffffff")}");

            if (plugin.Config.CoinUses > 0)
                lines.Add(Ui.Row("Rzuty jedną monetą", plugin.Config.CoinUses.ToString()));

            lines.Add(Ui.Section("Rodzaje"));

            foreach (IGrouping<CoinKind, KeyValuePair<CoinEffect, double>> kind in chances.GroupBy(c => c.Key.Kind).OrderBy(g => g.Key))
                lines.Add($"  {Ui.Color(CoinFlips.GetName(kind.Key), CoinFlips.GetColor(kind.Key))} {Ui.Muted($"{kind.Sum(c => c.Value) * 100:0.#}%")}");

            lines.Add(Ui.Section("Rzadkości"));

            foreach (IGrouping<CoinRarity, KeyValuePair<CoinEffect, double>> rarity in chances.GroupBy(c => c.Key.Rarity).OrderBy(g => g.Key))
                lines.Add($"  {FormatRarity(rarity.Key)} {Ui.Muted($"{rarity.Sum(c => c.Value) * 100:0.#}%")}");

            lines.Add($"\n{Ui.Muted("Wszystkie efekty:")} {Ui.Highlight(".moneta lista")}");

            response = string.Join("\n", lines);
            return true;
        }

        private static string FormatRarity(CoinRarity rarity) => Ui.Color($"[{CoinFlips.GetName(rarity)}]", CoinFlips.GetColor(rarity));
    }
}
