using UnityEngine;

namespace zCore.Features
{
    /// <summary>
    /// Kursor menu z ruchu myszy przy zablokowanej kamerze. Serwer liczy przyrost kąta między odczytami i co kilka stopni
    /// cofa kamerę do punktu startu. Odczyty sprzed dotarcia obrotu do klienta liczą się zwykłym przyrostem, a pierwszy
    /// odczyt bliższy punktowi startu niż poprzedniemu kątowi oznacza, że klient już obrócił kamerę.
    /// </summary>
    public sealed class CameraLock
    {
        public const float SnapAngle = 4f;
        private float lastYaw = float.NaN, lastPitch;
        private double snapAt = -1;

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
                lastPitch = pitch;
                snapAt = -1;
                if (Mathf.Abs(pitch) > SnapAngle) { snap = true; snapAt = now; }
                return Vector2.zero;
            }

            float dx = Mathf.DeltaAngle(lastYaw, yaw), dy = pitch - lastPitch;
            if (snapAt >= 0)
            {
                float ax = Mathf.DeltaAngle(AnchorYaw, yaw), ay = pitch - AnchorPitch;
                if (Mathf.Abs(ax) + Mathf.Abs(ay) < Mathf.Abs(dx) + Mathf.Abs(dy)) { dx = ax; dy = ay; snapAt = -1; }
                else if (now - snapAt > 1) snapAt = -1;
            }
            lastYaw = yaw;
            lastPitch = pitch;
            if (snapAt < 0 && (Mathf.Abs(Mathf.DeltaAngle(AnchorYaw, yaw)) > SnapAngle || Mathf.Abs(pitch - AnchorPitch) > SnapAngle))
            {
                snap = true;
                snapAt = now;
            }
            return new Vector2(dx, dy);
        }
    }
}
