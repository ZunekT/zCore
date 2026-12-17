using UnityEngine;

namespace zCore.Features
{
    // Bridge only an isolated empty frame. Never predict beyond measured input.
    internal struct PointerCadence
    {
        // Half-viewport reference avoids magnifying pixel rounding on small elements.
        internal const float ReferencePercent = 50;
        internal static float Offset(float position) => (position - .5f) * (10000f / ReferencePercent);

        private Vector2 last;
        private int idle;
        internal Vector2 Pending { get; private set; }

        internal Vector2 Advance(Vector2 step, bool direct)
        {
            var result = Pending + step;
            Pending = Vector2.zero;
            if (step == Vector2.zero)
            {
                if (idle < 2) idle++;
            }
            else
            {
                if (!direct && idle == 1 && Vector2.Dot(step, last) > 0)
                    Pending = Vector2.ClampMagnitude(step * .5f, 8);
                idle = 0;
                last = step;
            }
            if (direct) last = Vector2.zero;
            return result - Pending;
        }
    }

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
