using PlayerRoles;
using System.Collections.Generic;
using System.Linq;
using Exiled.Events.EventArgs.Player;
using MapGeneration;
using UnityEngine;
using Player = Exiled.API.Features.Player;

namespace zCore.Features
{
    /// <summary>
    /// Dane minimapy. Gra układa pokoje na siatce 15×15 m: <see cref="RoomIdentifier.MainCoords"/> i
    /// <see cref="RoomIdentifier.AdditionalPreCullingCoords"/> to pola zajęte przez pokój, a <see cref="RoomIdentifier.ConnectedRooms"/>
    /// to przejścia (z drzwiami i bez), dopisywane przy stawianiu łączników. Z tego powstaje mapa każdej strefy, raz na rundę.
    /// Odwiedzone pokoje zbiera event Exiled RoomChanged.
    /// </summary>
    internal static class Minimap
    {
        public static readonly FacilityZone[] Zones = { FacilityZone.LightContainment, FacilityZone.HeavyContainment, FacilityZone.Entrance };

        internal sealed class Layout
        {
            public FacilityZone Zone;
            public int MinX, MaxX, MinZ, MaxZ;
            public readonly Dictionary<Vector2Int, RoomIdentifier> Cells = new();
            public readonly List<(Vector2Int A, Vector2Int B)> Links = new();
            public readonly Dictionary<RoomIdentifier, Vector2Int> Anchors = new();
            public int Columns => MaxX - MinX + 1;
            public int Rows => MaxZ - MinZ + 1;
        }

        private static readonly Dictionary<FacilityZone, Layout> layouts = new();
        private static readonly Dictionary<Player, HashSet<RoomIdentifier>> visited = new();

        public static void Register() => Exiled.Events.Handlers.Player.RoomChanged += OnRoomChanged;

        public static void Unregister() => Exiled.Events.Handlers.Player.RoomChanged -= OnRoomChanged;

        /// <summary>Nowa runda to nowa mapa.</summary>
        public static void Reset()
        {
            layouts.Clear();
            visited.Clear();
        }

        public static void Forget(Player player) => visited.Remove(player);

        public static bool Visited(Player player, RoomIdentifier room) => visited.TryGetValue(player, out var set) && set.Contains(room);

        public static int VisitedCount(Player player, Layout layout) =>
            visited.TryGetValue(player, out var set) ? layout.Anchors.Keys.Count(set.Contains) : 0;

        private static void OnRoomChanged(RoomChangedEventArgs ev)
        {
            if (ev.Player == null || ev.NewRoom == null) return;
            if (!visited.TryGetValue(ev.Player, out var set)) visited[ev.Player] = set = new HashSet<RoomIdentifier>();
            set.Add(ev.NewRoom.Identifier);
        }

        /// <summary>Mapa strefy; pusta, dopóki gra nie zarejestruje pól (wtedy nic nie trafia do pamięci podręcznej).</summary>
        public static Layout Get(FacilityZone zone)
        {
            if (layouts.TryGetValue(zone, out var cached)) return cached;
            var layout = Build(zone);
            if (layout.Cells.Count > 0) layouts[zone] = layout;
            return layout;
        }

        private static Layout Build(FacilityZone zone)
        {
            var layout = new Layout { Zone = zone, MinX = int.MaxValue, MinZ = int.MaxValue, MaxX = int.MinValue, MaxZ = int.MinValue };
            var cells = new Dictionary<RoomIdentifier, List<Vector2Int>>();
            foreach (var room in RoomIdentifier.AllRoomIdentifiers)
            {
                if (room == null || room.Zone != zone || !room.MainCoords.HasValue) continue;
                var main = Flat(room.MainCoords.Value);
                var list = new List<Vector2Int> { main };
                if (room.AdditionalPreCullingCoords != null)
                    foreach (var extra in room.AdditionalPreCullingCoords)
                        if (!list.Contains(Flat(extra))) list.Add(Flat(extra));
                cells[room] = list;
                layout.Anchors[room] = main;
                foreach (var c in list)
                {
                    layout.Cells[c] = room;
                    layout.MinX = Mathf.Min(layout.MinX, c.x);
                    layout.MaxX = Mathf.Max(layout.MaxX, c.x);
                    layout.MinZ = Mathf.Min(layout.MinZ, c.y);
                    layout.MaxZ = Mathf.Max(layout.MaxZ, c.y);
                }
            }

            var seen = new HashSet<(Vector2Int, Vector2Int)>();
            void Link(Vector2Int a, Vector2Int b)
            {
                if (a.x != b.x && a.y != b.y) return; // tylko odcinki wzdłuż siatki
                var key = a.x < b.x || (a.x == b.x && a.y < b.y) ? (a, b) : (b, a);
                if (seen.Add(key)) layout.Links.Add(key);
            }
            foreach (var pair in cells)
            {
                // Pokój na kilku polach rysuje się jako jedna bryła.
                foreach (var a in pair.Value)
                    foreach (var b in pair.Value)
                        if (Distance(a, b) == 1) Link(a, b);
                foreach (var other in pair.Key.ConnectedRooms)
                {
                    if (other == null || !cells.TryGetValue(other, out var theirs)) continue;
                    var best = (A: layout.Anchors[pair.Key], B: layout.Anchors[other]);
                    int bestDistance = int.MaxValue;
                    foreach (var a in pair.Value)
                        foreach (var b in theirs)
                            if (Distance(a, b) < bestDistance) { bestDistance = Distance(a, b); best = (a, b); }
                    Link(best.A, best.B);
                }
            }
            return layout;
        }

        private static Vector2Int Flat(Vector3Int c) => new(c.x, c.z);

        private static int Distance(Vector2Int a, Vector2Int b) => Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);

        /// <summary>Rozmiar pola w pikselach i przesunięcie, żeby strefa wypełniła panel i stała na środku.</summary>
        public static (float Cell, float X, float Y) Fit(int columns, int rows, float width, float height, float padding, float maxCell)
        {
            if (columns <= 0 || rows <= 0) return (maxCell, width / 2, height / 2);
            float cell = Mathf.Min(maxCell, Mathf.Min((width - 2 * padding) / columns, (height - 2 * padding) / rows));
            return (cell, (width - columns * cell) / 2, (height - rows * cell) / 2);
        }

        /// <summary>Krótki napis na mapie dla ważnych miejsc; null dla zwykłych korytarzy.</summary>
        public static string Label(RoomName name) => name switch
        {
            RoomName.LczClassDSpawn => "KLASA D",
            RoomName.Lcz914 => "914",
            RoomName.Lcz173 => "173",
            RoomName.Lcz330 => "330",
            RoomName.LczArmory => "ZBROJOWNIA",
            RoomName.LczGlassroom => "GR-18",
            RoomName.LczComputerRoom => "PC",
            RoomName.LczCheckpointA => "WINDA A",
            RoomName.LczCheckpointB => "WINDA B",
            RoomName.LczCheckpointC => "WINDA C",
            RoomName.HczCheckpointA => "WINDA A",
            RoomName.HczCheckpointB => "WINDA B",
            RoomName.HczCheckpointC => "WINDA C",
            RoomName.HczCheckpointToEntranceZone => "CHECKPOINT",
            RoomName.Hcz049 => "049",
            RoomName.Hcz079 => "079",
            RoomName.Hcz096 => "096",
            RoomName.Hcz106 => "106",
            RoomName.Hcz939 => "939",
            RoomName.Hcz127 => "127",
            RoomName.HczMicroHID => "MICRO-HID",
            RoomName.HczArmory => "ZBROJOWNIA",
            RoomName.HczWarhead => "GŁOWICA",
            RoomName.HczServers => "SERWERY",
            RoomName.EzGateA => "BRAMA A",
            RoomName.EzGateB => "BRAMA B",
            RoomName.EzIntercom => "INTERKOM",
            RoomName.EzEvacShelter => "SCHRON",
            _ => null,
        };

        public static string Title(RoomIdentifier room)
        {
            if (room == null) return "Nieznane miejsce";
            string label = Label(room.Name);
            if (label != null) return char.IsDigit(label[0]) ? "SCP-" + label : label;
            return room.Shape switch
            {
                RoomShape.Endroom => "ŚLEPY KONIEC",
                RoomShape.Curve => "ZAKRĘT",
                RoomShape.TShape => "ROZWIDLENIE",
                RoomShape.XShape => "SKRZYŻOWANIE",
                _ => "KORYTARZ",
            };
        }

        public static string ZoneName(FacilityZone zone) => zone switch
        {
            FacilityZone.LightContainment => "LIGHT",
            FacilityZone.HeavyContainment => "HEAVY",
            FacilityZone.Entrance => "ENTRANCE",
            FacilityZone.Surface => "SURFACE",
            _ => "-",
        };

        public static string ZoneLong(FacilityZone zone) => zone switch
        {
            FacilityZone.LightContainment => "LIGHT CONTAINMENT ZONE",
            FacilityZone.HeavyContainment => "HEAVY CONTAINMENT ZONE",
            FacilityZone.Entrance => "ENTRANCE ZONE",
            FacilityZone.Surface => "SURFACE ZONE",
            _ => "-",
        };

        /// <summary>Nazwa roli na plakietce gracza, jak w grze (po angielsku).</summary>
        public static string RoleName(RoleTypeId role) => role switch
        {
            RoleTypeId.ClassD => "CLASS-D",
            RoleTypeId.Scientist => "SCIENTIST",
            RoleTypeId.FacilityGuard => "FACILITY GUARD",
            RoleTypeId.NtfPrivate => "NTF PRIVATE",
            RoleTypeId.NtfSergeant => "NTF SERGEANT",
            RoleTypeId.NtfSpecialist => "NTF SPECIALIST",
            RoleTypeId.NtfCaptain => "NTF CAPTAIN",
            RoleTypeId.ChaosConscript => "CHAOS CONSCRIPT",
            RoleTypeId.ChaosRifleman => "CHAOS RIFLEMAN",
            RoleTypeId.ChaosMarauder => "CHAOS MARAUDER",
            RoleTypeId.ChaosRepressor => "CHAOS REPRESSOR",
            RoleTypeId.Scp0492 => "SCP-049-2",
            RoleTypeId.Tutorial => "TUTORIAL",
            _ when role.ToString().StartsWith("Scp") => "SCP-" + role.ToString().Substring(3),
            _ => role.ToString().ToUpperInvariant(),
        };

        /// <summary>Krótki znak w kółku gracza.</summary>
        public static string RoleGlyph(RoleTypeId role) => role switch
        {
            RoleTypeId.ClassD => "D",
            RoleTypeId.Scientist => "S",
            RoleTypeId.FacilityGuard => "G",
            RoleTypeId.NtfPrivate or RoleTypeId.NtfSergeant or RoleTypeId.NtfSpecialist or RoleTypeId.NtfCaptain => "N",
            RoleTypeId.ChaosConscript or RoleTypeId.ChaosRifleman or RoleTypeId.ChaosMarauder or RoleTypeId.ChaosRepressor => "CI",
            RoleTypeId.Scp0492 => "Z",
            RoleTypeId.Tutorial => "T",
            _ when role.ToString().StartsWith("Scp") => role.ToString().Substring(3),
            _ => "?",
        };
    }
}
