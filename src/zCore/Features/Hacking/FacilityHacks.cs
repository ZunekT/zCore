using System;
using System.Collections.Generic;
using System.Linq;
using Exiled.API.Enums;
using Exiled.API.Features;
using Exiled.API.Features.Roles;
using Mirror;
using UnityEngine;
using Tesla = Exiled.API.Features.TeslaGate;

namespace zCore.Features.Hacking
{
    public enum HackTarget { Lights, Elevator, Tesla, Mine, Warhead }

    public partial class HackSystem
    {
        private readonly Dictionary<ZoneType, double> darkUntil = new();
        private readonly Dictionary<Lift, double> lockedUntil = new();
        private readonly Dictionary<Tesla, double> disabledUntil = new();
        private const DoorLockType LiftLock = DoorLockType.NoPower;

        public HackingDifficulty DifficultyFor(HackTarget target) =>
            config.HackingTargetDifficulties != null && config.HackingTargetDifficulties.TryGetValue(target, out var value)
                ? value : config.HackingDifficulty;

        public HackingDifficulty DoorDifficulty(DoorType door) =>
            config.HackingDoorDifficulties != null && config.HackingDoorDifficulties.TryGetValue(door, out var value)
                ? value : config.HackingDifficulty;

        // Winda bez karty działa jak zwykle, również po zakończeniu blokady.
        public bool OnElevator(Player player, Lift lift)
        {
            if (lift == null || !Round.InProgress)
                return false;
            if (lockedUntil.TryGetValue(lift, out double until) && until > NetworkTime.time)
                return true;
            if (!CanHack(player) || config.ElevatorLocks <= 0 || config.ElevatorSeconds <= 0 || lift.IsMoving || lift.IsLocked)
                return false;

            StartOrContinue(player, new Target
            {
                Key = lift.Base, Name = "WINDA", Locks = config.ElevatorLocks,
                Difficulty = DifficultyFor(HackTarget.Elevator),
                GetProblem = () => lift.IsMoving || lift.IsLocked ? "Winda ruszyła albo jest już zablokowana" : null,
                Open = () =>
                {
                    lockedUntil[lift] = NetworkTime.time + config.ElevatorSeconds;
                    foreach (var door in lift.Doors)
                        door.Lock(LiftLock);
                },
                Result = $"Winda zablokowana na {config.ElevatorSeconds} s",
            });
            return true;
        }

        private void TryStartNearby(Player player)
        {
            if (!Round.InProgress || !CanHack(player) || player.IsCuffed || !player.IsAlive)
                return;

            if (Mines.TrySelect(player))
                return;

            if (player.Role is FpcRole role && role.IsCrouching)
            {
                TryLights(player);
                return;
            }

            var tesla = player.CurrentRoom?.TeslaGate;
            if (tesla == null || !InRange(player, tesla) || config.TeslaLocks <= 0 || config.TeslaSeconds <= 0)
            {
                Info(player, "Stań przy Tesli, spójrz na minę lub kucnij, by zgasić światła");
                return;
            }

            if (tesla.InactiveTime > 0)
            {
                Info(player, "Ta Tesla jest już wyłączona");
                return;
            }

            StartOrContinue(player, new Target
            {
                Key = tesla.Base, Name = "TESLA", Locks = config.TeslaLocks,
                Difficulty = DifficultyFor(HackTarget.Tesla),
                GetProblem = () => !InRange(player, tesla) ? "Jesteś za daleko od Tesli" :
                    tesla.InactiveTime > 0 ? "Tesla jest już wyłączona" : null,
                Open = () =>
                {
                    tesla.InactiveTime = config.TeslaSeconds;
                    disabledUntil[tesla] = NetworkTime.time + config.TeslaSeconds;
                },
                Result = $"Tesla wyłączona na {config.TeslaSeconds} s",
            });
        }

        private static bool InRange(Player player, Tesla tesla) =>
            player.CurrentRoom == tesla.Room && Vector3.Distance(player.Position, tesla.Position) <= 7f;

        public bool IsDisabled(Tesla gate) => gate != null && disabledUntil.TryGetValue(gate, out double until) && NetworkTime.time < until;

        private void TryLights(Player player)
        {
            ZoneType zone = player.Zone;
            if (config.LightsLocks <= 0 || config.LightsSeconds <= 0 ||
                (zone != ZoneType.LightContainment && zone != ZoneType.HeavyContainment && zone != ZoneType.Entrance))
            {
                Info(player, "Tu nie można wyłączyć oświetlenia");
                return;
            }

            bool Dark() => darkUntil.TryGetValue(zone, out double until) && NetworkTime.time < until;
            if (Dark() || player.CurrentRoom?.AreLightsOff == true)
            {
                Info(player, "Światła są już wyłączone");
                return;
            }

            StartOrContinue(player, new Target
            {
                Key = zone, Name = "OŚWIETLENIE", Locks = config.LightsLocks,
                Difficulty = DifficultyFor(HackTarget.Lights),
                GetProblem = () => player.Zone != zone || Dark() ? "Strefa jest już niedostępna" : null,
                Open = () =>
                {
                    Map.TurnOffAllLights(config.LightsSeconds, zone);
                    darkUntil[zone] = NetworkTime.time + config.LightsSeconds;
                },
                Result = $"Światła w strefie zgaszone na {config.LightsSeconds} s",
            });
        }

        internal void TryMine(Player player, object key, Func<string> problem, Action take, Action fail)
        {
            if (!Round.InProgress || !CanHack(player) || config.MineLocks <= 0 || sessions.ContainsKey(player))
                return;

            string error = problem();
            if (error != null)
            {
                Info(player, error);
                return;
            }

            StartOrContinue(player, new Target
            {
                Key = key, Name = "MINA", Locks = config.MineLocks,
                Difficulty = DifficultyFor(HackTarget.Mine),
                GetProblem = problem, Open = take, OnFailure = fail,
                Result = "Mina przejęta przez Twoją drużynę",
            });
        }

        internal static void Info(Player player, string message) =>
            Hints.Hack(player, HackScreen.FormatResult(Hints.Blue, "HAKOWANIE", message), 3f);

        private static void UnlockLift(Lift lift)
        {
            if (lift.Base == null) return;
            foreach (var door in lift.Doors)
                if (door.Base != null && (door.DoorLockType & LiftLock) != 0)
                    door.ChangeLock(LiftLock);
        }

        public void UpdateFacility(double now)
        {
            if (lockedUntil.Count == 0) return;
            foreach (var pair in lockedUntil.Where(p => p.Value <= now).ToArray())
            {
                UnlockLift(pair.Key);
                lockedUntil.Remove(pair.Key);
            }
        }

        private void ResetFacility()
        {
            foreach (Lift lift in lockedUntil.Keys) UnlockLift(lift);
            foreach (var pair in disabledUntil)
                if (pair.Key.Base != null && pair.Value > NetworkTime.time && pair.Key.InactiveTime <= pair.Value - NetworkTime.time + 0.5)
                    pair.Key.InactiveTime = 0;
            lockedUntil.Clear();
            disabledUntil.Clear();
            darkUntil.Clear();
        }
    }
}
