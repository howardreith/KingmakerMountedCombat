using System;

namespace KingmakerMountedCombat.Diagnostics
{
    internal readonly struct PresentationOverlayEvidence
    {
        public PresentationOverlayEvidence(
            long repaintCountBefore,
            long repaintCountAfter,
            bool present,
            bool visible,
            bool enabled,
            string label,
            float width,
            float height,
            long buttonActivationCount)
        {
            RepaintCountBefore = repaintCountBefore;
            RepaintCountAfter = repaintCountAfter;
            Present = present;
            Visible = visible;
            Enabled = enabled;
            Label = label;
            Width = width;
            Height = height;
            ButtonActivationCount = buttonActivationCount;
        }

        public readonly long RepaintCountBefore;

        public readonly long RepaintCountAfter;

        public readonly bool Present;

        public readonly bool Visible;

        public readonly bool Enabled;

        public readonly string Label;

        public readonly float Width;

        public readonly float Height;

        public readonly long ButtonActivationCount;

        public bool IsQualifiedDismountOverlay
        {
            get
            {
                return Present && RepaintCountAfter > RepaintCountBefore && Visible && Enabled &&
                    string.Equals(Label, "Dismount", StringComparison.Ordinal) &&
                    Width > 0f && Height > 0f && ButtonActivationCount == 0L;
            }
        }
    }
}
