using System;
using System.Collections.Generic;
using System.Linq;
using AdminToys;
using Exiled.API.Enums;
using Exiled.API.Features;
using Exiled.API.Features.Toys;
using Exiled.Events.EventArgs.Player;
using UnityEngine;
using zCore.API;
using Random = System.Random;

namespace zCore.Features
{
    public enum Incident { None, Blackout, Anomaly, Crisis, Radio, GoldenHour, TimeShift, Parcel, LastHope }

    public sealed class Scenario
    {
        public string Name { get; set; }
        public int Duration { get; set; }
        public int Players { get; set; }
        public string Goal { get; set; }
        private static Scenario Make(string title, string goal, int seconds, int players = 2) =>
            new() { Name = title, Goal = goal, Duration = seconds, Players = players };

        public static Dictionary<Incident, Scenario> Defaults() => new()
        {
            [Incident.Blackout] = Make("Blackout", "Oświetlenie kolejnych stref gaśnie co 10 s", 45),
            [Incident.Anomaly] = Make("Anomalia monet", "Podwójna waga pozytywnych efektów monet", 90),
            [Incident.Crisis] = Make("Kryzys ekonomiczny", "Ceny sklepu rosną o 25%", 75),
            [Incident.Radio] = Make("Awaria komunikacji", "Napraw dwie strefy poleceniem .napraw", 90, 4),
            [Incident.GoldenHour] = Make("Złota godzina", "Podwójne XP za asysty, leczenie i eskortę", 90),
            [Incident.TimeShift] = Make("Niestabilność czasowa", "Nowe czasy odnowienia umiejętności krótsze o połowę", 90),
            [Incident.Parcel] = Make("Tajemnicza przesyłka", "Podejdź do skrzyni i wpisz .paczka", 100),
            [Incident.LastHope] = Make("Ostatnia nadzieja", "Przeżyj do końca wydarzenia jako ostatni przedstawiciel strony", 60, 3)
        };
    }

    public sealed class Incidents
    {
        private readonly Plugin plugin;
        private readonly Random random = new();
        private readonly HashSet<ZoneType> repaired = new();
        private readonly Dictionary<string, Side> survivors = new();
        private readonly ZoneType[] zones = { ZoneType.LightContainment, ZoneType.HeavyContainment, ZoneType.Entrance };
        private Primitive parcel;
        private Text label;
        private RoundEvent external;
        private double start, until, next;
        private int phase;
        public Incident Current { get; private set; }
        public string Name => external?.Name ?? (Current == Incident.None ? null : plugin.Config.Incidents[Current].Name);
        public string Status => Name == null ? "Spokojnie" : $"{Name} • {Math.Max(0, Math.Ceiling(until - Mirror.NetworkTime.time))} s";
        public Incidents(Plugin plugin) => this.plugin = plugin;
        public void BeginRound() { Stop(); next = Mirror.NetworkTime.time + plugin.Config.IncidentDelay; }

        public void Transmit(TransmittingEventArgs ev)
        {
            if (Current == Incident.Radio) ev.IsAllowed = false;
        }

        public bool Interact(Player player, out string response)
        {
            response = "Brak dostępnej interakcji.";
            if (!Round.InProgress || !player.IsAlive || !player.IsHuman || plugin.Profiles.Get(player) == null) return false;
            if (Current == Incident.Radio)
            {
                response = "Znajdź inną strefę • LCZ, HCZ lub Entrance.";
                if (!zones.Contains(player.Zone) || !repaired.Add(player.Zone)) return false;
                response = $"Przywrócono sygnał • {repaired.Count}/2";
                if (repaired.Count >= 2) Stop();
                plugin.Levels.GiveXp(player, 20, "naprawa łączności");
                return true;
            }
            if (Current != Incident.Parcel || parcel?.Base == null) return false;
            float distance = Vector3.Distance(player.Position, parcel.Position);
            response = $"Odległość od przesyłki • {distance:0} m";
            if (distance > 3 || player.CurrentRoom != Room.Get(parcel.Position)) return false;
            Stop();
            var profile = plugin.Profiles.Get(player);
            plugin.Wallet.Change(profile, 5, "Tajemnicza przesyłka");
            plugin.Levels.GiveXp(player, 50, "przesyłka");
            plugin.Profiles.Save(profile);
            response = "Odebrano 5 zCoin i 50 bazowych XP.";
            return true;
        }

        public bool Start(string id)
        {
            if (!Round.InProgress) return false;
            var extension = plugin.Api.Events.Items.FirstOrDefault(e => e.Id == id);
            var kind = Incident.None;
            if (extension == null && (!Enum.TryParse(id, true, out kind) || kind == Incident.None ||
                !plugin.Config.Incidents.TryGetValue(kind, out var scenario) ||
                Player.List.Count(p => p.IsAlive && !p.IsNPC) < scenario.Players)) return false;
            if (kind == Incident.Anomaly && !plugin.Config.CoinEnabled) return false;
            var solo = Player.List.Where(x => x.IsAlive && !x.IsNPC && x.UserId != null)
                .GroupBy(x => x.Role.Side).Where(g => g.Count() == 1).Select(g => g.First()).ToList();
            if (kind == Incident.LastHope && solo.Count == 0) return false;
            Stop();
            Current = kind;
            external = extension;
            start = Mirror.NetworkTime.time;
            until = start + (external?.Seconds ?? plugin.Config.Incidents[kind].Duration);
            try
            {
                string message = external == null ? plugin.Config.Incidents[kind].Goal : external.Name;
                if (external != null) external.Start();
                if (kind == Incident.LastHope)
                    foreach (var p in solo) survivors[p.UserId] = p.Role.Side;
                if (kind == Incident.Parcel)
                {
                    var rooms = Room.List.Where(r => r.Zone == ZoneType.Entrance &&
                        r.Type.ToString().IndexOf("Straight", StringComparison.OrdinalIgnoreCase) >= 0).ToArray();
                    if (rooms.Length == 0) { Stop(); return false; }
                    var room = rooms[random.Next(rooms.Length)];
                    Vector3 pos = room.Position + Vector3.up * .45f;
                    parcel = Primitive.Create(null, pos, Quaternion.identity,
                        new Vector3(.9f, .8f, .9f), PrimitiveToyType.Cube, PrimitiveFlags.Visible, new Color(.07f, .76f, .6f), true);
                    label = Text.Create(null, pos + Vector3.up * .8f, Quaternion.identity, Vector3.one * .02f,
                        "<color=#61EFCD>zCORE  /  .paczka</color>", new Vector2(32, 6), true);
                    message += " • Entrance";
                }
                foreach (var player in Player.List) Ui.Notify(player, Overlay.Blue, Ui.Safe(Status), Ui.Safe(message));
                return true;
            }
            catch (Exception e) { Log.Error($"Wydarzenie {id}: {e}"); Stop(); return false; }
        }

        public void Tick(double now)
        {
            if (Name == null)
            {
                if (!plugin.Config.IncidentsEnabled || now < next) return;
                next = now + plugin.Config.IncidentInterval;
                var ids = plugin.Config.Incidents.Keys.Select(k => k.ToString()).Concat(plugin.Api.Events.Items.Select(e => e.Id));
                foreach (string id in ids.OrderBy(_ => random.Next()).ToList()) if (Start(id)) break;
                return;
            }
            if (external != null && !plugin.Api.Events.Has(external)) { Stop(); return; }
            if (Current == Incident.Blackout && phase < zones.Length && now >= start + phase * 10)
                Map.TurnOffAllLights((float)Math.Max(1, until - now), zones[phase++]);
            if (now < until) return;
            if (Current == Incident.LastHope)
                foreach (var p in Player.List.Where(p => p.IsAlive && p.UserId != null &&
                    survivors.TryGetValue(p.UserId, out var side) && side == p.Role.Side).ToArray())
                    plugin.Levels.GiveXp(p, 75, "ostatnia nadzieja");
            Stop();
        }

        public void Remove(string id) { if (id != null) survivors.Remove(id); }

        public void Stop()
        {
            var previous = external;
            external = null;
            if (Current == Incident.Blackout && phase > 0) Map.TurnOnAllLights(zones.Take(phase).ToArray());
            if (parcel?.Base != null) parcel.Destroy();
            if (label?.Base != null) label.Destroy();
            label = null;
            parcel = null;
            phase = 0;
            repaired.Clear();
            survivors.Clear();
            Current = Incident.None;
            if (previous != null) CoreApi.Safe(() => { previous.Stop(); return true; }, false);
        }
    }
}
