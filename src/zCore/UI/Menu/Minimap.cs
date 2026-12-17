using PlayerRoles;
using System.Collections.Generic;
using System.Linq;
using Exiled.Events.EventArgs.Player;
using MapGeneration;
using InventorySystem.Items;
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
            /// <summary>Przejścia między pokojami (z Links), do liczenia zasięgu mgły.</summary>
            public readonly Dictionary<RoomIdentifier, List<RoomIdentifier>> Neighbors = new();
            public int Columns => MaxX - MinX + 1;
            public int Rows => MaxZ - MinZ + 1;
        }

        private static readonly Dictionary<FacilityZone, Layout> layouts = new();
        private static readonly Dictionary<Player, HashSet<RoomIdentifier>> visited = new();
        private static readonly Dictionary<Player, RoomIdentifier> waypoints = new();

        public static void Register() => Exiled.Events.Handlers.Player.RoomChanged += OnRoomChanged;

        public static void Unregister() => Exiled.Events.Handlers.Player.RoomChanged -= OnRoomChanged;

        /// <summary>Nowa runda to nowa mapa.</summary>
        public static void Reset()
        {
            layouts.Clear();
            MenuView.ClearPickups();
            visited.Clear();
            waypoints.Clear();
        }

        public static void Forget(Player player)
        {
            visited.Remove(player);
            waypoints.Remove(player);
        }

        // ---- znacznik (jeden na gracza, jak w GTA) ----

        public static RoomIdentifier Waypoint(Player player) => player != null && waypoints.TryGetValue(player, out var room) ? room : null;

        public static void SetWaypoint(Player player, RoomIdentifier room)
        {
            if (room == null) waypoints.Remove(player);
            else waypoints[player] = room;
        }

        public static bool Visited(Player player, RoomIdentifier room) => visited.TryGetValue(player, out var set) && set.Contains(room);

        public static int VisitedCount(Player player, Layout layout) =>
            visited.TryGetValue(player, out var set) ? layout.Anchors.Keys.Count(set.Contains) : 0;

        private static void OnRoomChanged(RoomChangedEventArgs ev)
        {
            if (ev.Player == null || ev.NewRoom == null) return;
            if (!visited.TryGetValue(ev.Player, out var set)) visited[ev.Player] = set = new HashSet<RoomIdentifier>();
            set.Add(ev.NewRoom.Identifier);
            if (Waypoint(ev.Player) != ev.NewRoom.Identifier) return;
            waypoints.Remove(ev.Player);
            Ui.Notify(ev.Player, Overlay.Purple, "GPS", $"Jesteś na miejscu: {Title(ev.NewRoom.Identifier)}");
        }

        /// <summary>
        /// Trasa GPS po pokojach strefy, w której stoi gracz (BFS po <see cref="Layout.Neighbors"/>). Gdy cel jest w innej strefie,
        /// trasa prowadzi do najbliższego wyjścia w jej stronę (winda albo checkpoint), a <paramref name="next"/> mówi, dokąd.
        /// </summary>
        public static bool Route(RoomIdentifier from, RoomIdentifier to, List<RoomIdentifier> path, out FacilityZone next)
        {
            path.Clear();
            next = FacilityZone.None;
            if (from == null || to == null || !Zones.Contains(from.Zone)) return false;
            var layout = Get(from.Zone);
            if (!layout.Anchors.ContainsKey(from)) return false;
            if (from.Zone != to.Zone) next = Toward(from.Zone, to.Zone);
            var parent = new Dictionary<RoomIdentifier, RoomIdentifier> { [from] = null };
            var queue = new Queue<RoomIdentifier>();
            queue.Enqueue(from);
            while (queue.Count > 0)
            {
                var room = queue.Dequeue();
                if (next == FacilityZone.None ? room == to : IsExit(room, next))
                {
                    for (var r = room; r != null; r = parent[r]) path.Add(r);
                    path.Reverse();
                    return true;
                }
                if (!layout.Neighbors.TryGetValue(room, out var around)) continue;
                foreach (var other in around)
                    if (!parent.ContainsKey(other))
                    {
                        parent[other] = room;
                        queue.Enqueue(other);
                    }
            }
            return false;
        }

        /// <summary>Strefy łączą się LIGHT – HEAVY – ENTRANCE, więc z LIGHT do ENTRANCE jedzie się przez HEAVY.</summary>
        private static FacilityZone Toward(FacilityZone from, FacilityZone to) => from switch
        {
            FacilityZone.LightContainment => FacilityZone.HeavyContainment,
            FacilityZone.Entrance => FacilityZone.HeavyContainment,
            _ => to == FacilityZone.LightContainment ? FacilityZone.LightContainment : FacilityZone.Entrance,
        };

        /// <summary>Windy LIGHT/HEAVY mają nazwy, a przejście HEAVY/ENTRANCE to pokój połączony z drugą strefą.</summary>
        private static bool IsExit(RoomIdentifier room, FacilityZone toward)
        {
            switch (room.Name)
            {
                case RoomName.LczCheckpointA or RoomName.LczCheckpointB or RoomName.LczCheckpointC:
                    return toward == FacilityZone.HeavyContainment;
                case RoomName.HczCheckpointA or RoomName.HczCheckpointB or RoomName.HczCheckpointC:
                    return toward == FacilityZone.LightContainment;
                case RoomName.HczCheckpointToEntranceZone:
                    return toward == FacilityZone.Entrance;
            }
            foreach (var other in room.ConnectedRooms)
                if (other != null && other.Zone == toward) return true;
            return false;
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
            foreach (var (a, b) in layout.Links)
            {
                RoomIdentifier ra = layout.Cells[a], rb = layout.Cells[b];
                if (ra == rb) continue;
                Neighbor(layout, ra, rb);
                Neighbor(layout, rb, ra);
            }
            return layout;
        }

        private static void Neighbor(Layout layout, RoomIdentifier from, RoomIdentifier to)
        {
            if (!layout.Neighbors.TryGetValue(from, out var list)) layout.Neighbors[from] = list = new List<RoomIdentifier>();
            if (!list.Contains(to)) list.Add(to);
        }

        /// <summary>Pokoje najwyżej <paramref name="steps"/> przejść od <paramref name="start"/> (BFS po grafie strefy), razem ze startem.</summary>
        public static void Reach(Layout layout, RoomIdentifier start, int steps, HashSet<RoomIdentifier> result)
        {
            result.Clear();
            if (start == null || !layout.Anchors.ContainsKey(start)) return;
            result.Add(start);
            var ring = new List<RoomIdentifier> { start };
            for (int step = 0; step < steps && ring.Count > 0; step++)
            {
                var next = new List<RoomIdentifier>();
                foreach (var room in ring)
                    if (layout.Neighbors.TryGetValue(room, out var around))
                        foreach (var other in around)
                            if (result.Add(other)) next.Add(other);
                ring = next;
            }
        }

        // ---- tiery ----

        public const int MaxTier = 5;
        public static readonly string[] TierNames = { "ZWIAD", "KARTOGRAF", "TROPICIEL", "ŁOWCA", "OMNI" };
        /// <summary>Ile przejść od gracza widać (tier 5 widzi całą mapę).</summary>
        public static readonly int[] TierReach = { 2, 3, 4, 6, int.MaxValue };
        public static readonly string[] TierPerks =
        {
            "2 pokoje w każdą stronę  ·  tylko twoja strefa",
            "3 pokoje  ·  pamięć odwiedzonych  ·  sojusznicy w zasięgu  ·  inne strefy",
            "4 pokoje  ·  sojusznicy w całej strefie  ·  przedmioty w zasięgu",
            "6 pokoi  ·  wrogowie w zasięgu  ·  filtr wartościowych przedmiotów",
            "cała mapa  ·  wszyscy gracze  ·  wszystkie przedmioty",
        };

        /// <summary>Tier z poziomu (liczba spełnionych progów, co najmniej 1). Widz dostaje pełną mapę.</summary>
        public static int Tier(Plugin plugin, Player player)
        {
            if (!player.IsAlive) return MaxTier;
            var profile = plugin.Profiles.Get(player);
            return profile == null ? 1 : Tier(plugin, profile);
        }

        public static int Tier(Plugin plugin, Data.PlayerProfile profile)
        {
            int tier = 0;
            foreach (int level in plugin.Config.MinimapTierLevels.Take(MaxTier))
                if (plugin.Levels.MeetsLevel(profile, level)) tier++;
            return Mathf.Clamp(tier, 1, MaxTier);
        }

        // ---- przedmioty ----

        public static Color ItemColor(ItemCategory category) => category switch
        {
            ItemCategory.Keycard => new Color(.95f, .72f, .29f),
            ItemCategory.Medical => new Color(.29f, .89f, .54f),
            ItemCategory.Firearm or ItemCategory.SpecialWeapon => new Color(1f, .54f, .24f),
            ItemCategory.Grenade => new Color(1f, .28f, .28f),
            ItemCategory.SCPItem => new Color(.78f, .42f, 1f),
            ItemCategory.Armor => new Color(.29f, .64f, 1f),
            ItemCategory.Ammo => new Color(.54f, .59f, .63f),
            _ => new Color(.8f, .84f, .87f),
        };

        public static string ItemName(ItemType type) => type switch
        {
            ItemType.MicroHID => "MICRO-HID",
            ItemType.Jailbird => "JAILBIRD",
            ItemType.ParticleDisruptor => "3-X DISRUPTOR",
            ItemType.GunSCP127 => "SCP-127",
            ItemType.AntiSCP207 => "ANTI SCP-207",
            ItemType.GunE11SR => "E-11-SR",
            ItemType.GunFRMG0 => "FR-MG-0",
            ItemType.GunLogicer => "LOGICER",
            ItemType.GunShotgun => "SHOTGUN",
            ItemType.ArmorHeavy => "HEAVY ARMOR",
            ItemType.KeycardO5 => "O5",
            ItemType.KeycardFacilityManager => "FACILITY MANAGER",
            ItemType.KeycardMTFCaptain => "MTF CAPTAIN",
            ItemType.KeycardChaosInsurgency => "CHAOS CARD",
            ItemType.KeycardContainmentEngineer => "ENGINEER CARD",
            _ when type.ToString().StartsWith("SCP") => "SCP-" + type.ToString().Substring(3).ToUpperInvariant(),
            _ => type.ToString().Replace("Gun", "").Replace("Keycard", "").ToUpperInvariant(),
        };

        /// <summary>Środek pola siatki na planie (piksele od lewego górnego rogu strefy, północ w górę).</summary>
        public static Vector2 PlanPoint(Layout layout, float cell, Vector2Int c) =>
            new((c.x - layout.MinX + .5f) * cell, (layout.MaxZ - c.y + .5f) * cell);

        // The plan is schematic. Keep local offsets inside the room, including multi-cell rooms.
        public static Vector2 PlanPoint(Layout layout, float cell, Vector3 world, RoomIdentifier room)
        {
            float x = world.x / RoomIdentifier.GridScale.x, z = world.z / RoomIdentifier.GridScale.z;
            var grid = new Vector2Int(Mathf.RoundToInt(x), Mathf.RoundToInt(z));
            if (room != null && (!layout.Cells.TryGetValue(grid, out var owner) || owner != room)
                && layout.Anchors.TryGetValue(room, out var anchor)) grid = anchor;
            return PlanPoint(layout, cell, grid) + new Vector2(LocalOffset(x - grid.x), -LocalOffset(z - grid.y)) * cell;
        }

        internal static float LocalOffset(float delta) => Mathf.Clamp(delta, -.5f, .5f) * .4f;

        internal static Vector2 EdgePoint(Vector2 delta, float halfWidth, float halfHeight)
        {
            float scale = Mathf.Max(1f, Mathf.Max(Mathf.Abs(delta.x) / halfWidth, Mathf.Abs(delta.y) / halfHeight));
            return delta / scale;
        }

        internal static (int Tiles, int Links) Capacity()
        {
            int tiles = 0, links = 0;
            foreach (var zone in Zones)
            {
                var layout = Get(zone);
                tiles = Mathf.Max(tiles, layout.Cells.Count);
                links = Mathf.Max(links, layout.Links.Count);
            }
            return (tiles, links);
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
