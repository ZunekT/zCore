using UnityEngine;

namespace zCore.Features
{
    public sealed class CameraLock
    {
        private float lastYaw, lastPitch;
        private double waitingUntil;
        public bool Active { get; private set; }
        public float OriginalPitch { get; private set; }
        public float AnchorYaw { get; private set; }

        public void Reset() => Active = false;

        // Both input and output use positive pitch down. Never reset horizontal movement.
        public Vector2 Step(float yaw, float pitch, double now, out bool snap)
        {
            if (!Active)
            {
                Active = true;
                AnchorYaw = lastYaw = yaw;
                OriginalPitch = lastPitch = pitch;
                waitingUntil = -1;
            }

            float dx = Mathf.DeltaAngle(lastYaw, yaw);
            float dy = pitch - lastPitch;
            if (now <= waitingUntil && Mathf.Abs(pitch) < 35f)
            {
                dy = 0;
                waitingUntil = -1;
            }
            lastYaw = yaw;
            lastPitch = pitch;
            snap = now > waitingUntil && Mathf.Abs(pitch) >= 76f;
            if (snap) waitingUntil = now + .45;
            return new Vector2(dx, dy);
        }
    }
}
