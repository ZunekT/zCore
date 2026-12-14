using System;
using System.Collections.Generic;
using System.Linq;
using CommandSystem;
using Exiled.API.Features;
using zCore.Data;

namespace zCore.Commands
{
    [CommandHandler(typeof(ClientCommandHandler))]
    public class TopCommand : PlayerCommand
    {
        private const int Places = 10;

        public override string Command => "top";

        public override string[] Aliases => new[] { "ranking" };

        public override string Description => "Najlepsi gracze: .top [lvl/coins/kills/sezon]";

        protected override bool Run(Plugin plugin, Player player, PlayerProfile profile, ArraySegment<string> arguments, out string response)
        {
            RankingType type;
            string title;

            switch (arguments.FirstOrDefault()?.ToLowerInvariant())
            {
                case null:
                case "lvl":
                    type = RankingType.Level;
                    title = "TOP LVL";
                    break;
                case "coins":
                    type = RankingType.Coins;
                    title = "TOP ZCOIN";
                    break;
                case "kills":
                    type = RankingType.Kills;
                    title = "TOP ZABÓJSTW";
                    break;
                case "sezon":
                    type = RankingType.Season;
                    title = $"TOP SEZONU {plugin.Seasons.Number} ({plugin.Seasons.TimeLeftText})";
                    break;
                default:
                    response = "Użycie: .top [lvl/coins/kills/sezon]";
                    return false;
            }

            List<RankingEntry> ranking = plugin.Profiles.GetRanking(type);
            List<string> lines = new List<string> { Ui.Title(title) };

            for (int i = 0; i < Math.Min(Places, ranking.Count); i++)
                lines.Add(Format(ranking[i], i + 1, type, profile.UserId));

            int own = ranking.FindIndex(e => e.UserId == profile.UserId);

            if (own >= Places)
            {
                lines.Add(Ui.Muted("  ..."));
                lines.Add(Format(ranking[own], own + 1, type, profile.UserId));
            }

            lines.Add($"\n{Ui.Muted("Inne rankingi:")} {Ui.Highlight(".top lvl")}, {Ui.Highlight(".top coins")}, {Ui.Highlight(".top kills")}, {Ui.Highlight(".top sezon")}");

            response = string.Join("\n", lines);
            return true;
        }

        private static string Format(RankingEntry entry, int place, RankingType type, string ownUserId)
        {
            string value;

            switch (type)
            {
                case RankingType.Coins:
                    value = $"{entry.Coins} zCoin";
                    break;
                case RankingType.Kills:
                    value = $"{entry.Kills} zabójstw";
                    break;
                case RankingType.Season:
                    value = $"{entry.SeasonXp} XP";
                    break;
                default:
                    value = $"{entry.Level} LVL" + (entry.Prestige > 0 ? $", prestiż {entry.Prestige}" : string.Empty);
                    break;
            }

            string color = place == 1 ? "#ffd700" : place == 2 ? "#c0c0c0" : place == 3 ? "#cd7f32" : "#ffffff";
            string you = entry.UserId == ownUserId ? Ui.Good(" (Ty)") : string.Empty;

            return $"  {Ui.Color($"{place}. <b>{Ui.Safe(entry.Nickname)}</b>", color)}{you} {Ui.Muted("-")} {Ui.Accent(value)}";
        }
    }
}
