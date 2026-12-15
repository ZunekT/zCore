using System;
using Exiled.API.Features;
using Mirror;
using UnityEngine;

namespace zCore.Features
{
    public sealed partial class Tablet
    {
        private static bool TrackPointer(Transform eye, Panel panel, bool click, out float v)
        {
            var inverse = Quaternion.Inverse(panel.Rotation);
            var origin = inverse * (eye.position - panel.Anchor);
            var direction = inverse * eye.forward;
            var screen = panel.Screen;
            bool inside = TabletScreen.Project(origin.x, origin.y, origin.z + .023f,
                direction.x, direction.y, direction.z, out var u, out v, out var distance);
            if (inside && Physics.Raycast(eye.position, eye.forward, distance, Walls, QueryTriggerInteraction.Ignore))
                inside = false;

            panel.U = inside ? u : -1;
            panel.V = inside ? v : -1;
            int hit = inside ? screen.Hit(u, v) : -1;
            // Przy braku trafienia kursor chowa się w obudowie.
            var point = inside ? panel.Anchor + panel.Rotation * new Vector3(
                (u - .5f) * TabletScreen.Width, (.5f - v) * TabletScreen.Height, -.026f) : panel.Anchor;
            if (panel.Cursor.Transform.position != point)
                panel.Cursor.Transform.SetPositionAndRotation(point, panel.Rotation);
            if (panel.Hover != hit) panel.Paint(hit);
            return click && hit >= 0;
        }

        public void PointerKey(Player player, bool down)
        {
            if (player == null || !panels.TryGetValue(player, out var panel) || !panel.Pointer) return;
            if (!TabletScreen.Press(ref panel.Pressed, down)) return;
            double now = NetworkTime.time;
            if (panel.Closing > 0 || now < panel.NextInput || now < panel.MovingUntil || now < panel.Opened + .32 ||
                !Round.InProgress || !player.IsConnected || !player.IsAlive || player.CameraTransform == null) return;

            try
            {
                if (!TrackPointer(player.CameraTransform, panel, true, out var v)) return;
                var cell = panel.Screen.Cells[panel.Hover];
                Select(player, panel, cell, v, out _);
            }
            catch (Exception e)
            {
                Close(player);
                Log.Error($"Kliknięcie tabletu: {e}");
            }
        }
    }
}
