using System;
using CommandSystem;
using Exiled.API.Features;
using zCore.Data;

namespace zCore.Commands
{
    [CommandHandler(typeof(ClientCommandHandler))]
    public class TransferCommand : PlayerCommand
    {
        public override string Command => "przelej";

        public override string[] Aliases => new[] { "pay" };

        public override string Description => "Przelewa zCoiny innemu graczowi: .przelej [nick/ID] [kwota]";

        protected override bool Run(Plugin plugin, Player player, PlayerProfile profile, ArraySegment<string> arguments, out string response)
        {
            if (!CommandHelper.TryParsePlayerAndAmount(arguments, null, out Player target, out long amount, out string error))
            {
                response = error + " Użycie: .przelej [nick/ID] [kwota]";
                return false;
            }

            if (!plugin.Transfers.TryTransfer(profile, plugin.Profiles.Get(target), amount, out long received, out response))
                return false;

            Ui.Notify(target, Overlay.Green, "PRZELEW", $"{Ui.Safe(player.Nickname)} przelewa Ci {Ui.Coins(received)}");

            response = string.Join("\n",
                Ui.Title("PRZELEW"),
                Ui.Row("Do", $"<b>{Ui.Safe(target.Nickname)}</b>"),
                Ui.Row("Wysłano", Ui.Coins(amount)),
                Ui.Row("Podatek", Ui.Bad($"-{amount - received} zCoin")),
                Ui.Row("Gracz dostał", Ui.Coins(received)),
                Ui.Row("Zostało Ci", Ui.Coins(profile.Coins)));
            return true;
        }
    }
}
