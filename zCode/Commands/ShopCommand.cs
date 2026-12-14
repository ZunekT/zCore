using System;
using System.Collections.Generic;
using CommandSystem;
using Exiled.API.Features;
using zCore.Data;
using zCore.Features;

namespace zCore.Commands
{
    [CommandHandler(typeof(ClientCommandHandler))]
    public class ShopCommand : PlayerCommand
    {
        public override string Command => "sklep";

        public override string[] Aliases => new[] { "shop" };

        public override string Description => "Pokazuje listę produktów w sklepie.";

        protected override bool Run(Plugin plugin, Player player, PlayerProfile profile, ArraySegment<string> arguments, out string response)
        {
            List<string> lines = new List<string>
            {
                Ui.Title("SKLEP"),
                Ui.Row("Masz", $"<b>{Ui.Coins(profile.Coins)}</b>"),
            };

            AddSection(lines, "Dla ludzi (na tę rundę)", plugin, profile, p => !p.IsPermanent() && p.Audience == Audience.Human);
            AddSection(lines, "Dla SCP (na tę rundę)", plugin, profile, p => !p.IsPermanent() && p.Audience == Audience.Scp);
            AddSection(lines, "Dla wszystkich (na tę rundę)", plugin, profile, p => !p.IsPermanent() && p.Audience == Audience.All);
            AddSection(lines, "Ulepszenia na stałe (tylko dla ludzi)", plugin, profile, p => p.IsPermanent());

            lines.Add($"\n{Ui.Muted("Zakup:")} {Ui.Highlight(".kup [numer lub nazwa]")}   {Ui.Muted("Losowanie:")} {Ui.Highlight(".skrzynka")}");

            response = string.Join("\n", lines);
            return true;
        }

        private static void AddSection(List<string> lines, string title, Plugin plugin, PlayerProfile profile, Func<ShopProduct, bool> filter)
        {
            bool isEmpty = true;

            for (int i = 0; i < plugin.Shop.Products.Count; i++)
            {
                ShopProduct product = plugin.Shop.Products[i];

                if (!filter(product))
                    continue;

                if (isEmpty)
                    lines.Add(Ui.Section(title));

                isEmpty = false;
                lines.Add(FormatProduct(plugin, profile, product, i + 1));
            }
        }

        private static string FormatProduct(Plugin plugin, PlayerProfile profile, ShopProduct product, int number)
        {
            int count = plugin.Shop.GetPurchaseCount(profile, product);
            long price = plugin.Shop.GetPrice(profile, product);
            string name = $"{number}. {product.Name}";
            string id = Ui.Muted($"[{product.Id}]");

            if (product.Limit > 0 && count >= product.Limit)
                return $"  {Ui.Muted(name)} {id} {Ui.Muted(product.IsPermanent() ? "- MAX" : "- wykorzystano limit")}";

            if (!plugin.Levels.MeetsLevel(profile, product.RequiredLevel))
                return $"  {Ui.Muted(name)} {id} {Ui.Bad($"- od {product.RequiredLevel} LVL")}";

            string cost = $"{price} zCoin";
            string line = $"  {Ui.Color(name, "#ffffff")} {id} - {(profile.Coins >= price ? Ui.Good(cost) : Ui.Bad(cost))}";

            if (product.Limit > 0)
                line += Ui.Muted($" ({count}/{product.Limit})");

            if (product.AvailableAfter > 0 && !product.IsPermanent())
                line += Ui.Muted($" od {product.AvailableAfter / 60}:{product.AvailableAfter % 60:00} rundy");

            return line;
        }
    }
}
