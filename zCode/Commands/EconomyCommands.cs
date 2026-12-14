using System;
using System.Linq;
using CommandSystem;
using Exiled.API.Features;
using zCore.Data;
using zCore.Features;

namespace zCore.Commands
{
    [CommandHandler(typeof(ClientCommandHandler))]
    public sealed class DuelCommand : PlayerCommand
    {
        public override string Command => "pojedynek";
        public override string[] Aliases => new[] { "duel" };
        public override string Description => "Pojedynek na zCoiny.";
        protected override bool Run(Plugin plugin, Player player, PlayerProfile p, ArraySegment<string> args, out string response)
            => plugin.Duels.Run(player, args, out response);
    }

    [CommandHandler(typeof(ClientCommandHandler))]
    public sealed class CodeCommand : PlayerCommand
    {
        public override string Command => "kod";
        public override string[] Aliases => new[] { "promo" };
        public override string Description => "Odbierz kod promocyjny.";
        protected override bool Run(Plugin plugin, Player player, PlayerProfile p, ArraySegment<string> args, out string response)
        {
            response = ".kod [nazwa]";
            return args.Count == 1 && plugin.Promotions.Redeem(p, args.First(), out response);
        }
    }
}
