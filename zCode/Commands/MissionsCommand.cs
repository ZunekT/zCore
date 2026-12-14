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

        public override string Description => "Pokazuje misje dnia i tygodnia.";

        protected override bool Run(Plugin plugin, Player player, PlayerProfile profile, ArraySegment<string> arguments, out string response)
        {
            if (!plugin.Missions.IsAvailable(profile))
            {
                response = profile.IsPersistent ? "Misje dzienne są wyłączone." : "Twój profil nie jest zapisywany (Do Not Track), więc misje dzienne są niedostępne.";
                return false;
            }

            var lines = new List<string>();
            var now = DateTime.Now;
            foreach (bool weekly in new[] { false, true })
            {
                var missions = plugin.Missions.GetToday(profile, now, weekly);
                if (missions.Count == 0) continue;
                string period = weekly ? "TYGODNIOWE" : "DZIENNE";
                lines.Add(Ui.Title($"MISJE {period}   {missions.Count(m => m.Value.IsDone)}/{missions.Count}"));
                foreach (var pair in missions)
                {
                    var m = pair.Key;
                    var progress = pair.Value;
                    string reward = Ui.Highlight($"+{plugin.Config.Reward(m.Coins)} zCoin, {m.Xp} bazowych XP");
                    lines.Add(progress.IsDone ? Ui.Good($"  ✓ {m.Name}") :
                        $"  {m.Name}  {Ui.Bar((double)progress.Progress / m.Goal, 10)} {progress.Progress}/{m.Goal}  {reward}");
                }
                TimeSpan left = (weekly ? Missions.Monday(now).AddDays(7) : now.Date.AddDays(1)) - now;
                int bonus = plugin.Config.Reward(weekly ? plugin.Config.WeeklyBonus : plugin.Config.MissionsBonus);
                lines.Add(Ui.Muted($"Komplet +{bonus} zCoin   •   Nowe za {left.Days} d {left.Hours} h {left.Minutes} min"));
            }

            response = string.Join("\n", lines);
            return true;
        }
    }
}
