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
    public class MissionsCommand : PlayerCommand
    {
        public override string Command => "misje";

        public override string[] Aliases => new[] { "missions" };

        public override string Description => "Pokazuje dzisiejsze misje.";

        protected override bool Run(Plugin plugin, Player player, PlayerProfile profile, ArraySegment<string> arguments, out string response)
        {
            if (!plugin.Missions.IsAvailable(profile))
            {
                response = profile.IsPersistent ? "Misje dzienne są wyłączone." : "Twój profil nie jest zapisywany (Do Not Track), więc misje dzienne są niedostępne.";
                return false;
            }

            List<KeyValuePair<Mission, MissionProgress>> missions = plugin.Missions.GetToday(profile, DateTime.Now);
            List<string> lines = new List<string> { Ui.Title($"MISJE DZIENNE {missions.Count(m => m.Value.IsDone)}/{missions.Count}") };

            foreach (KeyValuePair<Mission, MissionProgress> pair in missions)
            {
                Mission mission = pair.Key;
                string reward = Ui.Highlight($"+{mission.Coins} zCoin, +{mission.Xp} XP");

                if (pair.Value.IsDone)
                    lines.Add($"  {Ui.Good($"[+] {mission.Name}")} {Ui.Muted("- wykonana")}");
                else
                    lines.Add($"  {Ui.Muted("[ ]")} {Ui.Color(mission.Name, "#ffffff")} {Ui.Bar((double)pair.Value.Progress / mission.Goal, 10)} {pair.Value.Progress}/{mission.Goal} {reward}");
            }

            TimeSpan left = DateTime.Today.AddDays(1) - DateTime.Now;
            lines.Add($"\n{Ui.Muted("Za wszystkie:")} {Ui.Coins(plugin.Config.MissionsBonus)}   {Ui.Muted($"Nowe misje za {(int)left.TotalHours} h {left.Minutes} min")}");

            response = string.Join("\n", lines);
            return true;
        }
    }
}
