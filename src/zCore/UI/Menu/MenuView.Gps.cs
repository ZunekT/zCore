using System.Collections.Generic;
using System.Linq;
using DisplayKit.Elements;
using DisplayKit.Enums;
using MapGeneration;
using UnityEngine;
using UnityEngine.UIElements;

namespace zCore.Features
{
    /// <summary>
    /// Mała minimapa GPS w lewym górnym rogu (jak radar w GTA): widać ją, gdy gracz ma znacznik, a menu jest schowane.
    /// Osobny canvas, budowany raz przy pierwszym znaczniku. Ten sam plan co w menu (mgła, tier, trasa), mniejsza skala,
    /// obracany z kamerą; cel poza okienkiem siedzi na jego krawędzi.
    /// </summary>
    internal sealed partial class MenuView
    {
        private const float GpsX = 28f, GpsY = 28f, GpsW = 322f, GpsH = 242f, GpsStrip = 58f, GpsCell = 42f;
        private static readonly Vector2 GpsCenter = new(GpsW / 2, (GpsH - GpsStrip) * .5f);

        private DisplayCanvas gps;
        private DisplayElement gpsFrame, gpsWorld, gpsPlan, gpsWp, gpsPulse, gpsMe;
        private DisplayText gpsTitle, gpsHint, gpsDist;
        private readonly List<DisplayElement> gpsLinkPool = new(), gpsTilePool = new();
        private readonly List<Fog> gpsTiles = new(), gpsLinks = new();
        private readonly Dictionary<RoomIdentifier, Fog> gpsTileOf = new();
        private Minimap.Layout gpsLayout;
        private Vector2 gpsFocus;
        private float gpsYaw;
        private bool gpsReady, gpsOn, gpsSnap = true, hidden;


        public double ParkedAt { get; private set; }

        public MenuView(Plugin plugin, Exiled.API.Features.Player player)
        {
            this.plugin = plugin;
            Player = player;
            InRound = hidden = true;
            accent = ColorUtility.TryParseHtmlString(PlayerSettings.Accent(player), out var c) ? c : White;
            EnsureGps();
        }

        private void EnsureGps()
        {
            if (gps != null) return;
            gps = DisplayCanvas.Create();
            global::zCore.Display.Dk.SetLayer(gps, 400);
            gps.Flex.Grow = 1f;
            gps.Background.Color = Clear;

            gpsFrame = Fill(Px(gps, GpsX, GpsY, GpsW, GpsH), Hex("#081016", .96f), 1, Alpha(accent, .45f), 10);
            gpsFrame.Display.Overflow = Overflow.Hidden;
            gpsWorld = Px(gpsFrame, GpsCenter.x, GpsCenter.y, 0, 0);
            gpsPlan = Px(gpsWorld, 0, 0, 0, 0);
            var capacity = Minimap.Capacity();
            for (int i = 0; i < capacity.Links; i++) gpsLinkPool.Add(Hidden(Fill(Px(gpsPlan, 0, 0, 0, 0), Floor)));
            for (int i = 0; i < capacity.Tiles; i++) gpsTilePool.Add(Hidden(Fill(Px(gpsPlan, 0, 0, 0, 0), Floor, 2, Clear, 3)));

            gpsWp = BuildWaypoint(gpsFrame, out gpsPulse, out var tag, out _);
            Show(tag, false);
            gpsMe = Px(gpsFrame, GpsCenter.x, GpsCenter.y, 0, 0);
            Turn(Fill(Px(gpsMe, -9, -11, 18, 18), accent, 2, Dark, 2), 45);
            Turn(Fill(Px(gpsMe, -5, 1, 10, 10), Ground), 45);

            var strip = Row(Fill(Px(gpsFrame, 0, GpsH - GpsStrip, GpsW, GpsStrip), Strip), Justify.SpaceBetween);
            strip.Spacing.PaddingLeft = 12f;
            strip.Spacing.PaddingRight = 16f;
            var left = Row(strip.AddElement());
            var bar = Fill(left.AddElement(), Gps, 0, Clear, 2);
            bar.Size.Width = 4f;
            bar.Size.Height = 28f;
            bar.Spacing.MarginRight = 10f;
            var column = left.AddElement();
            column.Flex.Direction = FlexDirection.Column;
            column.Size.MaxWidth = 210;
            gpsTitle = Txt(column, "", 15, White, FontType.RobotoBold);
            gpsTitle.Text.Overflow = TextOverflow.Ellipsis;
            gpsHint = Txt(column, "", 11, Gps, FontType.RobotoMonoBold, 1);
            gpsHint.Spacing.MarginTop = 2;
            gpsHint.Text.Overflow = TextOverflow.Ellipsis;
            gpsDist = Txt(strip, "", 18, Gps, FontType.RobotoBold);
            foreach (var (x, y) in new[] { (0f, 0f), (1f, 0f) })
            {
                Fill(Px(gpsFrame, x * (GpsW - 22) + 4, 4, 18, 2), accent);
                Fill(Px(gpsFrame, x * (GpsW - 6) + 3, 4, 2, 18), accent);
            }

            gpsOn = Player.IsAlive && Minimap.Waypoint(Player) != null;
            Show(gps, gpsOn);
            if (gpsOn)
            {
                RefreshGps(PlayerRoom());
                MoveGps(0);
            }
            gps.OnPlayerCanvasConstructed += _ => gpsReady = true;
            gps.Spawn(Player.ReferenceHub);
        }

        /// <summary>Co klatkę dla schowanego menu: pokazuje/chowa mapkę, dwa razy na sekundę liczy plan, co klatkę obrót i pozycje.</summary>
        public void HudFrame(float delta, bool slow, bool visible)
        {
            if (!gpsReady) return;
            bool on = visible && Player.IsAlive && Minimap.Waypoint(Player) != null;
            if (on != gpsOn)
            {
                gpsOn = on;
                Show(gps, on);
                if (on)
                {
                    gpsSnap = true;
                    slow = true;
                }
            }
            if (!on) return;
            var here = PlayerRoom();
            if (slow || here != routeFrom || Minimap.Waypoint(Player) != routeTo) RefreshGps(here);
            MoveGps(Mathf.Min(delta, .1f));
        }

        private void RefreshGps(RoomIdentifier here)
        {
            var target = Minimap.Waypoint(Player);
            bool inside = here != null && Minimap.Zones.Contains(here.Zone);
            Show(gpsWorld, inside);
            Show(gpsMe, inside);
            if (!inside || target == null)
            {
                gpsLayout = null;
                UpdateRoute(here);
                Set(gpsTitle, target != null ? Minimap.Title(target) : "-");
                Set(gpsHint, "GPS  ·  WRÓĆ DO PLACÓWKI");
                Set(gpsDist, "");
                Show(gpsWp, false);
                return;
            }
            int previous = tier;
            tier = Minimap.Tier(plugin, Player);
            bool memory = Opt(OptMemory);
            LoadToggles();
            var layout = Minimap.Get(here.Zone);
            bool shade = layout != gpsLayout || here != routeFrom || target != routeTo || previous != tier || memory != Opt(OptMemory);
            if (layout != gpsLayout)
            {
                gpsLayout = layout;
                PlaceLayout(layout, GpsCell, gpsLinkPool, gpsTilePool, gpsTiles, gpsLinks, gpsTileOf);
                gpsSnap = true;
            }
            UpdateSight(here);
            UpdateRoute(here);
            if (shade) ShadePlan(gpsTiles, gpsLinks, gpsTileOf, here);

            Set(gpsTitle, Minimap.Title(target));
            bool other = routeNext != FacilityZone.None;
            var end = other ? route.LastOrDefault() : target;
            Show(gpsWp, end != null);
            if (route.Count == 0) Set(gpsHint, "GPS  ·  BRAK TRASY");
            else Set(gpsHint, other ? $"GPS  ·  DO {Minimap.ZoneName(routeNext)}  ·  {route.Count - 1} POK." : $"GPS  ·  {Minimap.ZoneName(target.Zone)}  ·  {route.Count - 1} POK.");
            Set(gpsDist, end != null ? $"{Meters(end)} M" : "");
        }

        private void MoveGps(float dt)
        {
            if (gpsLayout == null || Player.CameraTransform == null) return;
            float k = gpsSnap ? 1 : 1 - Mathf.Exp(-Smooth * dt);
            gpsSnap = false;

            gpsFocus = Minimap.PlanPoint(gpsLayout, GpsCell, Player.Position, routeFrom);
            var forward = Player.CameraTransform.forward;
            gpsYaw = Mathf.LerpAngle(gpsYaw, Opt(OptRotate) ? Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg : 0, k);
            float shown = Mathf.Round(gpsYaw);
            float bearing = Mathf.Round(Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg - shown);
            if (Changed((gpsMe, "bearing"), bearing)) Turn(gpsMe, bearing);
            if (Changed((gpsWorld, "yaw"), shown)) Turn(gpsWorld, -shown);
            gpsFocus = new Vector2(Mathf.Round(gpsFocus.x), Mathf.Round(gpsFocus.y));
            Shift(gpsPlan, -gpsFocus.x, -gpsFocus.y);

            var end = routeNext != FacilityZone.None ? (route.Count > 0 ? route[route.Count - 1] : null) : routeTo;
            if (end == null || !gpsLayout.Anchors.TryGetValue(end, out var anchor)) return;
            var delta = Spin(Minimap.PlanPoint(gpsLayout, GpsCell, anchor) - gpsFocus, -shown);
            var point = GpsCenter + Minimap.EdgePoint(delta, GpsCenter.x - 22, GpsCenter.y - 22);
            Shift(gpsWp, point.x, point.y);
        }

        private static Vector2 Spin(Vector2 d, float degrees)
        {
            float a = degrees * Mathf.Deg2Rad, cos = Mathf.Cos(a), sin = Mathf.Sin(a);
            return new Vector2(d.x * cos - d.y * sin, d.x * sin + d.y * cos);
        }
    }
}
