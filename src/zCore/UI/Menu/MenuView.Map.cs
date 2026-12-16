using System.Collections.Generic;
using System.Linq;
using DisplayKit.Elements;
using DisplayKit.Enums;
using MapGeneration;
using UnityEngine;
using UnityEngine.UIElements;
using Player = Exiled.API.Features.Player;

namespace zCore.Features
{
    /// <summary>
    /// Zakładka MINIMAPA. Elementy (pola, przejścia, podpisy, kropki drużyny) powstają raz jako pula; przy zmianie strefy
    /// tylko się przestawiają. Znacznik gracza jedzie transformacją co klatkę, kolory pól zmieniają się dwa razy na sekundę.
    /// </summary>
    internal sealed partial class MenuView
    {
        // Panel mapy w pikselach ekranu 1920×1080: x 4%, y 13%, 62% × 74%.
        private const float MapLeft = 76.8f, MapTop = 140.4f, MapWidth = 1190.4f, MapHeight = 799.2f;
        private const int TilePool = 100, LinkPool = 160, LabelPool = 24, DotPool = 24;
        private static readonly string[] ZoneButtons = { "LIGHT", "HEAVY", "ENTRANCE" };
        private static readonly Color Unvisited = Hex("#1a2a35"), Visited = Hex("#2f4b5d"), LinkDim = Hex("#1d2d39"),
            LinkLit = Hex("#33536a"), Mate = Hex("#8ec9ff");

        private DisplayElement mapGroup, mapArea, marker;
        private readonly List<DisplayElement> tilePool = new(), linkPool = new(), dotPool = new();
        private readonly List<(DisplayElement Box, DisplayText Text)> labelPool = new();
        private readonly List<Btn> zoneButtons = new();
        private readonly List<(DisplayElement Tile, RoomIdentifier Room)> drawnTiles = new();
        private readonly List<(DisplayElement Link, RoomIdentifier A, RoomIdentifier B)> drawnLinks = new();
        private DisplayText mapZone, mapBig, mapSub;
        private Rows mapInfo;
        private Minimap.Layout drawn;
        private (float Cell, float X, float Y) fit;
        private FacilityZone shownZone = FacilityZone.LightContainment;
        private bool followZone = true;
        private RoomIdentifier hovered;

        private void BuildMap()
        {
            mapGroup = Abs(content, 0, 0, 100, 100);
            var panel = Fill(Abs(mapGroup, 4, 13, 62, 74), Panel, 1, PanelLine, 6);
            // Siatka „planu” w tle.
            for (int i = 1; i < 12; i++) Fill(Abs(panel, i * 100f / 12, 0, 0, 100), Line).Size.Width = 1f;
            for (int i = 1; i < 8; i++) Fill(Abs(panel, 0, i * 12.5f, 100, 0), Line).Size.Height = 1f;
            foreach (var (x, y) in new[] { (0f, 0f), (1f, 0f), (0f, 1f), (1f, 1f) })
            {
                Fill(Px(panel, x * (MapWidth - 34) + 8, y * (MapHeight - 12) + 4 + (y > 0 ? 0 : 4), 26, 3), accent);
                Fill(Px(panel, x * (MapWidth - 19) + 8 + (x > 0 ? 6 : 0), y * (MapHeight - 34) + 8, 3, 26), accent);
            }
            mapZone = Txt(Px(panel, 30, 22, 700, 26), "", 15, Muted, FontType.RobotoMonoBold, 3);
            Txt(Row(Px(panel, MapWidth - 230, 22, 200, 26), Justify.FlexEnd), "N ↑", 15, Muted, FontType.RobotoMonoBold, 3);

            mapArea = Px(panel, 0, 0, MapWidth, MapHeight);
            for (int i = 0; i < LinkPool; i++) linkPool.Add(Hidden(Fill(Px(mapArea, 0, 0, 0, 0), LinkDim)));
            for (int i = 0; i < TilePool; i++)
            {
                var tile = Fill(Px(mapArea, 0, 0, 0, 0), Unvisited, 2, Clear, 3);
                tilePool.Add(Hidden(tile));
            }
            for (int i = 0; i < LabelPool; i++)
            {
                var box = Hidden(Center(Px(mapArea, 0, 0, 160, 22)));
                labelPool.Add((box, Txt(box, "", 13, Gold, FontType.RobotoMonoBold, 1)));
            }
            for (int i = 0; i < DotPool; i++) dotPool.Add(Hidden(Fill(Px(mapArea, -7, -7, 14, 14), Mate, 2, Dark, 7)));

            // Znacznik: ostrze wskazuje kierunek kamery, cały element obraca się wokół środka.
            marker = Px(mapArea, -20, -20, 40, 40);
            Turn(Fill(Px(marker, 13, -1, 14, 14), accent), 45);
            Fill(Px(marker, 6, 6, 28, 28), Dark, 3, accent, 14);
            Fill(Px(marker, 14, 14, 12, 12), accent, 0, Clear, 6);
            Show(marker, false);

            Caption(Abs(mapGroup, 68, 13.2f, 28, 3.2f), 80).Content = "MINIMAPA";
            mapBig = Txt(Center(Abs(mapGroup, 68, 16.6f, 28, 7.4f)), "", 46, White, FontType.RobotoBold);
            mapSub = Txt(Center(Abs(mapGroup, 68, 24.2f, 28, 3)), "", 18, Gold, FontType.RobotoBold);
            for (int i = 0; i < Minimap.Zones.Length; i++)
            {
                var zone = Minimap.Zones[i];
                zoneButtons.Add(Button(mapGroup, 68 + i * 9.47f, 30, 8.87f, 4.8f, ZoneButtons[i], null, () => ShowZone(zone), 15, Kind.Normal));
            }
            mapInfo = RowPanel(mapGroup, 68, 36.8f, 28, 31, 5);

            var legend = Fill(Abs(mapGroup, 68, 69.8f, 28, 17.2f), Panel, 1, PanelLine, 6);
            legend.Spacing.PaddingLeft = 26f;
            legend.Spacing.PaddingTop = 18f;
            Txt(legend, "LEGENDA", 15, Muted, FontType.RobotoMonoBold, 2).Spacing.MarginBottom = 8f;
            foreach (var (color, edge, text) in new[] { (accent, Clear, "Twój pokój"), (Visited, Clear, "Odwiedzone"),
                (Unvisited, Clear, "Nieodwiedzone"), (Unvisited, Gold, "Ważne miejsca"), (Mate, Clear, "Twoja drużyna") })
            {
                var row = Row(legend.AddElement());
                row.Spacing.MarginTop = 5f;
                var swatch = Fill(row.AddElement(), color, 2, edge, 3);
                swatch.Size.Width = 16f;
                swatch.Size.Height = 16f;
                swatch.Spacing.MarginRight = 14f;
                Txt(row, text, 17, Soft, FontType.RobotoRegular);
            }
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

        /// <summary>Dwa razy na sekundę: strefa, kolory pól, drużyna, opisy.</summary>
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

            foreach (var (tile, room) in drawnTiles)
                Tone(tile, room == here ? accent : Minimap.Visited(Player, room) ? Visited : Unvisited);
            foreach (var (link, a, b) in drawnLinks)
                Tone(link, Minimap.Visited(Player, a) || Minimap.Visited(Player, b) ? LinkLit : LinkDim);

            var mates = Player.IsAlive
                ? Player.List.Where(p => p != Player && p.IsAlive && p.Role.Side == Player.Role.Side && p.CurrentRoom?.Identifier?.Zone == shownZone).ToList()
                : new List<Player>();
            for (int i = 0; i < dotPool.Count; i++)
            {
                bool used = i < mates.Count;
                Show(dotPool[i], used);
                if (!used) continue;
                var point = ToMap(mates[i].Position);
                Shift(dotPool[i], point.x, point.y);
            }

            int visited = Minimap.VisitedCount(Player, layout);
            Set(mapZone, $"{Minimap.ZoneName(shownZone)}   ·   {layout.Anchors.Count} POMIESZCZEŃ");
            Set(mapBig, zone == shownZone ? Minimap.Title(here) : Minimap.ZoneName(shownZone));
            Set(mapSub, zone == FacilityZone.Surface ? "Jesteś na Surface" : !Player.IsAlive ? "Obserwujesz rundę"
                : zone == shownZone ? Minimap.ZoneName(zone) : $"Jesteś w: {Minimap.ZoneName(zone)}");
            Fill(mapInfo, "INFORMACJE", "", new[]
            {
                ("Strefa", Minimap.ZoneName(shownZone)),
                ("Odwiedzone pokoje", $"{visited} / {layout.Anchors.Count}"),
                ("Twój pokój", Minimap.Title(here)),
                ("Drużyna w strefie", mates.Count.ToString()),
                ("Pod kursorem", hovered != null ? Minimap.Title(hovered) : "-"),
            });
        }

        /// <summary>Przestawia pulę pod nową strefę. Wywoływane tylko przy zmianie strefy (albo gdy mapa była jeszcze pusta).</summary>
        private void Draw(Minimap.Layout layout)
        {
            drawn = layout;
            drawnTiles.Clear();
            drawnLinks.Clear();
            fit = Minimap.Fit(layout.Columns, layout.Rows, MapWidth, MapHeight, 70, 64);
            float tile = fit.Cell * .62f, thick = Mathf.Max(4, fit.Cell * .22f);

            int i = 0;
            foreach (var (a, b) in layout.Links)
            {
                if (i >= linkPool.Count) break;
                var start = Cell(a);
                var end = Cell(b);
                var link = linkPool[i++];
                Show(link, true);
                if (a.y == b.y) PlacePx(link, Mathf.Min(start.x, end.x), start.y - thick / 2, Mathf.Abs(end.x - start.x), thick);
                else PlacePx(link, start.x - thick / 2, Mathf.Min(start.y, end.y), thick, Mathf.Abs(end.y - start.y));
                drawnLinks.Add((link, layout.Cells[a], layout.Cells[b]));
            }
            for (; i < linkPool.Count; i++) Show(linkPool[i], false);

            i = 0;
            foreach (var pair in layout.Cells)
            {
                if (i >= tilePool.Count) break;
                var center = Cell(pair.Key);
                var box = tilePool[i++];
                Show(box, true);
                PlacePx(box, center.x - tile / 2, center.y - tile / 2, tile, tile);
                Edge(box, Minimap.Label(pair.Value.Name) != null ? Gold : Clear);
                drawnTiles.Add((box, pair.Value));
            }
            for (; i < tilePool.Count; i++) Show(tilePool[i], false);

            i = 0;
            foreach (var pair in layout.Anchors)
            {
                string label = Minimap.Label(pair.Key.Name);
                if (label == null || i >= labelPool.Count) continue;
                var center = Cell(pair.Value);
                var (box, text) = labelPool[i++];
                Show(box, true);
                Shift(box, center.x - 80, center.y + tile / 2 + 2);
                Set(text, label);
            }
            for (; i < labelPool.Count; i++) Show(labelPool[i].Box, false);
        }

        /// <summary>Co klatkę: pozycja i kierunek gracza. Zmiana poniżej piksela albo 2° nic nie wysyła.</summary>
        private void MapFrame()
        {
            bool visible = drawn != null && PlayerZone() == shownZone && Player.CameraTransform != null;
            Show(marker, visible);
            if (!visible) return;
            var point = ToMap(Player.Position);
            Shift(marker, point.x, point.y);
            var f = Player.CameraTransform.forward;
            float yaw = Mathf.Round(Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg / 2) * 2;
            if (Changed((marker, "yaw"), yaw)) Turn(marker, yaw);
        }

        /// <summary>Kursor nad mapą: który pokój jest pod nim.</summary>
        private void MapHover(float x, float y)
        {
            RoomIdentifier room = null;
            if (drawn != null && fit.Cell > 0)
            {
                var cell = new Vector2Int(Mathf.FloorToInt((x - MapLeft - fit.X) / fit.Cell) + drawn.MinX,
                    drawn.MaxZ - Mathf.FloorToInt((y - MapTop - fit.Y) / fit.Cell));
                drawn.Cells.TryGetValue(cell, out room);
            }
            if (room == hovered) return;
            hovered = room;
            if (mapInfo.Items.Count > 4) Set(mapInfo.Items[4].Right, room != null ? Minimap.Title(room) : "-");
        }

        private Vector2 Cell(Vector2Int c) =>
            new(fit.X + (c.x - drawn.MinX + .5f) * fit.Cell, fit.Y + (drawn.MaxZ - c.y + .5f) * fit.Cell);

        private Vector2 ToMap(Vector3 world) =>
            new(fit.X + (world.x / RoomIdentifier.GridScale.x - drawn.MinX + .5f) * fit.Cell,
                fit.Y + (drawn.MaxZ - world.z / RoomIdentifier.GridScale.z + .5f) * fit.Cell);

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
