using System;
using System.Collections.Generic;
using CommandSystem;
using Exiled.API.Features;
using zCore.Data;
using zCore.Features.Hacking;

namespace zCore.Commands
{
    [CommandHandler(typeof(ClientCommandHandler))]
    public class HackCommand : PlayerCommand
    {
        public override string Command => "hakuj";
        public override string[] Aliases => new[] { "hakowanie" };
        public override string Description => "Instrukcja hakowania i min.";

        protected override bool Run(Plugin plugin, Player player, PlayerProfile profile, ArraySegment<string> arguments, out string response)
        {
            var c = plugin.Config;
            var h = plugin.Hacking;
            var lines = new List<string> { Ui.Title("HAKOWANIE") };
            if (c.HackingEnabled)
            {
                lines.Add("Trzymaj kartę CI jako Chaos lub urządzenie ze sklepu. Stań w miejscu.");
                lines.Add("Klawisz hakowania ustaw w ustawieniach serwera w sekcji zCore.");
                lines.Add("Trafiaj w zielone pole. Ruch lub schowanie karty przerywa próbę.");
                void Add(HackTarget target, string name, int locks, string usage)
                {
                    if (locks > 0) lines.Add(Ui.Row(name, $"{HackRules.Name(h.DifficultyFor(target))} • {locks} zabezp. • {usage}"));
                }
                if (c.TeslaSeconds > 0) Add(HackTarget.Tesla, "Tesla", c.TeslaLocks, $"klawisz hakowania w pomieszczeniu Tesli • {c.TeslaSeconds} s");
                if (c.ElevatorSeconds > 0) Add(HackTarget.Elevator, "Winda", c.ElevatorLocks, $"użyj panelu z kartą • blokada {c.ElevatorSeconds} s");
                if (c.LightsSeconds > 0) Add(HackTarget.Lights, "Światła", c.LightsLocks, $"kucnij + klawisz hakowania • {c.LightsSeconds} s");
                if (c.MinesEnabled) Add(HackTarget.Mine, "Mina", c.MineLocks, "spójrz na nią i użyj E lub klawisza hakowania");
                Add(HackTarget.Warhead, "Panel głowicy", c.HackingWarheadPanel, "użyj czytnika");
                lines.Add(Ui.Section("Drzwi i bramy   •   użyj czytnika"));
                foreach (var door in c.HackingDoors)
                    if (door.Value > 0) lines.Add(Ui.Row(HackSystem.DoorName(door.Key), $"{HackRules.Name(h.DoorDifficulty(door.Key))} • {door.Value} zabezp."));
            }
            else lines.Add("Hakowanie jest wyłączone.");
            if (c.MinesEnabled)
            {
                lines.Add(Ui.Section("Mina"));
                lines.Add("Wyjmij minę, wyceluj w podłogę i kliknij LPM na zielonym hologramie.");
                lines.Add("Udana próba przejmuje minę. Przegrana w minigrze powoduje wybuch.");
            }
            response = string.Join("\n", lines);
            return true;
        }
    }
}
