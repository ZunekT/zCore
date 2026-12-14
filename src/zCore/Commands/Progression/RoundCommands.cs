using System;
using System.Linq;
using CommandSystem;
using Exiled.API.Features;
using zCore.Data;
using zCore.Features;

namespace zCore.Commands
{
    [CommandHandler(typeof(ClientCommandHandler))]
    public sealed class ContractCommand : PlayerCommand
    {
        public override string Command => "kontrakt";
        public override string[] Aliases => new[] { "contract" };
        public override string Description => "Pokaż, zmień lub odrzuć kontrakt.";
        protected override bool Run(Plugin plugin, Player player, PlayerProfile p, ArraySegment<string> args, out string response)
        {
            string key = args.FirstOrDefault();
            response = "Nie można zmienić kontraktu.";
            if (key != null && (!(key == "losuj" || key == "odrzuc") || !plugin.Contracts.Change(player, key == "odrzuc"))) return false;
            response = Ui.Safe(plugin.Contracts.Describe(p.UserId)) + "\n.kontrakt losuj • raz na rundę | .kontrakt odrzuc";
            return true;
        }
    }

    [CommandHandler(typeof(ClientCommandHandler))]
    public sealed class IncidentCommand : PlayerCommand
    {
        public override string Command => "paczka";
        public override string[] Aliases => new[] { "napraw", "incydent" };
        public override string Description => "Interakcja z aktualnym wydarzeniem.";
        protected override bool Run(Plugin plugin, Player player, PlayerProfile p, ArraySegment<string> args, out string response)
            => plugin.Incidents.Interact(player, out response);
    }

    [CommandHandler(typeof(ClientCommandHandler))]
    public sealed class MasteryCommand : PlayerCommand
    {
        public override string Command => "mistrzostwo";
        public override string[] Aliases => new[] { "mastery" };
        public override string Description => "Mistrzostwo aktywnej specjalizacji.";
        protected override bool Run(Plugin plugin, Player player, PlayerProfile p, ArraySegment<string> args, out string response)
        {
            string id = p.Specialization;
            response = "Najpierw wybierz .spec [id].";
            if (id == null) return false;
            int level = Mastery.Level(plugin.Config, p, id);
            if (args.Count > 0)
            {
                response = "Zmiana pasywki od M20 w lobby lub jako obserwator • .mistrzostwo zmien";
                if (level < 20 || SkillsCommand.IsLocked(player) || args.First() != "zmien") return false;
                if (!p.Career.Alternative.Remove(id)) p.Career.Alternative.Add(id);
                plugin.Profiles.Save(p);
            }
            response = $"{id} • M{level}/50 • {Mastery.Points(p, id)} pkt • {plugin.Config.MasteryPerLevel} pkt na poziom\n" +
                "M5 odznaka • M10 wzmocnienie pasywki • M15 tytuł • M20 wybór • M30 HUD • M40 animacja • M50 legenda\n" +
                (p.Career.Alternative.Contains(id) ? "Alternatywna • +8% XP z misji" : "Standardowa") + " • .mistrzostwo zmien";
            return true;
        }
    }
}
