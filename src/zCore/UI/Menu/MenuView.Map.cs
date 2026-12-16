using System.Collections.Generic;
using System.Linq;
using CustomPlayerEffects;
using DisplayKit.Elements;
using DisplayKit.Enums;
using MapGeneration;
using PlayerRoles;
using UnityEngine;
using UnityEngine.UIElements;
using Player = Exiled.API.Features.Player;
using UiScale = UnityEngine.UIElements.Scale;

namespace zCore.Features
{
    /// <summary>
    /// Zakładka MINIMAPA. Plan strefy rysowany jak rzut budynku (pokoje + korytarze), gracze jako duże znaczniki z plakietką
    /// (nick i rola). Wszystkie elementy powstają raz jako pula i tylko się przestawiają: pozycje co klatkę, reszta 2× na sekundę.
    /// </summary>
    internal sealed partial class MenuView
    {
        // Panel mapy w pikselach ekranu 1920×1080: x 4%, y 13%, 62% × 74%.
        private const float MapLeft = 76.8f, MapTop = 140.4f, MapWidth = 1190.4f, MapHeight = 799.2f, MapHead = 64f, MapFoot = 58f;
        private const int TilePool = 100, LinkPool = 160, LabelPool = 24, PinPool = 16, ListRows = 8, ProgressSegments = 20;
        private static readonly Color Floor = Hex("#172631"), FloorLit = Hex("#28455a"), TagBack = Hex("#060d13", .92f),
            Enemy = Hex("#ff4848"), Ally = Hex("#eef3f6"), LabelBack = Hex("#060d13", .9f), GridLine = Hex("#15232d", .55f);

        private sealed class Pin
        {
            public DisplayElement Box, Halo, Dot, Diamond, Tag, Bar;
            public DisplayText Glyph, Nick, Role;
            public float Width;
        }

        private sealed class Seen
        {
            public Player Player;
            public RoomIdentifier Room;
            public bool Enemy;
        }

        private DisplayElement mapGroup, mapArea, me, mePulse, meTurn, meTag, scan, tip;
        private DisplayText mapZone, allyCount, enemyCount, roomCount, roomBig, roomSub, listNote, progressValue, tipTitle, tipLine,
            meNick, meRole;
        private readonly List<DisplayElement> tilePool = new(), linkPool = new(), progressParts = new();
        private readonly List<(DisplayElement Box, DisplayText Text)> labelPool = new();
        private readonly List<Pin> pins = new();
        private readonly List<(DisplayElement Row, DisplayElement Chip, DisplayText Nick, DisplayText Role)> playerRows = new();
        private readonly List<Btn> zoneButtons = new();
        private readonly List<(DisplayElement Tile, RoomIdentifier Room, bool Important)> drawnTiles = new();
        private readonly List<(DisplayElement Link, RoomIdentifier A, RoomIdentifier B)> drawnLinks = new();
        private readonly List<Seen> seen = new(), pinned = new();
        private readonly List<(Vector2 At, float Radius, float Width, DisplayElement Tag)> marks = new();
        private readonly List<Rect> taken = new();
        private static readonly int[] Slots = { 0, 1, -1, 2, -2, 3, -3 };
        private float meWidth = 250;
        private Minimap.Layout drawn;
        private (float Cell, float X, float Y) fit;
        private FacilityZone shownZone = FacilityZone.LightContainment;
        private bool followZone = true;
        private RoomIdentifier hovered;

        private void BuildMap()
        {
            mapGroup = Abs(content, 0, 0, 100, 100);
            var panel = Fill(Abs(mapGroup, 4, 13, 62, 74), Panel, 1, PanelLine, 6);
            for (int i = 1; i < 16; i++) Fill(Abs(panel, i * 100f / 16, 0, 0, 100), GridLine).Size.Width = 1f;
            for (int i = 1; i < 10; i++) Fill(Abs(panel, 0, i * 10f, 100, 0), GridLine).Size.Height = 1f;
            foreach (var (x, y) in new[] { (0f, 0f), (1f, 0f), (0f, 1f), (1f, 1f) })
            {
                Fill(Px(panel, x * (MapWidth - 34) + 8, y * (MapHeight - 12) + 4 + (y > 0 ? 0 : 4), 26, 3), accent);
                Fill(Px(panel, x * (MapWidth - 19) + 8 + (x > 0 ? 6 : 0), y * (MapHeight - 34) + 8, 3, 26), accent);
            }

            // Nagłówek panelu: strefa po lewej, liczniki po prawej.
            mapZone = Txt(Row(Px(panel, 34, 20, 520, 28)), "", 16, Soft, FontType.RobotoMonoBold, 3);
            var counts = Row(Px(panel, MapWidth - 640, 20, 606, 28), Justify.FlexEnd);
            allyCount = Counter(counts, Ally, Soft);
            enemyCount = Counter(counts, Enemy, Enemy);
            roomCount = Txt(counts, "", 15, Muted, FontType.RobotoMonoBold, 2);
            Fill(Px(panel, 34, MapHead - 6, MapWidth - 68, 1), PanelLine);

            mapArea = Px(panel, 0, 0, MapWidth, MapHeight);
            scan = Px(mapArea, 0, 0, MapWidth, 46);
            Fill(Px(scan, 0, 0, MapWidth, 44), Tint(.035f));
            Fill(Px(scan, 0, 44, MapWidth, 2), Tint(.5f));
            for (int i = 0; i < LinkPool; i++) linkPool.Add(Hidden(Fill(Px(mapArea, 0, 0, 0, 0), Floor)));
            for (int i = 0; i < TilePool; i++) tilePool.Add(Hidden(Fill(Px(mapArea, 0, 0, 0, 0), Floor, 2, Clear, 4)));
            for (int i = 0; i < LabelPool; i++)
            {
                var box = Hidden(Center(Fill(Px(mapArea, 0, 0, 128, 22), LabelBack, 1, Hex("#f2b84b", .35f), 3)));
                labelPool.Add((box, Txt(box, "", 12, Gold, FontType.RobotoMonoBold, 1)));
            }
            for (int i = 0; i < PinPool; i++) pins.Add(BuildPin());

            // Ty: pulsujący pierścień, ostrze w stronę kamery, plakietka w kolorze akcentu.
            me = Px(mapArea, 0, 0, 0, 0);
            mePulse = Fill(Px(me, -34, -34, 68, 68), Clear, 2, accent, 34);
            meTurn = Px(me, -30, -30, 60, 60);
            Turn(Fill(Px(meTurn, 22, -4, 16, 16), accent), 45);
            Fill(Px(meTurn, 27, 6, 6, 10), accent);
            Fill(Px(me, -21, -21, 42, 42), Dark, 4, accent, 21);
            Fill(Px(me, -9, -9, 18, 18), accent, 0, Clear, 9);
            meTag = Tag(me, accent, out meNick, out meRole, out _);
            Show(me, false);

            // Legenda pod mapą.
            var legend = Row(Px(panel, 34, MapHeight - MapFoot + 14, MapWidth - 68, 30));
            Legend(legend, accent, Clear, 8, "TY");
            Legend(legend, Muted, Ally, 8, "SOJUSZNIK");
            Legend(legend, Muted, Enemy, 8, "WRÓG");
            Legend(legend, Floor, Gold, 3, "WAŻNE MIEJSCE");
            Legend(legend, FloorLit, Clear, 3, "ODKRYTE");
            Legend(legend, Floor, Clear, 3, "NIEODKRYTE");
            Fill(Px(panel, 34, MapHeight - MapFoot, MapWidth - 68, 1), PanelLine);

            // Dymek przy kursorze.
            tip = Hidden(Fill(Px(mapGroup, 0, 0, 300, 66), TagBack, 1, accent, 4));
            tip.Flex.Direction = FlexDirection.Column;
            tip.Align.JustifyContent = Justify.Center;
            tip.Spacing.PaddingLeft = 16f;
            tipTitle = Txt(tip, "", 19, White, FontType.RobotoBold);
            tipLine = Txt(tip, "", 13, Muted, FontType.RobotoMonoBold, 1);

            // Prawa kolumna.
            Caption(Abs(mapGroup, 68, 13.2f, 28, 3.2f), 80).Content = "MINIMAPA";
            var card = Fill(Abs(mapGroup, 68, 17.6f, 28, 11.6f), Panel, 1, PanelLine, 6);
            Fill(Abs(card, 0, 0, 34, 0), accent).Size.Height = 3f;
            card.Flex.Direction = FlexDirection.Column;
            card.Align.JustifyContent = Justify.Center;
            card.Spacing.PaddingLeft = 26f;
            Txt(card, "TWÓJ POKÓJ", 14, Muted, FontType.RobotoMonoMedium, 2);
            roomBig = Txt(card, "", 40, White, FontType.RobotoBold);
            roomSub = Txt(card, "", 16, Gold, FontType.RobotoBold, 1);
            for (int i = 0; i < Minimap.Zones.Length; i++)
            {
                var zone = Minimap.Zones[i];
                zoneButtons.Add(Button(mapGroup, 68 + i * 9.47f, 30.6f, 8.87f, 5, Minimap.ZoneName(zone), null, () => ShowZone(zone), 15, Kind.Normal));
            }

            var list = Fill(Abs(mapGroup, 68, 37, 28, 37.6f), Panel, 1, PanelLine, 6);
            list.Spacing.PaddingLeft = 24f;
            list.Spacing.PaddingRight = 24f;
            list.Spacing.PaddingTop = 18f;
            var head = Row(list.AddElement(), Justify.SpaceBetween);
            head.Spacing.PaddingBottom = 10f;
            Txt(head, "GRACZE W STREFIE", 15, Muted, FontType.RobotoMonoBold, 2);
            listNote = Txt(head, "", 14, Muted, FontType.RobotoMonoMedium, 1);
            for (int i = 0; i < ListRows; i++)
            {
                var row = Row(list.AddElement());
                row.Spacing.PaddingTop = 9f;
                row.Spacing.PaddingBottom = 9f;
                row.Border.TopWidth = 1f;
                row.Border.TopColor = Line;
                var chip = Swatch(row, accent, Ally, 7, 14);
                chip.Spacing.MarginRight = 14f;
                var nick = Txt(row, "", 19, White, FontType.RobotoMedium);
                nick.Flex.Grow = 1f;
                playerRows.Add((row, chip, nick, Txt(row, "", 14, Muted, FontType.RobotoMonoBold, 1)));
                Show(row, false);
            }

            var progress = Fill(Abs(mapGroup, 68, 76.2f, 28, 10.8f), Panel, 1, PanelLine, 6);
            progress.Flex.Direction = FlexDirection.Column;
            progress.Align.JustifyContent = Justify.Center;
            progress.Spacing.PaddingLeft = 24f;
            progress.Spacing.PaddingRight = 24f;
            var top = Row(progress.AddElement(), Justify.SpaceBetween);
            Txt(top, "ODKRYTE POMIESZCZENIA", 14, Muted, FontType.RobotoMonoMedium, 2);
            progressValue = Txt(top, "", 26, accent, FontType.RobotoBold);
            var strip = Row(progress.AddElement());
            strip.Size.Height = 8f;
            strip.Spacing.MarginTop = 14f;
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
            var e = Fill(row.AddElement(), color, ring.a > 0 ? 3 : 0, ring, radius);
            e.Size.Width = size;
            e.Size.Height = size;
            return e;
        }

        private static DisplayText Counter(DisplayElement row, Color ring, Color ink)
        {
            Swatch(row, Muted, ring, 7, 14);
            var t = Txt(row, "", 15, ink, FontType.RobotoMonoBold, 2);
            t.Spacing.MarginLeft = 10f;
            t.Spacing.MarginRight = 30f;
            return t;
        }

        private static void Legend(DisplayElement row, Color color, Color ring, float radius, string text)
        {
            Swatch(row, color, ring, radius, 16).Spacing.MarginRight = 10f;
            Txt(row, text, 13, Muted, FontType.RobotoMonoBold, 1.5f).Spacing.MarginRight = 34f;
        }

        /// <summary>Plakietka obok znacznika: pasek w kolorze roli, nick, rola.</summary>
        private static DisplayElement Tag(DisplayElement parent, Color color, out DisplayText nick, out DisplayText role, out DisplayElement bar)
        {
            var tag = Row(Fill(Px(parent, 0, 0, 250, 50), TagBack, 1, new Color(color.r, color.g, color.b, .6f), 4));
            bar = Fill(tag.AddElement(), color);
            bar.Size.Width = 4f;
            bar.Size.Height = 48f;
            bar.Spacing.MarginRight = 12f;
            var column = tag.AddElement();
            column.Flex.Direction = FlexDirection.Column;
            nick = Txt(column, "", 18, White, FontType.RobotoBold);
            role = Txt(column, "", 12, color, FontType.RobotoMonoBold, 1.5f);
            return tag;
        }

        private Pin BuildPin()
        {
            var p = new Pin { Box = Hidden(Px(mapArea, 0, 0, 0, 0)) };
            p.Halo = Fill(Px(p.Box, -27, -27, 54, 54), Clear, 0, Clear, 27);
            p.Diamond = Turn(Fill(Px(p.Box, -16, -16, 32, 32), Muted, 3, Ally, 4), 45);
            p.Dot = Fill(Px(p.Box, -17, -17, 34, 34), Muted, 3, Ally, 17);
            p.Glyph = Txt(Center(Px(p.Box, -22, -12, 44, 24)), "", 13, Dark, FontType.RobotoMonoBold);
            p.Tag = Tag(p.Box, Muted, out p.Nick, out p.Role, out p.Bar);
            return p;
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
            shownZone = zone;
            followZone = zone == PlayerZone();
            Paint();
            RefreshMap();
        }

        private RoomIdentifier PlayerRoom() => Player.IsAlive ? Player.CurrentRoom?.Identifier : null;

        private FacilityZone PlayerZone() => PlayerRoom()?.Zone ?? FacilityZone.None;

        private static Color Alpha(Color c, float a) => new(c.r, c.g, c.b, a);

        private static string Short(string nick) => nick.Length > 16 ? nick.Substring(0, 15) + "…" : nick;

        /// <summary>Kogo widać: sojuszników zawsze, wrogów gdy pozwala konfiguracja, widz widzi wszystkich. Bez SCP-079 i niewidzialnych.</summary>
        private void CollectSeen()
        {
            seen.Clear();
            bool spectator = !Player.IsAlive;
            foreach (var p in Player.List)
            {
                if (p == Player || !p.IsAlive || p.IsNPC || p.Role.Type is RoleTypeId.Scp079 or RoleTypeId.Overwatch || p.IsEffectActive<Invisible>()) continue;
                var room = p.CurrentRoom?.Identifier;
                if (room == null) continue;
                bool enemy = !spectator && p.Role.Side != Player.Role.Side;
                if (enemy && !plugin.Config.MinimapShowEnemies) continue;
                seen.Add(new Seen { Player = p, Room = room, Enemy = enemy });
            }
        }

        /// <summary>Dwa razy na sekundę: strefa, kolory planu, kto jest widoczny, prawa kolumna.</summary>
        private void RefreshMap()
        {
            var here = PlayerRoom();
            var zone = here?.Zone ?? FacilityZone.None;
            if (followZone && Minimap.Zones.Contains(zone) && zone != shownZone)
            {
                shownZone = zone;
                Paint();
            }
            var layout = Minimap.Get(shownZone);
            if (layout != drawn || drawnTiles.Count == 0) Draw(layout);

            foreach (var (tile, room, important) in drawnTiles)
            {
                bool mine = room == here, lit = Minimap.Visited(Player, room);
                Tone(tile, mine ? Tint(.38f) : lit ? FloorLit : Floor);
                Edge(tile, mine ? accent : important ? Gold : Clear);
            }
            foreach (var (link, a, b) in drawnLinks)
                Tone(link, Minimap.Visited(Player, a) && Minimap.Visited(Player, b) ? FloorLit : Floor);

            CollectSeen();
            var inZone = seen.Where(s => s.Room.Zone == shownZone).OrderBy(s => s.Enemy).ThenBy(s => s.Player.Nickname).ToList();
            int allies = inZone.Count(s => !s.Enemy), enemies = inZone.Count - allies;

            // Znaczniki: wygląd tylko przy zmianie (każdy setter pamięta wartość), pozycje w MapFrame.
            for (int i = 0; i < pins.Count; i++)
            {
                var pin = pins[i];
                bool used = i < inZone.Count;
                Show(pin.Box, used);
                if (!used) continue;
                var s = inZone[i];
                var role = s.Player.Role.Type;
                var color = s.Player.Role.Color;
                bool scp = s.Player.Role.Side == Exiled.API.Enums.Side.Scp;
                Show(pin.Dot, !scp);
                Show(pin.Diamond, scp);
                var shape = scp ? pin.Diamond : pin.Dot;
                Tone(shape, color);
                Edge(shape, s.Enemy ? Enemy : Ally);
                Tone(pin.Halo, Alpha(color, s.Enemy ? .22f : .14f));
                Set(pin.Glyph, Minimap.RoleGlyph(role));
                Set(pin.Nick, Short(s.Player.Nickname));
                Set(pin.Role, (s.Enemy ? "WRÓG  ·  " : "") + Minimap.RoleName(role));
                pin.Width = TagWidth(Short(s.Player.Nickname), (s.Enemy ? "WRÓG  ·  " : "") + Minimap.RoleName(role));
                if (Changed((pin.Tag, "tw"), pin.Width)) pin.Tag.Size.Width = pin.Width;
                Ink(pin.Role, s.Enemy ? Enemy : color);
                Tone(pin.Bar, color);
                Edge(pin.Tag, s.Enemy ? Alpha(Enemy, .7f) : Alpha(color, .5f));
            }
            pinned.Clear();
            pinned.AddRange(inZone.Take(pins.Count));

            for (int i = 0; i < playerRows.Count; i++)
            {
                var (row, chip, nick, role) = playerRows[i];
                bool used = i < inZone.Count || (i == 0 && inZone.Count == 0);
                Show(row, used);
                if (!used) continue;
                Show(chip, inZone.Count > 0);
                if (inZone.Count == 0)
                {
                    Set(nick, "Nikogo nie widać w tej strefie");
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
            Set(allyCount, $"{allies} SOJUSZN.");
            Set(enemyCount, plugin.Config.MinimapShowEnemies || !Player.IsAlive ? $"{enemies} WROGÓW" : "WROGOWIE UKRYCI");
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
                int count = seen.Count(s => s.Room.Zone == z) + (zone == z ? 1 : 0);
                Set(zoneButtons[i].Label, count > 0 ? $"{Minimap.ZoneName(z)}  {count}" : Minimap.ZoneName(z));
            }
            if (hovered != null) UpdateTip();
        }

        /// <summary>Przestawia pulę pod nową strefę. Wywoływane tylko przy zmianie strefy (albo gdy mapa była jeszcze pusta).</summary>
        private void Draw(Minimap.Layout layout)
        {
            drawn = layout;
            drawnTiles.Clear();
            drawnLinks.Clear();
            var area = Minimap.Fit(layout.Columns, layout.Rows, MapWidth, MapHeight - MapHead - MapFoot, 50, 78);
            fit = (area.Cell, area.X, area.Y + MapHead);
            float room = fit.Cell * .56f, big = fit.Cell * .8f, arm = fit.Cell * .34f;

            int i = 0;
            foreach (var (a, b) in layout.Links)
            {
                if (i >= linkPool.Count) break;
                var start = Cell(a);
                var end = Cell(b);
                var link = linkPool[i++];
                Show(link, true);
                if (a.y == b.y) PlacePx(link, Mathf.Min(start.x, end.x), start.y - arm / 2, Mathf.Abs(end.x - start.x), arm);
                else PlacePx(link, start.x - arm / 2, Mathf.Min(start.y, end.y), arm, Mathf.Abs(end.y - start.y));
                drawnLinks.Add((link, layout.Cells[a], layout.Cells[b]));
            }
            for (; i < linkPool.Count; i++) Show(linkPool[i], false);

            i = 0;
            foreach (var pair in layout.Cells)
            {
                if (i >= tilePool.Count) break;
                var center = Cell(pair.Key);
                bool important = Minimap.Label(pair.Value.Name) != null;
                float size = important ? big : room;
                var box = tilePool[i++];
                Show(box, true);
                PlacePx(box, center.x - size / 2, center.y - size / 2, size, size);
                drawnTiles.Add((box, pair.Value, important));
            }
            for (; i < tilePool.Count; i++) Show(tilePool[i], false);

            i = 0;
            foreach (var pair in layout.Anchors)
            {
                string label = Minimap.Label(pair.Key.Name);
                if (label == null || i >= labelPool.Count) continue;
                var center = Cell(pair.Value);
                var (box, text) = labelPool[i++];
                float width = 16 + label.Length * 8.4f;
                Show(box, true);
                PlacePx(box, 0, 0, width, 22);
                Shift(box, center.x - width / 2, center.y + big / 2 + 4);
                Set(text, label);
            }
            for (; i < labelPool.Count; i++) Show(labelPool[i].Box, false);
        }

        /// <summary>Co klatkę: ty, gracze, puls i skan. Zmiana poniżej piksela, 2° albo 0,05 skali nic nie wysyła.</summary>
        private void MapFrame()
        {
            if (drawn == null) return;
            float time = Time.time;
            Shift(scan, 0, MapHead + time * .28f % 1f * (MapHeight - MapHead - MapFoot - 46));
            float pulse = time * .7f % 1f;
            Scale(mePulse, .6f + pulse);
            Display(mePulse, 1 - pulse);

            bool visible = PlayerZone() == shownZone && Player.CameraTransform != null;
            Show(me, visible);
            if (visible)
            {
                var point = ToMap(Player.Position);
                Shift(me, point.x, point.y);
                var f = Player.CameraTransform.forward;
                float yaw = Mathf.Round(Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg / 2) * 2;
                if (Changed((meTurn, "yaw"), yaw)) Turn(meTurn, yaw);
                string nick = "TY  ·  " + Short(Player.Nickname), role = Minimap.RoleName(Player.Role.Type);
                Set(meNick, nick);
                Set(meRole, role);
                Ink(meRole, accent);
                meWidth = TagWidth(nick, role);
                if (Changed((meTag, "tw"), meWidth)) meTag.Size.Width = meWidth;
            }

            marks.Clear();
            if (visible) marks.Add((ToMap(Player.Position), 28, meWidth, meTag));
            for (int i = 0; i < pinned.Count; i++)
            {
                var p = pinned[i].Player;
                if (!p.IsConnected || !p.IsAlive) continue;
                var point = ToMap(p.Position);
                Shift(pins[i].Box, point.x, point.y);
                marks.Add((point, 22, pins[i].Width, pins[i].Tag));
            }
            PlaceTags();
        }

        /// <summary>Plakietki po kolei: pierwsze miejsce (prawo/lewo, wyżej/niżej), które nie zasłania znacznika ani innej plakietki.</summary>
        private void PlaceTags()
        {
            taken.Clear();
            foreach (var m in marks) taken.Add(new Rect(m.At.x - m.Radius, m.At.y - m.Radius, m.Radius * 2, m.Radius * 2));
            foreach (var m in marks)
            {
                Rect best = default;
                bool found = false, first = true;
                foreach (int k in Slots)
                {
                    foreach (int side in new[] { 1, -1 })
                    {
                        var rect = new Rect(side > 0 ? m.At.x + m.Radius + 6 : m.At.x - m.Radius - 6 - m.Width, m.At.y - 25 + k * 54, m.Width, 50);
                        if (first) { best = rect; first = false; }
                        if (taken.Any(t => rect.x < t.xMax + 4 && t.x < rect.xMax + 4 && rect.y < t.yMax + 4 && t.y < rect.yMax + 4)) continue;
                        best = rect;
                        found = true;
                        break;
                    }
                    if (found) break;
                }
                taken.Add(best);
                Shift(m.Tag, best.x - m.At.x, best.y - m.At.y);
            }
        }

        private static float TagWidth(string nick, string role) => Mathf.Round(34 + Mathf.Max(nick.Length * 10.5f, role.Length * 8.7f) + 14);

        /// <summary>Kursor nad mapą: dymek z nazwą pokoju i tym, kto w nim jest.</summary>
        private void MapHover(float x, float y)
        {
            RoomIdentifier room = null;
            if (drawn != null && fit.Cell > 0)
            {
                var cell = new Vector2Int(Mathf.FloorToInt((x - MapLeft - fit.X) / fit.Cell) + drawn.MinX,
                    drawn.MaxZ - Mathf.FloorToInt((y - MapTop - fit.Y) / fit.Cell));
                drawn.Cells.TryGetValue(cell, out room);
            }
            if (room != null) Shift(tip, Mathf.Min(x + 24, 1900 - 300), y + 20);
            if (room == hovered) return;
            hovered = room;
            Show(tip, room != null);
            if (room != null) UpdateTip();
        }

        private void UpdateTip()
        {
            var inside = seen.Where(s => s.Room == hovered).Select(s => Short(s.Player.Nickname)).ToList();
            if (PlayerRoom() == hovered) inside.Insert(0, "TY");
            Set(tipTitle, Minimap.Title(hovered));
            Set(tipLine, inside.Count == 0
                ? (Minimap.Visited(Player, hovered) ? "ODKRYTE  ·  PUSTO" : "NIEODKRYTE")
                : string.Join(", ", inside.Take(3)) + (inside.Count > 3 ? $" +{inside.Count - 3}" : ""));
        }

        private Vector2 Cell(Vector2Int c) =>
            new(fit.X + (c.x - drawn.MinX + .5f) * fit.Cell, fit.Y + (drawn.MaxZ - c.y + .5f) * fit.Cell);

        private Vector2 ToMap(Vector3 world) =>
            new(fit.X + (world.x / RoomIdentifier.GridScale.x - drawn.MinX + .5f) * fit.Cell,
                fit.Y + (drawn.MaxZ - world.z / RoomIdentifier.GridScale.z + .5f) * fit.Cell);

        private void Scale(DisplayElement e, float s)
        {
            s = Mathf.Round(s * 20) / 20;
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
