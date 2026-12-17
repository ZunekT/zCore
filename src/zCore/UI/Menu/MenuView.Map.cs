using System.Collections.Generic;
using System.Linq;
using CustomPlayerEffects;
using DisplayKit.Elements;
using DisplayKit.Enums;
using Exiled.API.Features.Pickups;
using MapGeneration;
using PlayerRoles;
using UnityEngine;
using UnityEngine.UIElements;
using Player = Exiled.API.Features.Player;
using UiScale = UnityEngine.UIElements.Scale;

namespace zCore.Features
{
    /// <summary>
    /// Plan strefy z polnoca u gory. Geometria, ikony i kursor korzystaja ze wspolnej projekcji.
    /// Tier gracza (<see cref="Minimap.Tier(Plugin, Player)"/>) decyduje, ile pokoi widać przez mgłę i kogo/co widać na planie.
    /// </summary>
    internal sealed partial class MenuView
    {
        // Okno mapy w pikselach ekranu 1920×1080: x 4%, y 13%, 62% × 74%.
        private const float MapLeft = 76.8f, MapTop = 140.4f, MapWidth = 1190.4f, MapHeight = 799.2f, MapHead = 58f, MapFoot = 52f;
        private const float Smooth = 18f;
        private const int LabelPool = 24, PinPool = 16, ItemPool = 40, ListRows = 10, ProgressSegments = 20;
        private const float Memory = .34f;
        private static readonly Color Ground = Hex("#091426"), Floor = Hex("#233D58"), FloorLit = Hex("#38688C"), TagBack = Hex("#050b10", .9f),
            Enemy = Hex("#ff4848"), Ally = Hex("#f4f7f9"), Strip = Hex("#050b10", .82f);

        private sealed class Pin
        {
            public DisplayElement Box, Dot, Diamond, Tag, Bar;
            public DisplayText Nick, Role;
            public float Width;
            public Vector2 Shown;
            public bool Placed;
        }

        private struct Seen
        {
            public Player Player;
            public RoomIdentifier Room;
            public bool Enemy;
        }

        /// <summary>Kafelek albo łącznik planu z własną jasnością we mgle.</summary>
        private sealed class Fog
        {
            public DisplayElement Box;
            public RoomIdentifier A, B;
            public bool Applied;
            public float Shown, Goal;
        }

        private sealed class Blip
        {
            public DisplayElement Box, Dot, Pill;
            public DisplayText Name;
            public Pickup Item;
            public Vector2 At;
        }

        private DisplayElement mapGroup, viewport, fogNote, wp, wpPulse, wpTag, world, plan, overlay, me, mePulse, north, tip;
        private DisplayText wpText, mapZone, tierChip, allyCount, enemyCount, roomCount, roomBig, roomSub, listNote, progressValue, tipTitle, tipLine;
        private readonly List<DisplayElement> tilePool = new(), linkPool = new(), progressParts = new();
        private readonly List<(DisplayElement Box, DisplayText Text)> labelPool = new();
        private readonly List<(DisplayElement Box, Vector2 At, float Below, Fog Room)> drawnLabels = new();
        private readonly List<Pin> pins = new();
        private readonly List<(DisplayElement Row, DisplayElement Chip, DisplayText Nick, DisplayText Role)> playerRows = new();
        private readonly List<Btn> zoneButtons = new();
        private readonly List<Fog> drawnTiles = new(), drawnLinks = new();
        private readonly Dictionary<RoomIdentifier, Fog> tileOf = new();
        private readonly HashSet<RoomIdentifier> sight = new();
        private readonly List<Blip> blips = new();
        private readonly List<(Pickup Item, bool Valuable, Vector3 Position, RoomIdentifier Room)> items = new();
        private int tier = 1;
        private static readonly Color Gps = Hex("#BE91FF");
        private readonly List<RoomIdentifier> route = new();
        private readonly HashSet<RoomIdentifier> routeSet = new();
        private readonly HashSet<(RoomIdentifier, RoomIdentifier)> routePairs = new();
        private RoomIdentifier routeFrom, routeTo;
        private FacilityZone routeNext;
        private RoomIdentifier sightFrom;
        private int sightTier;
        private readonly List<Seen> seen = new(), pinned = new(), inZone = new();
        private readonly List<Rect> taken = new();
        private static readonly int[] Slots = { 0, 1, -1, 2, -2 };
        private Minimap.Layout drawn;
        private float cell, drawnAt = -1;
        private Vector2 mapFocus;
        private bool follow;
        private RoomIdentifier shadedRoom, shadedTarget;
        private int shadedTier;
        private bool shadedMemory;
        private FacilityZone shownZone = FacilityZone.LightContainment;
        private bool followZone = true;
        private RoomIdentifier hovered;

        private static readonly Vector2 Overview = new(MapWidth / 2, MapHead + (MapHeight - MapHead - MapFoot) / 2);

        private void BuildMap()
        {
            mapGroup = NewLayer(504);
            viewport = Fill(Abs(mapGroup, 4, 13, 62, 74), Ground, 1, PanelLine, 8);
            viewport.Display.Overflow = Overflow.Hidden;

            // North-up overview. Tiles, labels and hit testing use the same origin.
            world = Px(viewport, Overview.x, Overview.y, 0, 0);
            plan = Px(world, 0, 0, 0, 0);
            var capacity = Minimap.Capacity();
            for (int i = 0; i < capacity.Links; i++) linkPool.Add(Hidden(Fill(Px(plan, 0, 0, 0, 0), Floor)));
            for (int i = 0; i < capacity.Tiles; i++) tilePool.Add(Hidden(Fill(Px(plan, 0, 0, 0, 0), Floor, 2, Clear, 5)));

            fogNote = Hidden(Center(Px(viewport, 0, MapHead, MapWidth, MapHeight - MapHead - MapFoot)));
            Txt(fogNote, "NIEZBADANE", 26, Muted, FontType.RobotoMonoBold, 8);
            Txt(fogNote, "Plan pojawi się, gdy tu dotrzesz", 14, Muted, FontType.RobotoMedium).Spacing.MarginTop = 10f;

            // Nad planem, bez obrotu: podpisy, gracze, strzałka, kierunek północy.
            overlay = Px(viewport, 0, 0, MapWidth, MapHeight);
            for (int i = 0; i < LabelPool; i++)
            {
                var box = Hidden(Center(Fill(Px(overlay, 0, 0, 100, 20), TagBack, 1, PanelLine, 3)));
                labelPool.Add((box, Txt(box, "", 11, Soft, FontType.RobotoMonoBold, 1)));
            }
            for (int i = 0; i < ItemPool; i++) blips.Add(BuildBlip());
            for (int i = 0; i < PinPool; i++) pins.Add(BuildPin());
            wp = BuildWaypoint(overlay, out wpPulse, out wpTag, out wpText);

            me = Px(overlay, 0, 0, 0, 0);
            mePulse = Fill(Px(me, -26, -26, 52, 52), Clear, 2, accent, 26);
            Turn(Fill(Px(me, -13, -15, 26, 26), accent, 3, Dark, 3), 45);
            Turn(Fill(Px(me, -8, 2, 16, 16), Ground), 45);
            Show(me, false);

            north = Center(Fill(Px(overlay, -14, -14, 28, 28), TagBack, 2, Muted, 14));
            Txt(north, "N", 13, White, FontType.RobotoMonoBold);

            // Paski na górze i dole okna (półprzezroczyste, mapa jedzie pod nimi).
            var head = Row(Fill(Px(viewport, 0, 0, MapWidth, MapHead), Strip), Justify.SpaceBetween);
            head.Spacing.PaddingLeft = 28f;
            head.Spacing.PaddingRight = 28f;
            var left = Row(head.AddElement());
            var tierBox = Center(Fill(left.AddElement(), Tint(.16f), 1, accent, 4));
            tierBox.Spacing.PaddingLeft = 10f;
            tierBox.Spacing.PaddingRight = 10f;
            tierBox.Size.Height = 26f;
            tierBox.Spacing.MarginRight = 16f;
            tierChip = Txt(tierBox, "", 12, accent, FontType.RobotoMonoBold, 2);
            mapZone = Txt(left, "", 14, Soft, FontType.RobotoMonoBold, 3);
            var counts = Row(head.AddElement());
            allyCount = Counter(counts, Ally, Soft);
            enemyCount = Counter(counts, Enemy, Enemy);
            roomCount = Txt(counts, "", 13, Muted, FontType.RobotoMonoBold, 2);
            var foot = Row(Fill(Px(viewport, 0, MapHeight - MapFoot, MapWidth, MapFoot), Strip));
            foot.Spacing.PaddingLeft = 28f;
            Legend(foot, accent, Clear, 3, "TY");
            Legend(foot, Muted, Ally, 7, "SOJUSZNIK");
            Legend(foot, Muted, Enemy, 7, "WRÓG");
            Legend(foot, Gps, White, 3, "ZNACZNIK");
            Legend(foot, FloorLit, Clear, 3, "ODKRYTE");
            Legend(foot, Minimap.ItemColor(InventorySystem.Items.ItemCategory.Keycard), Dark, 3, "PRZEDMIOT");
            foreach (var (x, y) in new[] { (0f, 0f), (1f, 0f), (0f, 1f), (1f, 1f) })
            {
                Fill(Px(viewport, x * (MapWidth - 30) + 4, y * (MapHeight - 7) + 2 + (y > 0 ? 0 : 2), 26, 3), accent);
                Fill(Px(viewport, x * (MapWidth - 9) + 4 + (x > 0 ? 2 : 0), y * (MapHeight - 30) + 4, 3, 26), accent);
            }

            tip = Hidden(Fill(Px(mapGroup, 0, 0, 250, 54), TagBack, 1, accent, 4));
            tip.Flex.Direction = FlexDirection.Column;
            tip.Align.JustifyContent = Justify.Center;
            tip.Spacing.PaddingLeft = 14f;
            tipTitle = Txt(tip, "", 15, White, FontType.RobotoBold);
            tipLine = Txt(tip, "", 11, Muted, FontType.RobotoMonoBold, 1);

            // Prawa kolumna.
            Caption(Abs(mapGroup, 68, 13.2f, 28, 3.2f), 80).Content = "MINIMAPA";
            var card = Fill(Abs(mapGroup, 68, 17.6f, 28, 10.6f), Panel, 1, PanelLine, 6);
            Fill(Abs(card, 0, 0, 34, 0), accent).Size.Height = 3f;
            card.Flex.Direction = FlexDirection.Column;
            card.Align.JustifyContent = Justify.Center;
            card.Spacing.PaddingLeft = 24f;
            Txt(card, "TWÓJ POKÓJ", 13, Muted, FontType.RobotoMonoMedium, 2);
            roomBig = Txt(card, "", 32, White, FontType.RobotoBold);
            roomSub = Txt(card, "", 14, Gold, FontType.RobotoBold, 1);
            for (int i = 0; i < Minimap.Zones.Length; i++)
            {
                var zone = Minimap.Zones[i];
                zoneButtons.Add(Button(mapGroup, 68 + i * 9.47f, 29.6f, 8.87f, 4.6f, Minimap.ZoneName(zone), null, () => ShowZone(zone), 14, Kind.Normal));
            }

            var list = Fill(Abs(mapGroup, 68, 35.6f, 28, 40.4f), Panel, 1, PanelLine, 6);
            list.Spacing.PaddingLeft = 22f;
            list.Spacing.PaddingRight = 22f;
            list.Spacing.PaddingTop = 16f;
            var top = Row(list.AddElement(), Justify.SpaceBetween);
            top.Spacing.PaddingBottom = 8f;
            Txt(top, "GRACZE W STREFIE", 13, Muted, FontType.RobotoMonoBold, 2);
            listNote = Txt(top, "", 13, Muted, FontType.RobotoMonoMedium, 1);
            for (int i = 0; i < ListRows; i++)
            {
                var row = Row(list.AddElement());
                row.Spacing.PaddingTop = 7f;
                row.Spacing.PaddingBottom = 7f;
                row.Border.TopWidth = 1f;
                row.Border.TopColor = Line;
                var chip = Swatch(row, accent, Ally, 6, 12);
                chip.Spacing.MarginRight = 12f;
                var nick = Txt(row, "", 16, White, FontType.RobotoMedium);
                nick.Flex.Grow = 1f;
                playerRows.Add((row, chip, nick, Txt(row, "", 12, Muted, FontType.RobotoMonoBold, 1)));
                Show(row, false);
            }

            var progress = Fill(Abs(mapGroup, 68, 77.4f, 28, 9.6f), Panel, 1, PanelLine, 6);
            progress.Flex.Direction = FlexDirection.Column;
            progress.Align.JustifyContent = Justify.Center;
            progress.Spacing.PaddingLeft = 22f;
            progress.Spacing.PaddingRight = 22f;
            var line = Row(progress.AddElement(), Justify.SpaceBetween);
            Txt(line, "ODKRYTE POMIESZCZENIA", 13, Muted, FontType.RobotoMonoMedium, 2);
            progressValue = Txt(line, "", 22, accent, FontType.RobotoBold);
            var strip = Row(progress.AddElement());
            strip.Size.Height = 6f;
            strip.Spacing.MarginTop = 12f;
            for (int i = 0; i < ProgressSegments; i++)
            {
                var part = Fill(strip.AddElement(), Track);
                part.Flex.Grow = 1f;
                part.Size.Height = Length.Percent(100);
                if (i < ProgressSegments - 1) part.Spacing.MarginRight = 4f;
                progressParts.Add(part);
            }
        }

        private static DisplayElement Swatch(DisplayElement row, Color color, Color ring, float radius, float size)
        {
            var e = Fill(row.AddElement(), color, ring.a > 0 ? 2 : 0, ring, radius);
            e.Size.Width = size;
            e.Size.Height = size;
            return e;
        }

        private static DisplayText Counter(DisplayElement row, Color ring, Color ink)
        {
            Swatch(row, Muted, ring, 6, 12);
            var t = Txt(row, "", 13, ink, FontType.RobotoMonoBold, 2);
            t.Spacing.MarginLeft = 9f;
            t.Spacing.MarginRight = 26f;
            return t;
        }

        private static void Legend(DisplayElement row, Color color, Color ring, float radius, string text)
        {
            Swatch(row, color, ring, radius, 14).Spacing.MarginRight = 9f;
            Txt(row, text, 12, Muted, FontType.RobotoMonoBold, 1.5f).Spacing.MarginRight = 30f;
        }

        /// <summary>Mała plakietka: pasek w kolorze roli, nick, rola.</summary>
        private Pin BuildPin()
        {
            var p = new Pin { Box = Hidden(Px(overlay, 0, 0, 0, 0)) };
            p.Diamond = Turn(Fill(Px(p.Box, -8, -8, 16, 16), Muted, 2, Ally, 3), 45);
            p.Dot = Fill(Px(p.Box, -9, -9, 18, 18), Muted, 2, Ally, 9);
            p.Tag = Row(Fill(Px(p.Box, 0, 0, 160, 32), TagBack, 1, Clear, 3));
            p.Bar = Fill(p.Tag.AddElement(), Muted);
            p.Bar.Size.Width = 3f;
            p.Bar.Size.Height = 30f;
            p.Bar.Spacing.MarginRight = 8f;
            var column = p.Tag.AddElement();
            column.Flex.Direction = FlexDirection.Column;
            p.Nick = Txt(column, "", 13, White, FontType.RobotoBold);
            p.Role = Txt(column, "", 9, Muted, FontType.RobotoMonoBold, 1);
            return p;
        }

        /// <summary>Znacznik GPS: fioletowy romb z pulsującym pierścieniem i plakietką z nazwą celu i odległością.</summary>
        private DisplayElement BuildWaypoint(DisplayElement parent, out DisplayElement pulse, out DisplayElement tag, out DisplayText text)
        {
            var box = Hidden(Px(parent, 0, 0, 0, 0));
            pulse = Fill(Px(box, -20, -20, 40, 40), Clear, 2, Gps, 20);
            Turn(Fill(Px(box, -10, -10, 20, 20), Gps, 3, White, 3), 45);
            Fill(Px(box, -3, -3, 6, 6), White, 0, Clear, 3);
            tag = Center(Fill(Px(box, -70, 18, 140, 22), TagBack, 1, Gps, 4));
            text = Txt(tag, "", 11, White, FontType.RobotoMonoBold, 1);
            return box;
        }

        /// <summary>Klawisz znacznika w menu: stawia znacznik na pokoju pod kursorem, a na tym samym pokoju go zdejmuje.</summary>

        /// <summary>Znacznik ustawiony komendą: bez sprawdzania kursora i mgły, GPS tworzy się od razu.</summary>
        public void Mark(RoomIdentifier room)
        {
            Minimap.SetWaypoint(Player, room);
            if (screen == Map) RefreshMap();
        }
        public void ToggleMarker()
        {
            if (!constructed || screen != Map || hovered == null || !Player.IsAlive || !plugin.Staff.On("gps", Player)) return;
            if (Minimap.Waypoint(Player) == hovered) Minimap.SetWaypoint(Player, null);
            else
            {
                if (Goal(hovered) <= 0) return; // pokoju we mgle nie da się oznaczyć
                Minimap.SetWaypoint(Player, hovered);
                var box = wp;
                Animate(box, clock, .35f, k => Scale(box, 1.6f - .6f * k), true);
            }
            RefreshMap();
        }

        /// <summary>Plakietka wyśrodkowana pod znacznikiem, szerokość z długości tekstu.</summary>
        private void Label(DisplayElement tag, DisplayText text, string value)
        {
            Set(text, value);
            float width = Mathf.Round(16 + value.Length * 7f);
            PlacePx(tag, -width / 2, 18, width, 22);
        }

        /// <summary>Odległość do celu po płaskim (metry), do plakietek.</summary>
        private int Meters(RoomIdentifier room)
        {
            var d = room.transform.position - Player.Position;
            d.y = 0;
            return Mathf.RoundToInt(d.magnitude);
        }

        /// <summary>Przedmiot: kwadracik w kolorze kategorii, wartościowy dostaje złotą obwódkę i nazwę.</summary>
        private Blip BuildBlip()
        {
            var b = new Blip { Box = Hidden(Px(overlay, 0, 0, 0, 0)) };
            b.Dot = Turn(Fill(Px(b.Box, -5, -5, 10, 10), Muted, 2, Dark, 2), 45);
            b.Pill = Hidden(Center(Fill(Px(b.Box, 12, -10, 80, 20), TagBack, 1, Hex("#f2b84b", .5f), 3)));
            b.Name = Txt(b.Pill, "", 10, Gold, FontType.RobotoMonoBold, 1);
            return b;
        }

        private DisplayElement Hidden(DisplayElement e)
        {
            Show(e, false);
            return e;
        }

        private bool IsShownZone(Btn b)
        {
            int index = zoneButtons.IndexOf(b);
            return screen == Map && index >= 0 && Minimap.Zones[index] == shownZone;
        }

        private void ShowZone(FacilityZone zone)
        {
            if (tier < 2 && zone != PlayerZone()) return;
            shownZone = zone;
            followZone = zone == PlayerZone();
            Paint();
            RefreshMap();
        }

        private bool ZoneOpen(int index) => tier >= 2 || Minimap.Zones[index] == PlayerZone();

        private RoomIdentifier PlayerRoom() => Player.IsAlive ? Player.CurrentRoom?.Identifier : null;

        private FacilityZone PlayerZone() => PlayerRoom()?.Zone ?? FacilityZone.None;

        private static Color Alpha(Color c, float a) => new(c.r, c.g, c.b, a);

        private static string Short(string nick) => nick.Length > 14 ? nick.Substring(0, 13) + "…" : nick;

        private static float TagWidth(string nick, string role) => Mathf.Round(25 + Mathf.Max(nick.Length * 7.6f, role.Length * 6.6f) + 10);

        private bool EnemiesShown => plugin.Config.MinimapShowEnemies && Opt(OptEnemies);

        /// <summary>
        /// Kogo widać zależnie od tieru: T2 sojuszników w zasięgu, T3 wszystkich sojuszników, T4 też wrogów w zasięgu, T5 wszystkich.
        /// Widz widzi wszystkich. Nigdy SCP-079 ani niewidzialnych.
        /// </summary>
        private void CollectSeen()
        {
            seen.Clear();
            bool spectator = !Player.IsAlive;
            foreach (var p in Player.List)
            {
                if (p == Player || !p.IsAlive || p.IsNPC || p.Role.Type is RoleTypeId.Scp079 or RoleTypeId.Overwatch || p.IsEffectActive<Invisible>()) continue;
                var room = p.CurrentRoom?.Identifier;
                if (room == null) continue;
                bool enemy = !spectator && p.Role.Side != Player.Role.Side, near = sight.Contains(room);
                bool shown = spectator || (enemy
                    ? EnemiesShown && (tier >= 5 || near)
                    : Opt(OptAllies) && (tier >= 3 || near));
                if (shown) seen.Add(new Seen { Player = p, Room = room, Enemy = enemy });
            }
        }

        /// <summary>Leżące przedmioty w pokazywanej strefie: od T3 w zasięgu, T5 wszystkie. Pokój z siatki gry, bez kosztownego Pickup.Room.</summary>
        private static readonly List<(Pickup Item, Vector3 Position, RoomIdentifier Room)> pickups = new();
        private static double pickupUntil;
        internal static void ClearPickups()
        {
            pickups.Clear();
            pickupUntil = 0;
        }

        private void CollectItems()
        {
            items.Clear();
            if (!Opt(OptItems)) return;
            bool onlyValuable = Opt(OptValuable);
            var valuable = plugin.Config.MinimapValuableItems;
            double now = Mirror.NetworkTime.time;
            if (now >= pickupUntil)
            {
                pickups.Clear();
                foreach (var item in Pickup.List)
                {
                    if (item == null || !item.IsSpawned) continue;
                    var pos = item.Position;
                    if (pos.TryGetRoom(out var owner) && owner != null) pickups.Add((item, pos, owner));
                }
                pickupUntil = now + .25;
            }
            foreach (var (pickup, position, room) in pickups)
            {
                if (!pickup.IsSpawned || room == null || !drawn.Anchors.ContainsKey(room) || room.Zone != shownZone || (tier < 5 && !sight.Contains(room))) continue;
                bool rare = valuable.Contains(pickup.Type);
                if (onlyValuable && !rare) continue;
                items.Add((pickup, rare, position, room));
            }
            var from = Player.Position;
            items.Sort((a, b) => a.Valuable != b.Valuable ? (a.Valuable ? -1 : 1) : (a.Position - from).sqrMagnitude.CompareTo((b.Position - from).sqrMagnitude));
        }

        /// <summary>Jasność pokoju we mgle: w zasięgu 1, odwiedzony (z pamięcią) przygaszony, reszta 0.</summary>
        private float Goal(RoomIdentifier room) =>
            tier >= 5 || sight.Contains(room) ? 1 : Opt(OptMemory) && Minimap.Visited(Player, room) ? Memory : 0;

        /// <summary>Dwa razy na sekundę: strefa, kolory planu, kto jest widoczny, prawa kolumna.</summary>
        private void RefreshMap()
        {
            var here = PlayerRoom();
            var zone = here?.Zone ?? FacilityZone.None;
            tier = Minimap.Tier(plugin, Player);
            LoadToggles();
            if (tier < 2) followZone = true;
            if (followZone && Minimap.Zones.Contains(zone) && zone != shownZone)
            {
                shownZone = zone;
                Paint();
            }
            var layout = Minimap.Get(shownZone);
            follow = zone == shownZone;
            float wanted = Minimap.Fit(layout.Columns, layout.Rows, MapWidth, MapHeight - MapHead - MapFoot, 44, 104).Cell;
            bool redraw = layout != drawn || wanted != drawnAt || drawnTiles.Count == 0;
            if (redraw) Draw(layout, wanted);

            UpdateSight(here);
            UpdateRoute(here);
            if (redraw || shadedRoom != here || shadedTarget != routeTo || shadedTier != tier || shadedMemory != Opt(OptMemory))
            {
                ShadePlan(drawnTiles, drawnLinks, tileOf, here);
                shadedRoom = here;
                shadedTarget = routeTo;
                shadedTier = tier;
                shadedMemory = Opt(OptMemory);
            }

            bool blind = !drawnTiles.Any(t => t.Goal > 0);
            if (Changed((fogNote, "on"), blind ? 1 : 0) && blind) Animate(fogNote, clock, .4f, k => Display(fogNote, k), true);
            Show(fogNote, blind);

            CollectSeen();
            CollectItems();
            inZone.Clear();
            foreach (var person in seen) if (person.Room.Zone == shownZone) inZone.Add(person);
            inZone.Sort((a, b) => a.Enemy != b.Enemy ? a.Enemy.CompareTo(b.Enemy) : string.CompareOrdinal(a.Player.Nickname, b.Player.Nickname));
            int allies = inZone.Count(s => !s.Enemy), enemies = inZone.Count - allies;

            // Znaczniki: wygląd tylko przy zmianie (każdy setter pamięta wartość), pozycje w MapFrame.
            for (int i = 0; i < pins.Count; i++)
            {
                var pin = pins[i];
                bool used = i < inZone.Count;
                Show(pin.Box, used);
                if (!used) continue;
                var s = inZone[i];
                var color = s.Player.Role.Color;
                bool scp = s.Player.Role.Side == Exiled.API.Enums.Side.Scp;
                Show(pin.Dot, !scp);
                Show(pin.Diamond, scp);
                var shape = scp ? pin.Diamond : pin.Dot;
                Tone(shape, color);
                Edge(shape, s.Enemy ? Enemy : Ally);
                string nick = Short(s.Player.Nickname), role = (s.Enemy ? "WRÓG · " : "") + Minimap.RoleName(s.Player.Role.Type);
                Set(pin.Nick, nick);
                Set(pin.Role, role);
                Ink(pin.Role, s.Enemy ? Enemy : color);
                Tone(pin.Bar, color);
                Edge(pin.Tag, s.Enemy ? Alpha(Enemy, .6f) : Alpha(color, .35f));
                Show(pin.Tag, Opt(OptNicks));
                pin.Width = TagWidth(nick, role);
                if (Changed((pin.Tag, "tw"), pin.Width)) pin.Tag.Size.Width = pin.Width;
            }
            pinned.Clear();
            for (int i = 0; i < inZone.Count && i < pins.Count; i++) pinned.Add(inZone[i]);

            taken.Clear();
            for (int i = 0; i < blips.Count; i++)
            {
                var blip = blips[i];
                bool used = i < items.Count;
                Show(blip.Box, used);
                if (!used) { blip.Item = null; continue; }
                var (item, rare, position, room) = items[i];
                blip.Item = item;
                blip.At = Minimap.PlanPoint(drawn, cell, position, room);
                Tone(blip.Dot, Minimap.ItemColor(item.Category));
                Edge(blip.Dot, rare ? Gold : Dark);
                bool label = rare && Opt(OptNicks);
                Show(blip.Pill, label);
                if (!label) continue;
                string name = Minimap.ItemName(item.Type);
                Set(blip.Name, name);
                float width = Mathf.Round(14 + name.Length * 6.4f);
                if (Changed((blip.Pill, "w"), width)) blip.Pill.Size.Width = width;
                var point = Screen(blip.At);
                var rect = FreeSpot(point, width);
                taken.Add(rect);
                Shift(blip.Pill, rect.x - point.x - 12, rect.y - point.y + 16);
            }

            for (int i = 0; i < playerRows.Count; i++)
            {
                var (row, chip, nick, role) = playerRows[i];
                bool used = i < inZone.Count || (i == 0 && inZone.Count == 0);
                Show(row, used);
                if (!used) continue;
                Show(chip, inZone.Count > 0);
                if (inZone.Count == 0)
                {
                    Set(nick, tier < 2 && Player.IsAlive ? "Radar graczy od TIER 2" : "Nikogo nie widać w zasięgu");
                    Ink(nick, Muted);
                    Set(role, "");
                    continue;
                }
                var s = inZone[i];
                Tone(chip, s.Player.Role.Color);
                Edge(chip, s.Enemy ? Enemy : Ally);
                Ink(nick, White);
                Set(nick, Short(s.Player.Nickname));
                Set(role, Minimap.RoleName(s.Player.Role.Type));
                Ink(role, s.Enemy ? Enemy : s.Player.Role.Color);
            }

            int visited = Minimap.VisitedCount(Player, layout), total = layout.Anchors.Count;
            Set(mapZone, Minimap.ZoneLong(shownZone));
            Set(tierChip, $"T{tier}  {Minimap.TierNames[tier - 1]}");
            Set(allyCount, tier >= 2 || !Player.IsAlive ? $"{allies}" : "-");
            Set(enemyCount, !Player.IsAlive || (tier >= 4 && EnemiesShown) ? $"{enemies}" : "-");
            Set(roomCount, $"{total} POMIESZCZEŃ");
            Set(listNote, inZone.Count > ListRows ? $"{inZone.Count}  ·  +{inZone.Count - ListRows}" : inZone.Count.ToString());
            Set(roomBig, !Player.IsAlive ? "OBSERWUJESZ" : here != null ? Minimap.Title(here) : "-");
            Set(roomSub, Player.IsAlive ? Minimap.ZoneLong(zone) : "Widzisz wszystkich graczy");
            Set(progressValue, $"{visited} / {total}");
            int filled = total == 0 ? 0 : Mathf.RoundToInt((float)visited / total * ProgressSegments);
            for (int i = 0; i < progressParts.Count; i++) Tone(progressParts[i], i < filled ? accent : Track);
            for (int i = 0; i < zoneButtons.Count; i++)
            {
                var z = Minimap.Zones[i];
                bool open = ZoneOpen(i);
                if (Changed((zoneButtons[i].Box, "open"), open ? 1 : 0)) { Show(zoneButtons[i].Box, open); UpdateActive(); }
                int count = seen.Count(s => s.Room.Zone == z) + (zone == z ? 1 : 0);
                Set(zoneButtons[i].Label, count > 0 ? $"{Minimap.ZoneName(z)}  {count}" : Minimap.ZoneName(z));
            }
            var target = Minimap.Waypoint(Player);
            Show(wp, target != null && target.Zone == shownZone && drawn.Anchors.ContainsKey(target));
            if (target != null) Label(wpTag, wpText, $"{Minimap.Title(target)}  ·  {Meters(target)} M");
            LayoutMarkers();
            MapHover(cursorX * 1920f, cursorY * 1080f);
            if (hovered != null) UpdateTip();
            MapFrame(true);
        }

        /// <summary>Przestawia pulę pod nową strefę albo nowe przybliżenie i wprowadza plan krótkim przenikaniem.</summary>
        private void Draw(Minimap.Layout layout, float size)
        {
            drawn = layout;
            drawnAt = cell = size;
            drawnTiles.Clear();
            drawnLinks.Clear();
            drawnLabels.Clear();
            tileOf.Clear();
            PlaceLayout(layout, cell, linkPool, tilePool, drawnTiles, drawnLinks, tileOf);

            int i = 0;
            foreach (var pair in layout.Anchors)
            {
                string label = Minimap.Label(pair.Key.Name);
                if (label == null || i >= labelPool.Count) continue;
                var (box, text) = labelPool[i++];
                float width = 14 + label.Length * 7.6f;
                PlacePx(box, -width / 2, 0, width, 20);
                Set(text, label);
                drawnLabels.Add((box, PlanCell(pair.Value), cell * .32f + 2, tileOf.TryGetValue(pair.Key, out var owner) ? owner : null));
            }
            for (; i < labelPool.Count; i++) Show(labelPool[i].Box, false);

            mapFocus = new Vector2(Mathf.Round(layout.Columns * cell / 2), Mathf.Round(layout.Rows * cell / 2));
            Shift(plan, -mapFocus.x, -mapFocus.y);
        }

        private void LayoutMarkers()
        {
            Shift(north, 26, MapHead + 26);

            foreach (var (box, at, below, room) in drawnLabels)
            {
                float alpha = room == null ? 1 : room.Shown;
                Show(box, alpha > 0);
                if (alpha <= 0) continue;
                Display(box, alpha);
                var s = Screen(at);
                Shift(box, s.x, s.y + below);
            }

            var marked = Minimap.Waypoint(Player);
            if (marked != null && drawn.Anchors.TryGetValue(marked, out var anchor))
            {
                var s = Screen(PlanCell(anchor));
                var edge = new Vector2(Mathf.Clamp(s.x, 26, MapWidth - 26), Mathf.Clamp(s.y, MapHead + 26, MapHeight - MapFoot - 50));
                Shift(wp, edge.x, edge.y);
            }

            foreach (var blip in blips)
            {
                if (blip.Item == null) continue;
                var s = Screen(blip.At);
                Shift(blip.Box, s.x, s.y);
            }
        }

        private float nextMapFrame;
        private void MapFrame(bool force = false)
        {
            if (drawn == null || !force && clock < nextMapFrame) return;
            if (!force && follow != (PlayerZone() == shownZone)) { RefreshMap(); return; }
            nextMapFrame = clock + .05f;
            bool camera = follow && Player.CameraTransform != null;
            Show(me, camera);
            Vector2 self = Overview;
            if (camera)
            {
                self = Screen(Minimap.PlanPoint(drawn, cell, Player.Position, PlayerRoom()));
                Shift(me, self.x, self.y);
                var dir = Player.CameraTransform.forward;
                float bearing = Mathf.Round(Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg);
                if (Changed((me, "bearing"), bearing)) Turn(me, bearing);
            }
            if (pinned.Count == 0) return;
            taken.Clear();
            if (camera) taken.Add(new Rect(self.x - 18, self.y - 18, 36, 36));
            for (int i = 0; i < pinned.Count; i++)
            {
                var p = pinned[i].Player;
                var pin = pins[i];
                var room = p.IsConnected && p.IsAlive ? p.CurrentRoom?.Identifier : null;
                if (room != pinned[i].Room || room == null)
                {
                    Show(pin.Box, false);
                    pin.Placed = false;
                    continue;
                }
                Show(pin.Box, true);
                var s = Screen(Minimap.PlanPoint(drawn, cell, p.Position, room));
                pin.Shown = s;
                pin.Placed = true;
                Shift(pin.Box, pin.Shown.x, pin.Shown.y);
                taken.Add(new Rect(pin.Shown.x - 10, pin.Shown.y - 10, 20, 20));
            }
            for (int i = 0; i < pinned.Count; i++)
            {
                var pin = pins[i];
                if (!pin.Placed || !Opt(OptNicks)) continue;
                var rect = FreeSpot(pin.Shown, pin.Width);
                taken.Add(rect);
                Shift(pin.Tag, rect.x - pin.Shown.x, rect.y - pin.Shown.y);
            }
        }

        private void SetFog(Fog f)
        {
            if (f.Shown == f.Goal && f.Applied) return;
            f.Applied = true;
            f.Shown = f.Goal;
            Show(f.Box, f.Goal > 0);
            if (f.Goal > 0) Display(f.Box, f.Goal);
        }

        private Rect FreeSpot(Vector2 at, float width)
        {
            Rect first = default;
            bool any = false;
            foreach (int k in Slots)
                for (int side = 1; side >= -1; side -= 2)
                {
                    var rect = new Rect(side > 0 ? at.x + 14 : at.x - 14 - width, at.y - 16 + k * 36, width, 32);
                    if (!any) { first = rect; any = true; }
                    bool inside = rect.x >= 10 && rect.xMax <= MapWidth - 10 && rect.y >= MapHead + 4 && rect.yMax <= MapHeight - MapFoot - 4;
                    if (!inside) continue;
                    bool clear = true;
                    foreach (var t in taken)
                        if (rect.x < t.xMax + 3 && t.x < rect.xMax + 3 && rect.y < t.yMax + 3 && t.y < rect.yMax + 3)
                        { clear = false; break; }
                    if (clear) return rect;
                }
            first.x = Mathf.Clamp(first.x, 10, MapWidth - width - 10);
            first.y = Mathf.Clamp(first.y, MapHead + 4, MapHeight - MapFoot - 36);
            return first;
        }

        private Vector2 Screen(Vector2 point) => Overview + point - mapFocus;

        /// <summary>Kursor nad mapą: dymek z nazwą pokoju i tym, kto w nim jest.</summary>
        private void MapHover(float x, float y)
        {
            RoomIdentifier room = null;
            if (drawn != null && cell > 0 && x > MapLeft && x < MapLeft + MapWidth && y > MapTop + MapHead && y < MapTop + MapHeight - MapFoot)
            {
                var d = new Vector2(x - MapLeft, y - MapTop) - Overview;
                var q = mapFocus + d;
                var c = new Vector2Int(Mathf.FloorToInt(q.x / cell) + drawn.MinX, drawn.MaxZ - Mathf.FloorToInt(q.y / cell));
                drawn.Cells.TryGetValue(c, out room);
            }
            if (room != null && hovered != room) Shift(tip, Mathf.Clamp(x + 22, MapLeft, MapLeft + MapWidth - 260), Mathf.Min(y + 18, MapTop + MapHeight - MapFoot - 58));
            if (room == hovered) return;
            hovered = room;
            Show(tip, room != null);
            if (room == null) return;
            UpdateTip();

        }

        private void UpdateTip()
        {
            var inside = seen.Where(s => s.Room == hovered).Select(s => Short(s.Player.Nickname)).ToList();
            if (PlayerRoom() == hovered) inside.Insert(0, "TY");
            if (Goal(hovered) <= 0)
            {
                Set(tipTitle, "NIEZNANE");
                Set(tipLine, $"POZA ZASIĘGIEM  ·  TIER {tier}");
                return;
            }
            Set(tipTitle, Minimap.Title(hovered) + (Minimap.Waypoint(Player) == hovered ? "  ◆" : ""));
            Set(tipLine, inside.Count == 0
                ? (Minimap.Visited(Player, hovered) ? "ODKRYTE  ·  PUSTO" : "NIEODKRYTE")
                : string.Join(", ", inside.Take(3)) + (inside.Count > 3 ? $" +{inside.Count - 3}" : ""));
        }

        private Vector2 PlanCell(Vector2Int c) => Minimap.PlanPoint(drawn, cell, c);

        /// <summary>Rozkłada pulę pod plan strefy (menu i mapka GPS używają tego samego). Wszystko startuje we mgle.</summary>
        private void PlaceLayout(Minimap.Layout layout, float size, List<DisplayElement> links, List<DisplayElement> boxes,
            List<Fog> tiles, List<Fog> joins, Dictionary<RoomIdentifier, Fog> owners)
        {
            tiles.Clear();
            joins.Clear();
            owners.Clear();
            float side = size * .64f, arm = size * .22f;
            int i = 0;
            foreach (var (a, b) in layout.Links)
            {
                if (i >= links.Count) break;
                var start = Minimap.PlanPoint(layout, size, a);
                var end = Minimap.PlanPoint(layout, size, b);
                var link = links[i++];
                if (a.y == b.y) PlacePx(link, Mathf.Min(start.x, end.x), start.y - arm / 2, Mathf.Abs(end.x - start.x), arm);
                else PlacePx(link, start.x - arm / 2, Mathf.Min(start.y, end.y), arm, Mathf.Abs(end.y - start.y));
                joins.Add(new Fog { Box = link, A = layout.Cells[a], B = layout.Cells[b] });
            }
            for (; i < links.Count; i++) Show(links[i], false);
            i = 0;
            foreach (var pair in layout.Cells)
            {
                if (i >= boxes.Count) break;
                var center = Minimap.PlanPoint(layout, size, pair.Key);
                var box = boxes[i++];
                PlacePx(box, center.x - side / 2, center.y - side / 2, side, side);
                var fog = new Fog { Box = box, A = pair.Value };
                tiles.Add(fog);
                owners[pair.Value] = fog; // pokój na kilku polach: wszystkie pola mają tę samą jasność, wystarczy jedno
            }
            for (; i < boxes.Count; i++) Show(boxes[i], false);
        }

        /// <summary>Zasięg widzenia od pokoju gracza w jego strefie; liczony tylko przy zmianie pokoju albo tieru.</summary>
        private void UpdateSight(RoomIdentifier here)
        {
            if (here == sightFrom && tier == sightTier && sight.Count > 0) return;
            sightFrom = here;
            sightTier = tier;
            if (here != null && Minimap.Zones.Contains(here.Zone)) Minimap.Reach(Minimap.Get(here.Zone), here, Minimap.TierReach[tier - 1], sight);
            else sight.Clear();
        }

        /// <summary>Kolory i jasność planu: twój pokój w akcencie, odkryte jaśniej, trasa GPS fioletowa i widoczna przez mgłę.</summary>
        private void ShadePlan(List<Fog> tiles, List<Fog> joins, Dictionary<RoomIdentifier, Fog> owners, RoomIdentifier here)
        {
            foreach (var t in tiles)
            {
                bool mine = t.A == here, lit = Minimap.Visited(Player, t.A), onRoute = routeSet.Contains(t.A);
                t.Goal = onRoute ? Mathf.Max(Goal(t.A), .6f) : Goal(t.A);
                SetFog(t);
                Tone(t.Box, mine ? Tint(.45f) : lit ? FloorLit : Floor);
                Edge(t.Box, mine ? accent : onRoute ? Gps : Clear);
            }
            foreach (var l in joins)
            {
                bool onRoute = l.A == l.B ? routeSet.Contains(l.A) : routePairs.Contains((l.A, l.B)) || routePairs.Contains((l.B, l.A));
                float goal = Mathf.Min(owners.TryGetValue(l.A, out var a) ? a.Goal : 0, owners.TryGetValue(l.B, out var b) ? b.Goal : 0);
                l.Goal = onRoute ? 1 : goal;
                SetFog(l);
                Tone(l.Box, onRoute ? Gps : Minimap.Visited(Player, l.A) && Minimap.Visited(Player, l.B) ? FloorLit : Floor);
            }
        }

        /// <summary>Trasa do znacznika, liczona od nowa tylko przy zmianie pokoju albo znacznika.</summary>
        private void UpdateRoute(RoomIdentifier here)
        {
            var target = Minimap.Waypoint(Player);
            if (here == routeFrom && target == routeTo) return;
            routeFrom = here;
            routeTo = target;
            route.Clear();
            routeSet.Clear();
            routePairs.Clear();
            routeNext = FacilityZone.None;
            if (target == null || !Minimap.Route(here, target, route, out routeNext)) return;
            foreach (var room in route) routeSet.Add(room);
            for (int i = 1; i < route.Count; i++) routePairs.Add((route[i - 1], route[i]));
        }


        private void Scale(DisplayElement e, float s)
        {
            s = Mathf.Round(s * 50) / 50;
            if (Changed((e, "s"), s)) e.Transform.Scale = new UiScale(new Vector3(s, s, 1));
        }

        private void PlacePx(DisplayElement e, float x, float y, float w, float h)
        {
            x = Mathf.Round(x);
            y = Mathf.Round(y);
            w = Mathf.Round(w);
            h = Mathf.Round(h);
            if (Changed((e, "px"), x)) e.Position.Left = x;
            if (Changed((e, "py"), y)) e.Position.Top = y;
            if (Changed((e, "pw"), w)) e.Size.Width = w;
            if (Changed((e, "ph"), h)) e.Size.Height = h;
        }
    }
}
