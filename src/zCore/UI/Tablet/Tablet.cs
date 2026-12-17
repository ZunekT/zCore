using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using AdminToys;
using Exiled.API.Features;
using Exiled.API.Enums;
using Exiled.API.Features.Toys;
using Mirror;
using UnityEngine;
using TextToy = Exiled.API.Features.Toys.Text;

namespace zCore.Features
{
    public sealed partial class Tablet
    {
        private const string Accent = "#55E4C1";
        private const string Muted = "#95AABC";
        private static readonly string[] Sections = { "Pulpit", "Sklep", "Rozwój", "Kontrakty", "Osiągnięcia", "Wygląd", "Statystyki", "Gildia", "Honor", "Ustawienia", "Skrzynka", "Battle Pass", "Aplikacje", "Admin" };
        private static readonly MethodInfo Observe = typeof(NetworkIdentity).GetMethod("AddObserver",
            BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public, null, new[] { typeof(NetworkConnectionToClient) }, null);

        private readonly Plugin plugin;
        private readonly Dictionary<Player, Panel> panels = new();
        private readonly Dictionary<Player, double> nextOpen = new();

        public Tablet(Plugin plugin) => this.plugin = plugin;

        private sealed class Panel
        {
            public readonly List<(AdminToy Toy, Vector3 Offset)> Parts = new();
            public TextToy Text;
            public int Tab, Row;
            public string[] Tabs;
            public bool Locked, SaveFlags;
            public string Page = "";
            public readonly Stack<(string Page, int Row)> Back = new();
            public string Pending, LastKey, Entry, ReadMessage;
            public TabletScreen Screen;
            public TabletKeyboard Editor;
            public readonly List<string> Cart = new();
            public Primitive Cursor;
            public Speaker Speaker;
            public float U = -1, V = -1;
            public bool Pressed, Pointer;
            public int Hover = -1;
            public Vector3 Anchor, Origin, From;
            public Quaternion Rotation, FromRotation;
            public double MovingUntil;
            public float Distance;
            public string Shown;
            public void Paint(int hit)
            {
                if (Screen == null) return;
                Hover = hit;
                var content = Screen.Highlight(hit);
                if (content == Shown) return;
                Text.TextFormat = content;
                Shown = content;
            }
            public double Opened, Closing;
            private Vector3 lastPosition;
            private Quaternion lastRotation;
            private float lastTravel = -1;
            public void Place(Vector3 center, Quaternion rotation, float travel)
            {
                if (travel == lastTravel && center == lastPosition && rotation == lastRotation) return;
                lastPosition = center;
                lastRotation = rotation;
                lastTravel = travel;
                var origin = center + rotation * (Vector3.down * (.54f * travel));
                var tilt = rotation * Quaternion.Euler(0, 0, -6 * travel);
                foreach (var part in Parts)
                    part.Toy.Transform.SetPositionAndRotation(origin + rotation * part.Offset, tilt);
            }

            public string Navigate(string page)
            {
                Back.Push((Page, Row));
                Page = page;
                Row = 0;
                return null;
            }
            public double NextRender, NextInput;
            public string Message;
            public double MessageUntil;

            public void Attach(Player player, AdminToy toy, Vector3 offset)
            {
                Parts.Add((toy, offset));
                var identity = toy.AdminToyBase.netIdentity;
                identity.visible = Visibility.ForceHidden;
                toy.IsStatic = false;
                toy.MovementSmoothing = 35;
                toy.Transform.SetPositionAndRotation(Anchor + Rotation * (offset + Vector3.down * .54f), Rotation);
                toy.Spawn();
                Observe.Invoke(identity, new object[] { player.Connection });
            }
        }

        private const int Walls = (int)(LayerMasks.Default | LayerMasks.Glass | LayerMasks.Door |
            LayerMasks.Fence | LayerMasks.InvisibleCollider);

        private bool AnchorPanel(Player player, Panel panel, double now, bool initial)
        {
            var eye = player.CameraTransform;
            float distance = plugin.Config.TabletDistance;
            if (panel.Pointer && Physics.BoxCast(eye.position, new Vector3(.34f, .209f, .015f), eye.forward,
                out var hit, eye.rotation, distance + .04f, Walls, QueryTriggerInteraction.Ignore))
                distance = Mathf.Min(distance, hit.distance - .035f);
            if (distance < .36f)
            {
                Ui.Notify(player, Overlay.Blue, "TABLET", "Za mało miejsca. Odsuń się od ściany.");
                return false;
            }
            if (!initial)
            {
                panel.From = panel.Anchor;
                panel.FromRotation = panel.Rotation;
                panel.MovingUntil = now + .25;
            }
            panel.Distance = distance;
            panel.Origin = eye.position;
            panel.Anchor = eye.position + eye.forward * distance;
            panel.Rotation = eye.rotation;
            if (initial)
            {
                panel.From = panel.Anchor;
                panel.FromRotation = panel.Rotation;
            }
            return true;
        }

        public void Close(Player player)
        {
            if (player == null || !panels.TryGetValue(player, out var panel)) return;
            panels.Remove(player);
            foreach (var part in panel.Parts)
            {
                try { if (part.Toy.AdminToyBase != null) part.Toy.Destroy(); }
                catch (Exception e) { Log.Error($"Tablet: {e.Message}"); }
            }
        }

        public void Forget(Player player)
        {
            Close(player);
            if (player != null)
            {
                nextOpen.Remove(player);
                notices.Remove(player);
            }
        }

        public void Reset()
        {
            foreach (var p in panels.Keys.ToArray()) Close(p);
            nextOpen.Clear();
            notices.Clear();
        }

        private void Open(Player player)
        {
            var panel = panels[player] = new Panel { Opened = NetworkTime.time };
            panel.Pointer = plugin.Config.TabletPointerEnabled;
            if (!AnchorPanel(player, panel, panel.Opened, true)) { Close(player); return; }
            void Box(float x, float y, float depth, float w, float h, float thickness, string html)
            {
                ColorUtility.TryParseHtmlString(html, out var color);
                var cube = Primitive.Create(null, player.CameraTransform.position, Quaternion.identity,
                    new Vector3(w, h, thickness), PrimitiveToyType.Cube, PrimitiveFlags.Visible, color, false);
                panel.Attach(player, cube, new Vector3(x, y, depth));
            }

            Box(0, 0, 0, .684f, .418f, .022f, "#26363F");
            Box(0, 0, -.012f, .662f, .396f, .004f, "#0E141C");
            Box(-.251f, -.001f, -.015f, .158f, .272f, .003f, "#17232D");
            Box(0, .14f, -.015f, .66f, .002f, .003f, "#368D80");
            var profile = plugin.Profiles.Get(player);
            if (profile == null) { Close(player); return; }
            panel.Locked = !profile.Career.SkipLockScreen;
            panel.Tabs = Order(profile.Career.AppOrder);
            string accent = Wardrobe.Equipped(plugin.Config, profile, StyleSlot.Tablet)?.Color ?? Accent;
            Box(-.279f, .207f, -.012f, .065f, .003f, .003f, accent);
            // Text opakowuje AdminToys.TextToy. Ustawiamy widoczność przed Spawn.
            panel.Text = TextToy.Create(null, player.CameraTransform.position, Quaternion.identity, Vector3.one * .01f,
                "", new Vector2(63f, 37f), false);
            panel.Attach(player, panel.Text, new Vector3(0, 0, -.023f));
            if (panel.Pointer)
            {
                ColorUtility.TryParseHtmlString(accent, out var tint);
                panel.Cursor = Primitive.Create(null, player.CameraTransform.position, Quaternion.identity,
                    new Vector3(.005f, .005f, .001f), PrimitiveToyType.Cube, PrimitiveFlags.Visible, tint, false);
                panel.Attach(player, panel.Cursor, Vector3.zero);
                panel.Cursor.MovementSmoothing = 0;
            }
            AttachSpeaker(player, panel);
            Render(player, panel);
        }

        public void Tick(double now)
        {
            if (panels.Count == 0) return;
            foreach (var pair in panels.ToArray())
            {
                var player = pair.Key;
                try
                {
                    if (!player.IsConnected || !player.IsAlive || player.CameraTransform == null)
                    {
                        Close(player);
                        continue;
                    }
                    var panel = pair.Value;
                    float progress = Mathf.Clamp01((float)((now - (panel.Closing > 0 ? panel.Closing : panel.Opened)) / .32));
                    if (panel.Closing > 0 && progress >= 1) { Close(player); continue; }
                    float travel = Mathf.SmoothStep(0, 1, panel.Closing > 0 ? progress : 1 - progress);
                    var eye = player.CameraTransform;
                    if (!panel.Pointer)
                        panel.Place(eye.position + eye.forward * panel.Distance - eye.up * .105f, eye.rotation, travel);
                    else
                    {
                        if (panel.Closing <= 0 && now >= panel.MovingUntil &&
                            ((eye.position - panel.Origin).sqrMagnitude > 2.25f ||
                            Vector3.Dot(eye.forward, panel.Rotation * Vector3.forward) < -.173648f ||
                            Vector3.Dot(panel.Anchor - eye.position, panel.Rotation * Vector3.forward) < .20f))
                        {
                            if (!AnchorPanel(player, panel, now, false)) { Close(player); continue; }
                        }
                        float t = Mathf.SmoothStep(0, 1, (float)(1 - (panel.MovingUntil - now) / .25));
                        panel.Place(Vector3.Lerp(panel.From, panel.Anchor, t),
                            Quaternion.Slerp(panel.FromRotation, panel.Rotation, t), travel);
                    }
                    if (panel.Closing > 0) continue;
                    if (now >= panel.NextRender) Render(player, panel);
                    if (panel.Pointer && now >= panel.MovingUntil && progress >= 1)
                        TrackPointer(eye, panel, false, out _);
                }
                catch (Exception e)
                {
                    Close(player);
                    Log.Error($"Tablet: {e.Message}");
                }
            }
        }
    }
}
