using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using AdminToys;
using Exiled.API.Features;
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
        private static readonly string[] Sections = { "Pulpit", "Sklep", "Rozwój", "Kontrakty", "Osiągnięcia", "Styl", "Statystyki", "Gildia", "Honor", "Ustawienia", "Aplikacje", "Admin" };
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
            public string Page = "";
            public readonly Stack<(string Page, int Row)> Back = new();
            public string Pending, LastKey, Entry;
            public double Opened, Closing;
            private Vector3 lastPosition;
            private Quaternion lastRotation;
            private float lastTravel = -1;

            public void Follow(Transform eye, float travel)
            {
                var position = eye.position;
                var rotation = eye.rotation;
                if (travel == lastTravel && position == lastPosition && rotation == lastRotation) return;
                lastPosition = position;
                lastRotation = rotation;
                lastTravel = travel;
                var origin = position + rotation * (Vector3.down * (.54f * travel));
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
            public double ConfirmUntil, NextRender, NextInput;
            public string Message;
            public double MessageUntil;

            public void Attach(Player player, AdminToy toy, Vector3 offset)
            {
                Parts.Add((toy, offset));
                var identity = toy.AdminToyBase.netIdentity;
                identity.visible = Visibility.ForceHidden;
                toy.IsStatic = false;
                toy.MovementSmoothing = 35;
                Move(toy, player.CameraTransform, offset, 1);
                toy.Spawn();
                Observe.Invoke(identity, new object[] { player.Connection });
            }

            public static void Move(AdminToy toy, Transform eye, Vector3 offset, float travel = 0)
            {
                toy.Transform.SetPositionAndRotation(eye.position + eye.rotation * (offset + Vector3.down * (.54f * travel)),
                    eye.rotation * Quaternion.Euler(0, 0, -6 * travel));
            }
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
            if (player != null) nextOpen.Remove(player);
        }

        public void Reset()
        {
            foreach (var p in panels.Keys.ToArray()) Close(p);
            nextOpen.Clear();
        }

        private void Open(Player player)
        {
            var panel = panels[player] = new Panel { Opened = NetworkTime.time };
            float z = plugin.Config.TabletDistance;
            void Box(float x, float y, float depth, float w, float h, float thickness, string html)
            {
                ColorUtility.TryParseHtmlString(html, out var color);
                var cube = Primitive.Create(PrimitiveType.Cube, PrimitiveFlags.Visible, player.CameraTransform.position,
                    Vector3.zero, new Vector3(w, h, thickness), false, color);
                panel.Attach(player, cube, new Vector3(x, y - .105f, z + depth));
            }

            Box(0, 0, 0, .684f, .418f, .022f, "#26363F");
            Box(0, 0, -.012f, .662f, .396f, .004f, "#0E141C");
            Box(-.251f, -.001f, -.015f, .158f, .272f, .003f, "#17232D");
            Box(0, .14f, -.015f, .66f, .002f, .003f, "#368D80");
            var profile = plugin.Profiles.Get(player);
            string accent = Wardrobe.Equipped(plugin.Config, profile, StyleSlot.Tablet)?.Color ?? Accent;
            Box(-.279f, .207f, -.012f, .065f, .003f, .003f, accent);
            // Text opakowuje AdminToys.TextToy. Ustawiamy widoczność przed Spawn.
            panel.Text = TextToy.Create(player.CameraTransform.position, Quaternion.identity, Vector3.one * .01f,
                "", new Vector2(63f, 37f), null, false);
            panel.Attach(player, panel.Text, new Vector3(0, -.105f, z - .023f));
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
                    panel.Follow(player.CameraTransform, travel);
                    if (now >= pair.Value.NextRender) Render(player, pair.Value);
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
