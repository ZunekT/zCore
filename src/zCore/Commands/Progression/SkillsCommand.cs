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
    public class SkillsCommand : PlayerCommand
    {
        public override string Command => "umiejetnosci";

        public override string[] Aliases => new[] { "umiejętności", "drzewko", "skills" };

        public override string Description => "Drzewko umiejętności: .umiejetnosci [gałąź/numer/zapisz/zestaw/reset]";

        /// <summary>W trakcie życia bonusy są już nałożone, więc zmiana układu pozwalałaby mieć dwa naraz.</summary>
        public static bool IsLocked(Player player) => player.IsAlive && Round.IsStarted && !Round.IsEnded;

        protected override bool Run(Plugin plugin, Player player, PlayerProfile profile, ArraySegment<string> arguments, out string response)
        {
            if (plugin.Config.SkillPointInterval <= 0)
            {
                response = "Drzewko umiejętności jest wyłączone.";
                return false;
            }

            string[] args = arguments.ToArray();

            if (args.Length == 0)
            {
                response = FormatSummary(plugin, profile);
                return true;
            }

            switch (args[0].ToLowerInvariant())
            {
                case "lista":
                    response = FormatBranches(plugin, profile, (SkillBranch[])Enum.GetValues(typeof(SkillBranch)));
                    return true;

                case "reset":
                    return Reset(plugin, player, profile, args, out response);

                case "zapisz":
                    return SaveSet(plugin, profile, args, out response);

                case "zestaw":
                    return LoadSet(plugin, player, profile, args, out response);
            }

            SkillBranch? branch = SkillTree.FindBranch(args[0]);

            if (branch != null)
            {
                response = FormatBranches(plugin, profile, branch.Value);
                return true;
            }

            return Learn(plugin, player, profile, args[0], out response);
        }

        private static bool Learn(Plugin plugin, Player player, PlayerProfile profile, string query, out string response)
        {
            Skill skill = plugin.Skills.Find(query);

            if (skill == null)
            {
                response = "Nie ma takiej umiejętności. Wszystkie pokazuje .umiejetnosci lista";
                return false;
            }

            if (!plugin.Skills.TryLearn(profile, skill, out response))
                return false;

            plugin.Upgrades.Apply(player);
            plugin.Speed.Apply(player);
            plugin.Achievements.Check(player);

            int rank = plugin.Skills.GetRank(profile, skill);
            string next = rank < skill.MaxRank ? $" Następny poziom: {rank + 1} pkt." : string.Empty;
            response = $"{Ui.Good("Rozwinięto:")} {skill.Name} ({rank}/{skill.MaxRank}).{next} Wolne punkty: {Ui.Highlight(plugin.Skills.GetFree(profile).ToString())}";
            return true;
        }

        private static bool Reset(Plugin plugin, Player player, PlayerProfile profile, string[] args, out string response)
        {
            if (IsLocked(player))
            {
                response = "Umiejętności zresetujesz w lobby albo po śmierci.";
                return false;
            }

            if (args.Length < 2 || !string.Equals(args[1], "tak", StringComparison.OrdinalIgnoreCase))
            {
                response = $"Reset odda Ci wszystkie punkty ({plugin.Skills.GetSpent(profile)}) i kosztuje {Ui.Coins(plugin.Skills.ResetPrice(profile))}. Potwierdzenie: {Ui.Highlight(".umiejetnosci reset tak")}";
                return true;
            }

            if (!plugin.Skills.TryReset(profile, out response))
                return false;

            response = $"{Ui.Good("Punkty wróciły.")} Wolne: {Ui.Highlight(plugin.Skills.GetFree(profile).ToString())}";
            return true;
        }

        private static bool SaveSet(Plugin plugin, PlayerProfile profile, string[] args, out string response)
        {
            if (args.Length < 2 || !int.TryParse(args[1], out int slot))
            {
                response = $"Użycie: .umiejetnosci zapisz [1-{SkillTree.SetCount}] [nazwa]";
                return false;
            }

            if (!plugin.Skills.TrySaveSet(profile, slot, string.Join(" ", args.Skip(2)), out response))
                return false;

            response = $"{Ui.Good("Zapisano zestaw")} {slot}: {Ui.Safe(profile.SkillSets.First(s => s.Slot == slot).Name)}. Wczytanie: {Ui.Highlight($".umiejetnosci zestaw {slot}")}";
            return true;
        }

        private static bool LoadSet(Plugin plugin, Player player, PlayerProfile profile, string[] args, out string response)
        {
            if (args.Length < 2 || !int.TryParse(args[1], out int slot))
            {
                response = $"Użycie: .umiejetnosci zestaw [1-{SkillTree.SetCount}]";
                return false;
            }

            if (IsLocked(player))
            {
                response = "Zestaw zmienisz w lobby albo po śmierci.";
                return false;
            }

            if (!plugin.Skills.TryLoadSet(profile, slot, out response))
                return false;

            response = $"{Ui.Good("Wczytano zestaw:")} {Ui.Safe(profile.SkillSets.First(s => s.Slot == slot).Name)}. Wolne punkty: {Ui.Highlight(plugin.Skills.GetFree(profile).ToString())}";
            return true;
        }

        private static string FormatSummary(Plugin plugin, PlayerProfile profile)
        {
            List<string> lines = new List<string> { Ui.Title("UMIEJĘTNOŚCI"), FormatPoints(plugin, profile), Ui.Section("Gałęzie") };

            foreach (IGrouping<SkillBranch, Skill> branch in plugin.Config.SkillTree.GroupBy(s => s.Branch))
            {
                string name = SkillTree.GetName(branch.Key);
                int max = branch.Sum(s => SkillTree.GetTotalCost(s.MaxRank));
                lines.Add($"  {Ui.Color(name, "#ffffff")} {Ui.Accent($"{plugin.Skills.GetSpent(profile, branch.Key)}/{max} pkt")}  {Ui.Highlight($".umiejetnosci {name.ToLowerInvariant()}")}");
            }

            lines.Add(Ui.Section("Zestawy"));

            for (int slot = 1; slot <= SkillTree.SetCount; slot++)
            {
                SkillSet set = profile.SkillSets.FirstOrDefault(s => s.Slot == slot);
                lines.Add($"  {slot}. {(set == null ? Ui.Muted("pusty") : $"{Ui.Color(Ui.Safe(set.Name), "#ffffff")} {Ui.Muted($"({plugin.Skills.GetSpent(set.Skills)} pkt)")}")}");
            }

            string ultimate = profile.Ultimate != null && plugin.Ultimates.Has(profile, profile.Ultimate.Value) ? Ultimates.GetName(profile.Ultimate.Value) : "brak";

            lines.Add(Ui.Section("Komendy"));
            lines.Add(Ui.Command(".umiejetnosci [numer]", "rozwija umiejętność; poziomy kosztują 1, 2 i 3 pkt"));
            lines.Add(Ui.Command(".umiejetnosci lista", "wszystkie umiejętności"));
            lines.Add(Ui.Command(".umiejetnosci zapisz [1-3] [nazwa]", "zapisuje obecny układ punktów"));
            lines.Add(Ui.Command(".umiejetnosci zestaw [1-3]", "wczytuje zapisany układ za darmo"));
            lines.Add(Ui.Command(".umiejetnosci reset", $"oddaje punkty za {plugin.Skills.ResetPrice(profile)} zCoin"));
            lines.Add(Ui.Command(".ulti", $"umiejętność ostateczna (teraz: {ultimate})"));
            return string.Join("\n", lines);
        }

        private static string FormatBranches(Plugin plugin, PlayerProfile profile, params SkillBranch[] branches)
        {
            List<Skill> all = plugin.Config.SkillTree;
            List<string> lines = new List<string> { Ui.Title("UMIEJĘTNOŚCI"), FormatPoints(plugin, profile) };

            foreach (SkillBranch branch in branches)
            {
                int spent = plugin.Skills.GetSpent(profile, branch);
                lines.Add(Ui.Section($"{SkillTree.GetName(branch)} ({spent} pkt)"));

                foreach (Skill skill in all.Where(s => s.Branch == branch))
                {
                    int rank = plugin.Skills.GetRank(profile, skill);
                    string name = $"{all.IndexOf(skill) + 1}. {skill.Name}";
                    string progress = $"{rank}/{skill.MaxRank}";

                    if (rank >= skill.MaxRank)
                        lines.Add($"  {Ui.Good($"{name} {progress} MAX")}");
                    else if (spent < skill.RequiredPoints)
                        lines.Add($"  {Ui.Muted($"{name} {progress}")} {Ui.Bad($"- wymaga {skill.RequiredPoints} pkt w gałęzi")}");
                    else
                        lines.Add($"  {Ui.Color(name, "#ffffff")} {Ui.Accent(progress)} {Ui.Muted($"- {rank + 1} pkt")}");
                }

                lines.Add($"  {Ui.Accent("Ostateczna:")} {Ultimates.GetName(branch)} {Ui.Muted($"- od {plugin.Config.UltimateRequiredPoints} pkt w gałęzi,")} {Ui.Highlight(".ulti")}");
            }

            lines.Add($"\n{Ui.Muted("Rozwój:")} {Ui.Highlight(".umiejetnosci [numer]")}   {Ui.Muted("Bonusy w opisach są za jeden poziom i działają tylko na ludzi.")}");
            return string.Join("\n", lines);
        }

        private static string FormatPoints(Plugin plugin, PlayerProfile profile) =>
            Ui.Row("Wolne punkty", $"<b>{Ui.Highlight(plugin.Skills.GetFree(profile).ToString())}</b> {Ui.Muted($"(nowy co {plugin.Config.SkillPointInterval} LVL)")}");
    }
}
