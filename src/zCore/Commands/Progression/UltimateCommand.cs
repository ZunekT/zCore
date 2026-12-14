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
    public class UltimateCommand : PlayerCommand
    {
        public override string Command => "ulti";

        public override string[] Aliases => new[] { "ostateczna" };

        public override string Description => "Umiejętność ostateczna: .ulti [gałąź], .ulti uzyj";

        protected override bool Run(Plugin plugin, Player player, PlayerProfile profile, ArraySegment<string> arguments, out string response)
        {
            if (plugin.Config.SkillPointInterval <= 0)
            {
                response = "Drzewko umiejętności jest wyłączone.";
                return false;
            }

            string query = arguments.FirstOrDefault()?.ToLowerInvariant();

            if (query == null)
            {
                response = Format(plugin, profile);
                return true;
            }

            if (query == "uzyj" || query == "użyj")
            {
                if (!plugin.Ultimates.TryUse(player, out response))
                    return false;

                response = Ui.Good("Użyto umiejętności ostatecznej.");
                return true;
            }

            SkillBranch? branch = SkillTree.FindBranch(query);

            if (branch == null)
            {
                response = "Nie ma takiej gałęzi. Listę pokazuje .ulti";
                return false;
            }

            if (profile.Ultimate != null && profile.Ultimate != branch && SkillsCommand.IsLocked(player))
            {
                response = "Umiejętność ostateczną zmienisz w lobby albo po śmierci.";
                return false;
            }

            if (!plugin.Ultimates.TrySelect(profile, branch.Value, out response))
                return false;

            response = $"{Ui.Good("Wybrano:")} {Ultimates.GetName(branch.Value)} - {Ultimates.GetDescription(branch.Value)}";
            return true;
        }

        private static string Format(Plugin plugin, PlayerProfile profile)
        {
            int required = plugin.Config.UltimateRequiredPoints;
            List<string> lines = new List<string> { Ui.Title("UMIEJĘTNOŚCI OSTATECZNE") };

            foreach (SkillBranch branch in Enum.GetValues(typeof(SkillBranch)))
            {
                int spent = plugin.Skills.GetSpent(profile, branch);
                string state = plugin.Ultimates.Has(profile, branch) ? Ui.Good("WYBRANA")
                    : spent >= required ? Ui.Highlight($".ulti {SkillTree.GetName(branch).ToLowerInvariant()}")
                    : Ui.Bad($"{spent}/{required} pkt w gałęzi {SkillTree.GetName(branch)}");

                lines.Add($"\n  <b>{Ui.Color(Ultimates.GetName(branch), "#ffffff")}</b>  {state}");
                lines.Add($"  {Ui.Muted(Ultimates.GetDescription(branch))}");
            }

            lines.Add(plugin.Config.ActiveUltimateCooldown > 0
                ? $"Wytrych i Fala leczenia • odnowienie {plugin.Config.ActiveUltimateCooldown} s"
                : "Wytrych i Fala leczenia • raz na rundę");
            lines.Add(plugin.Ultimates.Status(profile) ?? "");
            lines.Add($"\n{Ui.Muted("Klawisz ustawisz w ustawieniach gry, w zakładce serwera. Zamiast niego działa")} {Ui.Highlight(".ulti uzyj")}");
            return string.Join("\n", lines);
        }
    }
}
