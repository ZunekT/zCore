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
    public class CrateCommand : PlayerCommand
    {
        public override string Command => "skrzynka";

        public override string[] Aliases => new[] { "crate" };

        public override string Description => "Skrzynki z losową nagrodą: .skrzynka otworz";

        protected override bool Run(Plugin plugin, Player player, PlayerProfile profile, ArraySegment<string> arguments, out string response)
        {
            string action = arguments.FirstOrDefault()?.ToLowerInvariant();

            if (action == "otworz" || action == "otwórz" || action == "open")
            {
                if (!plugin.Crates.TryOpen(player, profile, out response))
                    return false;

                plugin.Achievements.Check(player);
                return true;
            }

            Config config = plugin.Config;
            List<string> lines = new List<string>
            {
                Ui.Title("SKRZYNKA"),
                Ui.Row("Cena", $"{Ui.Coins(config.CratePrice)} {Ui.Muted($"(masz {profile.Coins})")}"),
            };

            if (config.CrateLimit > 0)
                lines.Add(Ui.Row("W tej rundzie", $"{plugin.Crates.GetOpened(profile.UserId)}/{config.CrateLimit}"));

            lines.Add(Ui.Section("Szanse"));

            foreach (CrateReward reward in plugin.Crates.Rewards.OrderByDescending(r => r.Weight))
                lines.Add(Ui.Row($"{plugin.Crates.GetChance(profile, reward):0.#}%", reward.Name));

            lines.Add($"\n{Ui.Muted("Otwieranie:")} {Ui.Highlight(".skrzynka otworz")}");

            response = string.Join("\n", lines);
            return true;
        }
    }
}
