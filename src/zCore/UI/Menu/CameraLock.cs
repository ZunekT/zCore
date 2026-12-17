using UnityEngine;

namespace zCore.Features
{
    // Do not feed rotation corrections back into the pointer during a sweep.
    public sealed class CameraLock
    {
        public const float SnapAngle = 4f;
        private float lastYaw = float.NaN, lastPitch;
        private double snapAt = -1, lastMotion;
        public bool Active => !float.IsNaN(lastYaw);
        public float OriginalPitch { get; private set; }

        public float AnchorYaw { get; private set; }

        /// <summary>Kamera wraca do poziomu, żeby ruch w pionie nie zatrzymał się na granicy patrzenia w górę albo w dół.</summary>
        public float AnchorPitch => 0;

        public void Reset() => lastYaw = float.NaN;

        /// <summary>Przyrost kąta w stopniach (x poziomo, y pionowo, w dół dodatni). <paramref name="snap"/>: cofnij kamerę teraz.</summary>
        public Vector2 Step(float yaw, float pitch, double now, out bool snap)
        {
            snap = false;
            if (float.IsNaN(lastYaw))
            {
                AnchorYaw = lastYaw = yaw;
                OriginalPitch = lastPitch = pitch;
                lastMotion = now;
                snapAt = -1;
                if (Mathf.Abs(pitch) > 68f) { snap = true; snapAt = now; }
                return Vector2.zero;
            }

            float dx = Mathf.DeltaAngle(lastYaw, yaw), dy = pitch - lastPitch;
            if (snapAt >= 0)
            {
                float ax = Mathf.DeltaAngle(AnchorYaw, yaw), ay = pitch - AnchorPitch;
                if (Mathf.Abs(ax) + Mathf.Abs(ay) < Mathf.Abs(dx) + Mathf.Abs(dy)) { dx = ax; dy = ay; snapAt = -1; }
                else if (now - snapAt > 1) snapAt = -1;
            }
            if (Mathf.Abs(dx) + Mathf.Abs(dy) > .005f) lastMotion = now;
            lastYaw = yaw;
            lastPitch = pitch;
            bool drift = Mathf.Abs(Mathf.DeltaAngle(AnchorYaw, yaw)) > SnapAngle || Mathf.Abs(pitch) > SnapAngle;
            if (snapAt < 0 && (Mathf.Abs(pitch) > 72f || drift && now - lastMotion >= .18))
            {
                snap = true;
                snapAt = now;
            }
            return new Vector2(dx, dy);
        }
    }
}
