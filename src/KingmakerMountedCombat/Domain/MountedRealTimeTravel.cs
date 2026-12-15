using System;
using System.Collections.Generic;

namespace KingmakerMountedCombat.Domain
{
    // One mounting, one combat. In real time a mount can keep moving without spending a Standard, so its native
    // new-round event is not a clock. Keep the moving portions of the last six seconds of movement-controller time.
    internal sealed class MountedRealTimeTravel
    {
        private const double RoundSeconds = 6d;

        private struct Leg
        {
            internal double Start, End;
        }

        private readonly List<Leg> legs = new List<Leg>();
        private int frame = -1;
        private double now, start;

        internal void Reset()
        {
            legs.Clear();
            frame = -1;
            now = start = 0d;
        }

        // Advance even while standing still. The same gameplay delta drives the physical agent. Campaign GameTime
        // rounds every frame to milliseconds, which would make the movement allowance depend on frame rate.
        internal void BeginFrame(int currentFrame, float seconds)
        {
            if (frame == currentFrame) return;
            frame = currentFrame;
            start = now;
            if (!(seconds > 0f) || float.IsInfinity(seconds)) return;
            now += seconds;
            var expired = 0;
            while (expired < legs.Count && legs[expired].End <= now - RoundSeconds) expired++;
            if (expired > 0) legs.RemoveRange(0, expired);
        }

        // Only a tick in which the mount actually changed horizontal position earns time. Joining contiguous ticks
        // keeps a continuous ride to a single interval and makes repeated observations of one tick idempotent.
        internal void RecordMovement(int currentFrame, float dx, float dz)
        {
            if (frame != currentFrame || now <= start) return;
            var distanceSquared = dx * dx + dz * dz;
            if (!(distanceSquared > 0f) || float.IsInfinity(distanceSquared)) return;
            var last = legs.Count - 1;
            if (last >= 0 && legs[last].End >= start)
                legs[last] = new Leg { Start = legs[last].Start, End = now };
            else
                legs.Add(new Leg { Start = start, End = now });
        }

        internal float NormalTravelSeconds
        {
            get
            {
                double elapsed = 0d;
                foreach (var leg in legs) elapsed += leg.End - Math.Max(leg.Start, now - RoundSeconds);
                // 195 single-precision ticks of 1/60 s sum to 3.25000017 s. Round only the final total to
                // microseconds so an exact first move plus its allowance stays free, regardless of frame rate.
                return (float)Math.Round(elapsed, 6);
            }
        }
    }
}
