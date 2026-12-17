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
    /// Zakładka MINIMAPA w stylu GTA: plan strefy wycentrowany na graczu i obracany z kamerą (kierunek patrzenia zawsze w górę),
    /// małe znaczniki graczy z krótką plakietką. Obrót robi jeden element (cały plan), znaczniki i podpisy leżą nad nim prosto
    /// i są przeliczane tą samą macierzą. Ruch jest wygładzany co klatkę, a każda wartość wysyła się tylko przy zmianie.
    /// Tier gracza (<see cref="Minimap.Tier(Plugin, Player)"/>) decyduje, ile pokoi widać przez mgłę i kogo/co widać na planie.
    /// </summary>
    internal sealed partial class MenuView
    {
        // Okno mapy w pikselach ekranu 1920×1080: x 4%, y 13%, 62% × 74%. Gracz stoi trochę poniżej środka, jak w GTA.
        private const float MapLeft = 76.8f, MapTop = 140.4f, MapWidth = 1190.4f, MapHeight = 799.2f, MapHead = 58f, MapFoot = 52f;
        private const float FollowCell = 116f, Smooth = 12f;
        private const int TilePool = 100, LinkPool = 160, LabelPool = 24, PinPool = 16, ItemPool = 40, ListRows = 10, ProgressSegments = 20;
        // Mgła: pokój w zasięgu 1, zapamiętany przygaszony, reszta znika. Krok .04 = najwyżej 25 wysyłek na pełne przejście.
        private const float Memory = .3f, FogSpeed = 7f, FogStep = 25f;
        private static readonly Color Ground = Hex("#081016"), Floor = Hex("#1c2c37"), FloorLit = Hex("#35576d"), TagBack = Hex("#050b10", .9f),
            Enemy = Hex("#ff4848"), Ally = Hex("#f4f7f9"), Strip = Hex("#050b10", .82f);

        private sealed class Pin
        {
            public DisplayElement Box, Dot, Diamond, Tag, Bar;
            public DisplayText Nick, Role;
            public float Width;
            public Vector2 Shown;
            public bool Placed;
        }

        private sealed class Seen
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
            public bool Tile;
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
        private readonly List<(Pickup Item, bool Valuable, Vector3 Position)> items = new();
        private int tier = 1;
        private static readonly Color Gps = Hex("#b57bff");
        private readonly List<RoomIdentifier> route = new();
        private readonly HashSet<RoomIdentifier> routeSet = new();
        private readonly HashSet<(RoomIdentifier, RoomIdentifier)> routePairs = new();
        private RoomIdentifier routeFrom, routeTo;
        private FacilityZone routeNext;
        private RoomIdentifier sightFrom;
        private int sightTier;
        private readonly List<Seen> seen = new(), pinned = new();
        private readonly List<Rect> taken = new();
        private static readonly int[] Slots = { 0, 1, -1, 2, -2 };
        private Minimap.Layout drawn;
        private float cell, yaw, drawnAt = -1;
        private Vector2 mapFocus;
        private bool follow, snap = true;
        private FacilityZone shownZone = FacilityZone.LightContainment;
        private bool followZone = true;
        private RoomIdentifier hovered;

        private static readonly Vector2 Middle = new(MapWidth / 2, MapHead + (MapHeight - MapHead - MapFoot) * .56f);
        private static readonly Vector2 Overview = new(MapWidth / 2, MapHead + (MapHeight - MapHead - MapFoot) / 2);

        private void BuildMap()
        {
            mapGroup = NewLayer(504);
            viewport = Fill(Abs(mapGroup, 4, 13, 62, 74), Ground, 1, PanelLine, 8);
            viewport.Display.Overflow = Overflow.Hidden;

            // Plan: world stoi w punkcie gracza i się obraca, plan w środku przesuwa się o pozycję gracza.
            world = Px(viewport, Middle.x, Middle.y, 0, 0);
            plan = Px(world, 0, 0, 0, 0);
            for (int i = 0; i < LinkPool; i++) linkPool.Add(Hidden(Fill(Px(plan, 0, 0, 0, 0), Floor)));
            for (int i = 0; i < TilePool; i++) tilePool.Add(Hidden(Fill(Px(plan, 0, 0, 0, 0), Floor, 2, Clear, 5)));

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

            me = Px(overlay, Middle.x, Middle.y, 0, 0);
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
            if (room != null && plugin.Staff.On("gps", Player) && drawn != null) EnsureGps();
        }
        public void ToggleMarker()
        {
            if (!constructed || screen != Map || hovered == null || !Player.IsAlive || !plugin.Staff.On("gps", Player)) return;
            if (Minimap.Waypoint(Player) == hovered) Minimap.SetWaypoint(Player, null);
            else
            {
                if (Goal(hovered) <= 0) return; // pokoju we mgle nie da się oznaczyć
                Minimap.SetWaypoint(Player, hovered);
                EnsureGps();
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
        private void CollectItems()
        {
            items.Clear();
            if (!Opt(OptItems)) return;
            bool onlyValuable = Opt(OptValuable);
            var valuable = plugin.Config.MinimapValuableItems;
            foreach (var pickup in Pickup.List)
            {
                if (pickup == null || !pickup.IsSpawned) continue;
                var position = pickup.Position;
                if (!position.TryGetRoom(out var room) || room.Zone != shownZone || (tier < 5 && !sight.Contains(room))) continue;
                bool rare = valuable.Contains(pickup.Type);
                if (onlyValuable && !rare) continue;
                items.Add((pickup, rare, position));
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
            float wanted = follow ? FollowCell : Minimap.Fit(layout.Columns, layout.Rows, MapWidth, MapHeight - MapHead - MapFoot, 50, 80).Cell;
            if (layout != drawn || wanted != drawnAt || drawnTiles.Count == 0) Draw(layout, wanted);

            UpdateSight(here);
            UpdateRoute(here);
            ShadePlan(drawnTiles, drawnLinks, tileOf, here);

            bool blind = !drawnTiles.Any(t => t.Goal > 0);
            if (Changed((fogNote, "on"), blind ? 1 : 0) && blind) Animate(fogNote, clock, .4f, k => Display(fogNote, k), true);
            Show(fogNote, blind);

            CollectSeen();
            CollectItems();
            var inZone = seen.Where(s => s.Room.Zone == shownZone).OrderBy(s => s.Enemy).ThenBy(s => s.Player.Nickname).ToList();
            int allies = inZone.Count(s => !s.Enemy), enemies = inZone.Count - allies;

            // Znaczniki: wygląd tylko przy zmianie (każdy setter pamięta wartość), pozycje w MapFrame.
            for (int i = 0; i < pins.Count; i++)
            {
                var pin = pins[i];
                bool used = i < inZone.Count;
                if (!used || pinned.Count <= i || pinned[i].Player != inZone[i].Player)
                {
                    pin.Placed = false;
                    var box = pin.Box;
                    if (used) Animate(box, clock, .2f, k => Display(box, k), true);
                }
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
            pinned.AddRange(inZone.Take(pins.Count));

            for (int i = 0; i < blips.Count; i++)
            {
                var blip = blips[i];
                bool used = i < items.Count;
                Show(blip.Box, used);
                if (!used) { blip.Item = null; continue; }
                var (item, rare, position) = items[i];
                blip.At = ToPlan(position);
                if (blip.Item != item)
                {
                    blip.Item = item;
                    var box = blip.Box;
                    Animate(box, clock, .25f, k => Display(box, k), true);
                }
                Tone(blip.Dot, Minimap.ItemColor(item.Category));
                Edge(blip.Dot, rare ? Gold : Dark);
                Show(blip.Pill, rare && Opt(OptNicks));
                if (!rare) continue;
                string name = Minimap.ItemName(item.Type);
                Set(blip.Name, name);
                float width = Mathf.Round(14 + name.Length * 6.4f);
                if (Changed((blip.Pill, "w"), width)) blip.Pill.Size.Width = width;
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
            if (hovered != null) UpdateTip();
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
            snap = true;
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
                drawnLabels.Add((box, PlanCell(pair.Value), cell * .25f + 6, tileOf.TryGetValue(pair.Key, out var owner) ? owner : null));
            }
            for (; i < labelPool.Count; i++) Show(labelPool[i].Box, false);

            // Nowy plan wyłania się z mgły: wszystko startuje od zera i dojeżdża do swojej jasności w MapFrame.
            foreach (var f in drawnTiles) f.Shown = 0;
            foreach (var f in drawnLinks) f.Shown = 0;
            Animate(world, clock, .3f, k => Scale(world, .94f + .06f * k), true);
        }

        /// <summary>
        /// Co klatkę: kąt i środek planu dojeżdżają do celu wykładniczo (bez szarpania przy szybkim obrocie), znaczniki tak samo.
        /// Kąt jest zaokrąglany do 1°, pozycje do piksela, więc stojący gracz nic nie wysyła.
        /// </summary>
        private void MapFrame()
        {
            if (drawn == null) return;
            float dt = Mathf.Min(Time.deltaTime, .1f), k = snap ? 1 : 1 - Mathf.Exp(-Smooth * dt);
            bool camera = follow && Player.CameraTransform != null;
            float fog = 1 - Mathf.Exp(-FogSpeed * dt);
            foreach (var f in drawnTiles) FadeFog(f, fog);
            foreach (var f in drawnLinks) FadeFog(f, fog);
            Vector2 center = follow ? Middle : Overview;
            Vector2 target = camera ? ToPlan(Player.Position) : new Vector2(drawn.Columns * cell / 2, drawn.Rows * cell / 2);
            float wantedYaw = 0;
            // W menu kamera jest zablokowana w przypadkowym kierunku, więc plan zawsze ma północ u góry; obracanie zostaje dla GPS.
            if (camera && Opt(OptRotate) && hidden)
            {
                var f = Player.CameraTransform.forward;
                wantedYaw = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
            }
            mapFocus = Vector2.Lerp(mapFocus, target, k);
            yaw = Mathf.LerpAngle(yaw, wantedYaw, k);
            snap = false;

            float shown = Mathf.Round(yaw);
            if (Changed((world, "yaw"), shown)) Turn(world, -shown);
            Shift(world, center.x - Middle.x, center.y - Middle.y);
            Shift(plan, -mapFocus.x, -mapFocus.y);

            Show(me, camera);
            if (camera)
            {
                float pulse = Time.time * .8f % 1f;
                Scale(mePulse, .7f + pulse * .8f);
                Display(mePulse, 1 - pulse);
            }

            var spot = NorthEdge(center, Screen(mapFocus + new Vector2(0, -1), center, shown) - center);
            Shift(north, spot.x, spot.y);

            foreach (var (box, at, below, room) in drawnLabels)
            {
                float alpha = room == null ? 1 : Quantize(room.Shown);
                Show(box, alpha > 0);
                if (alpha <= 0) continue;
                Display(box, alpha);
                var s = Screen(at, center, shown);
                Shift(box, s.x, s.y + below);
            }

            var marked = Minimap.Waypoint(Player);
            if (marked != null && drawn.Anchors.TryGetValue(marked, out var anchor))
            {
                var s = Screen(PlanCell(anchor), center, shown);
                var edge = new Vector2(Mathf.Clamp(s.x, 26, MapWidth - 26), Mathf.Clamp(s.y, MapHead + 26, MapHeight - MapFoot - 50));
                Shift(wp, edge.x, edge.y);
                float pulse = Time.time * .9f % 1f;
                Scale(wpPulse, .6f + pulse * .9f);
                Display(wpPulse, 1 - pulse);
            }

            foreach (var blip in blips)
            {
                if (blip.Item == null) continue;
                var s = Screen(blip.At, center, shown);
                Shift(blip.Box, s.x, s.y);
            }

            taken.Clear();
            if (camera) taken.Add(new Rect(center.x - 18, center.y - 18, 36, 36));
            for (int i = 0; i < pinned.Count; i++)
            {
                var p = pinned[i].Player;
                if (!p.IsConnected || !p.IsAlive) continue;
                var s = Screen(ToPlan(p.Position), center, shown);
                var pin = pins[i];
                pin.Shown = pin.Placed ? Vector2.Lerp(pin.Shown, s, k) : s;
                pin.Placed = true;
                Shift(pin.Box, pin.Shown.x, pin.Shown.y);
                taken.Add(new Rect(pin.Shown.x - 10, pin.Shown.y - 10, 20, 20));
            }
            for (int i = 0; i < pinned.Count; i++)
            {
                var pin = pins[i];
                if (!pin.Placed) continue;
                var rect = FreeSpot(pin.Shown, pin.Width);
                taken.Add(rect);
                Shift(pin.Tag, rect.x - pin.Shown.x, rect.y - pin.Shown.y);
            }
        }

        private static float Quantize(float v) => Mathf.Round(v * FogStep) / FogStep;

        /// <summary>Jasność dojeżdża do celu; kafelek przy tym rośnie z .8 do 1, więc pokój "wyłania się" z mgły. Wysyła tylko co krok .04.</summary>
        private void FadeFog(Fog f, float k)
        {
            f.Shown = Mathf.Abs(f.Goal - f.Shown) < .01f ? f.Goal : Mathf.Lerp(f.Shown, f.Goal, k);
            float q = Quantize(f.Shown);
            Show(f.Box, q > 0);
            if (q <= 0) return;
            Display(f.Box, q);
            if (f.Tile) Scale(f.Box, .8f + .2f * q);
        }

        /// <summary>Pierwsze wolne miejsce na plakietkę (prawo/lewo, wyżej/niżej), żeby nie zasłaniała znacznika ani innej plakietki.</summary>
        private Rect FreeSpot(Vector2 at, float width)
        {
            Rect first = default;
            bool any = false;
            foreach (int k in Slots)
                foreach (int side in new[] { 1, -1 })
                {
                    var rect = new Rect(side > 0 ? at.x + 14 : at.x - 14 - width, at.y - 16 + k * 36, width, 32);
                    if (!any) { first = rect; any = true; }
                    bool inside = rect.x >= 10 && rect.xMax <= MapWidth - 10 && rect.y >= MapHead + 4 && rect.yMax <= MapHeight - MapFoot - 4;
                    if (inside && !taken.Any(t => rect.x < t.xMax + 3 && t.x < rect.xMax + 3 && rect.y < t.yMax + 3 && t.y < rect.yMax + 3)) return rect;
                }
            return first;
        }

        /// <summary>Znaczek N na krawędzi okna, w stronę północy.</summary>
        private static Vector2 NorthEdge(Vector2 center, Vector2 dir)
        {
            dir.Normalize();
            float tx = dir.x > 0 ? (MapWidth - 30 - center.x) / dir.x : dir.x < 0 ? (30 - center.x) / dir.x : float.MaxValue;
            float ty = dir.y > 0 ? (MapHeight - MapFoot - 24 - center.y) / dir.y : dir.y < 0 ? (MapHead + 24 - center.y) / dir.y : float.MaxValue;
            return center + dir * Mathf.Min(tx, ty);
        }

        /// <summary>Punkt planu na ekranie okna: obrót o -yaw wokół gracza (zgodnie z obrotem elementu world).</summary>
        private Vector2 Screen(Vector2 point, Vector2 center, float degrees)
        {
            var d = point - mapFocus;
            float a = -degrees * Mathf.Deg2Rad, cos = Mathf.Cos(a), sin = Mathf.Sin(a);
            return center + new Vector2(d.x * cos - d.y * sin, d.x * sin + d.y * cos);
        }

        /// <summary>Kursor nad mapą: dymek z nazwą pokoju i tym, kto w nim jest.</summary>
        private void MapHover(float x, float y)
        {
            RoomIdentifier room = null;
            if (drawn != null && cell > 0 && x > MapLeft && x < MapLeft + MapWidth && y > MapTop + MapHead && y < MapTop + MapHeight - MapFoot)
            {
                var center = follow ? Middle : Overview;
                var d = new Vector2(x - MapLeft, y - MapTop) - center;
                float a = Mathf.Round(yaw) * Mathf.Deg2Rad, cos = Mathf.Cos(a), sin = Mathf.Sin(a);
                var q = mapFocus + new Vector2(d.x * cos - d.y * sin, d.x * sin + d.y * cos);
                var c = new Vector2Int(Mathf.FloorToInt(q.x / cell) + drawn.MinX, drawn.MaxZ - Mathf.FloorToInt(q.y / cell));
                drawn.Cells.TryGetValue(c, out room);
            }
            if (room != null) Shift(tip, Mathf.Min(x + 22, 1900 - 250), y + 18);
            if (room == hovered) return;
            hovered = room;
            Show(tip, room != null);
            if (room == null) return;
            UpdateTip();
            Animate(tip, clock, .14f, k => Display(tip, k));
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
            float side = size * .5f, arm = size * .3f;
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
                var fog = new Fog { Box = box, A = pair.Value, Tile = true };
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
                Tone(t.Box, mine ? Tint(.45f) : lit ? FloorLit : Floor);
                Edge(t.Box, mine ? accent : onRoute ? Gps : Clear);
            }
            foreach (var l in joins)
            {
                bool onRoute = l.A == l.B ? routeSet.Contains(l.A) : routePairs.Contains((l.A, l.B)) || routePairs.Contains((l.B, l.A));
                float goal = Mathf.Min(owners.TryGetValue(l.A, out var a) ? a.Goal : 0, owners.TryGetValue(l.B, out var b) ? b.Goal : 0);
                l.Goal = onRoute ? 1 : goal;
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

        private Vector2 ToPlan(Vector3 world) => Minimap.PlanPoint(drawn, cell, world);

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
