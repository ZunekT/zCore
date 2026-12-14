using System;
using System.Linq;
using CommandSystem;
using Exiled.API.Features;
using zCore.Data;
using zCore.Features;

namespace zCore.Commands
{
    [CommandHandler(typeof(ClientCommandHandler))]
    public class LotteryCommand : PlayerCommand
    {
        public override string Command => "loteria";

        public override string[] Aliases => new[] { "lottery", "los" };

        public override string Description => "Loteria: .loteria kup [liczba losów]";

        protected override bool Run(Plugin plugin, Player player, PlayerProfile profile, ArraySegment<string> arguments, out string response)
        {
            Lottery lottery = plugin.Lottery;
            Config config = plugin.Config;

            if (!config.LotteryEnabled)
            {
                response = "Loteria jest wyłączona.";
                return false;
            }

            if (arguments.Count > 0)
            {
                int count = 1;

                if (!string.Equals(arguments.First(), "kup", StringComparison.OrdinalIgnoreCase) || (arguments.Count > 1 && !int.TryParse(arguments.Last(), out count)))
                {
                    response = "Użycie: .loteria kup [liczba losów]";
                    return false;
                }

                if (!lottery.TryBuy(profile, count, out response))
                    return false;

                response = $"{Ui.Good($"Kupiono losy: {count}.")} Masz {lottery.GetTickets(profile.UserId)}/{config.LotteryMaxTickets}, szansa {lottery.GetChance(profile.UserId):0.#}%. Do wygrania: {Ui.Coins(lottery.Prize)}.";
                return true;
            }

            string waiting = lottery.PlayerCount < config.LotteryMinPlayers ? $" {Ui.Muted($"(potrzeba graczy: {config.LotteryMinPlayers})")}" : string.Empty;

            response = string.Join("\n",
                Ui.Title("LOTERIA"),
                Ui.Row("Do wygrania", $"<b>{Ui.Coins(lottery.Prize)}</b> {Ui.Muted($"(po podatku {config.LotteryTaxPercent}%)")}"),
                Ui.Row("Gracze", $"{lottery.PlayerCount}{waiting}"),
                Ui.Row("Twoje losy", $"{lottery.GetTickets(profile.UserId)}/{config.LotteryMaxTickets} {Ui.Muted($"(szansa {lottery.GetChance(profile.UserId):0.#}%)")}"),
                Ui.Row("Losowanie", $"rundy do końca: {lottery.RoundsLeft}"),
                Ui.Row("Cena losu", Ui.Coins(config.LotteryTicketPrice)),
                $"\n{Ui.Muted("Zakup:")} {Ui.Highlight(".loteria kup [liczba]")}");
            return true;
        }
    }
}
