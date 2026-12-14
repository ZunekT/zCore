using System;
using System.Linq;
using CommandSystem;
using Exiled.API.Features;
using zCore.Data;
using zCore.Features;

namespace zCore.Commands
{
    [CommandHandler(typeof(ClientCommandHandler))]
    public class BuyCommand : PlayerCommand
    {
        public override string Command => "kup";

        public override string[] Aliases => new[] { "buy" };

        public override string Description => "Kupuje produkt ze sklepu: .kup [numer lub nazwa]";

        protected override bool Run(Plugin plugin, Player player, PlayerProfile profile, ArraySegment<string> arguments, out string response)
        {
            if (arguments.Count != 1)
            {
                response = "Użycie: .kup [numer lub nazwa]. Listę produktów pokazuje .sklep";
                return false;
            }

            string query = arguments.First();
            ShopProduct product = plugin.Shop.Find(query);

            if (product == null)
            {
                response = $"Nie ma produktu \"{Ui.Safe(query)}\". Listę produktów pokazuje .sklep";
                return false;
            }

            if (!plugin.Shop.TryBuy(player, product, out response))
                return false;

            plugin.Achievements.Check(player);
            return true;
        }
    }
}
