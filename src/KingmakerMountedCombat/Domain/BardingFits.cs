using System;
using System.Collections.Generic;

namespace KingmakerMountedCombat.Domain
{
    // Where the armor of one kind of animal hangs: a point on its back in one of its bones, the directions there, and the cut in that frame.
    public sealed class BardingBodyFit
    {
        internal BardingBodyFit(string anchor, PoseVector3 origin, PoseVector3 up, PoseVector3 forward, float saddle, BardingCut cut, bool bareback)
        { Bareback = bareback; Anchor = anchor; Origin = origin; Up = up; Forward = forward; Saddle = saddle; Cut = cut; }
        public string Anchor { get; }
        public PoseVector3 Origin { get; }
        public PoseVector3 Up { get; }
        public PoseVector3 Forward { get; }
        // The room left open for a saddle and its rider's thighs, against the Horse's.
        public float Saddle { get; }
        public BardingCut Cut { get; }
        // It never has a saddle: its back is closed while nobody sits there.
        public bool Bareback { get; }
        // Whoever sits there needs the room, with a saddle or without: a reduced rider can sit on an animal that is too small for one.
        public float Opening(bool saddled, bool ridden) => ridden || saddled && !Bareback ? Saddle : 0f;
    }

    // Measured on the eleven models of 2.1.7b. For the drawn armor alone: no seat, reach or size is taken from here.
    public static class BardingFits
    {
        // One place for both wolves, so they share their armor; every other kind has its own, also where two kinds have one body (the two dogs).
        private static readonly BardingBodyFit Wolf = Fit("spine_0", V(0f, 0.174f, 0.0639f), V(0f, 0.9999f, -0.0148f), V(0f, 0.0148f, 0.9999f), 0.6f, -0.38f, 0.58f, -0.25f, -0.48f, -0.36f, -0.56f, 0.42f, false);

        private static readonly Dictionary<string, BardingBodyFit> ByUnit = new Dictionary<string, BardingBodyFit>(StringComparer.Ordinal)
        {
            // Horse
            { "4016c7db400ab721ff125aef9e65e202", Fit("UpperTorso", V(0f, 0.3517f, -0.1862f), V(0f, 1f, 0.009f), V(0f, 0.009f, -1f), 1f, -0.98f, 0.60f, -0.42f, -0.88f, -0.30f, -0.82f, 0.35f) },
            // Riding Dog
            { "b7a14f25d3c94e0d8e6f1a2c5d90e431", Fit("UpperTorso", V(-4.3727f, -10.6146f, 1.0435f), V(-0.0855f, -0.9963f, 0f), V(-0.9963f, 0.0855f, 0f), 0.5f, -0.46f, 0.36f, -0.20f, -0.46f, -0.17f, -0.50f, 0.16f, false) },
            // Bear
            { "a207eff7953731b44acf1a3fa4354c2d", Fit("Spine1_M", V(-0.0825f, -0.4897f, 0.0135f), V(0.0647f, -0.9978f, 0.0117f), V(-0.9956f, -0.0637f, 0.0688f), 0.594f, -0.80f, 0.46f, -0.38f, -0.76f, -0.40f, -0.78f, 0.20f) },
            // Boar
            { "3eb6ad60c8b9fe34fafa32e1f429ff5b", Fit("MiddleTorso", V(0.0126f, -0.0977f, -0.3677f), V(0.0423f, -0.0479f, -0.9980f), V(0.0391f, 0.9982f, -0.0463f), 0.6f, -0.40f, 0.66f, -0.45f, -0.76f, -0.66f, -0.92f, 0.42f, false) },
            // Mammoth
            { "e7aa96d15a45238438ae4cfb476f6bb9", Fit("Spine", V(-0.1563f, -0.7487f, 0f), V(-0.3274f, -0.9449f, 0f), V(-0.9459f, 0.3245f, 0f), 0.95f, -0.54f, 0.66f, -0.40f, -0.86f, -0.35f, -0.90f, 0.45f, true, true) },
            // Dog
            { "918939943bf32ba4a95470ea696c2ba5", Fit("LowerTorso", V(-13.159f, -11.2924f, 0f), V(-0.2084f, -0.978f, 0f), V(-0.978f, 0.2084f, 0f), 0.55f, -0.28f, 0.54f, -0.17f, -0.43f, -0.14f, -0.46f, 0.34f, false) },
            // Wolf, and Ekundayo's own
            { "eab864d9ca3415644a792792fd81bf87", Wolf },
            { StockCompanionMounts.EkundayoWolfBlueprintGuid, Wolf },
            // Elk
            { "8e43d402ca1a2ad44ac9d2c9fe99f32c", Fit("cent_back1_jnt", V(-0.1036f, 0.1749f, 0f), V(0f, 1f, 0f), V(1f, 0f, 0f), 0.5f, -0.50f, 0.46f, -0.20f, -0.44f, -0.10f, -0.42f, 0.30f) },
            // Smilodon
            { "8a6986e17799d7d4b90f0c158b31c5b9", Fit("LowerTorso", V(0f, 0.1765f, 0.1283f), V(0f, 0.9998f, -0.0193f), V(0f, 0.0193f, 0.9998f), 0.65f, -0.38f, 0.66f, -0.27f, -0.56f, -0.16f, -0.58f, 0.50f, false) },
            // Leopard
            { "54cf380dee486ff42b803174d1b9da1b", Fit("UpperTorso", V(0.0486f, 0.1401f, 0f), V(-0.1034f, 0.9946f, 0f), V(-0.9946f, -0.1034f, 0f), 0.45f, -0.42f, 0.30f, -0.15f, -0.32f, -0.10f, -0.34f, 0.20f) },
            // Monitor Lizard
            { "57381165c3f4b4740a872e54f62c3a14", Fit("cent_spine1_jnt", V(-0.1664f, 0.2387f, 0.0085f), V(0.1086f, 0.9941f, -0.0056f), V(-0.9928f, 0.1087f, 0.051f), 0.6f, -0.54f, 0.57f, -0.24f, -0.49f, -0.24f, -0.42f, 0.44f, false) }
        };

        public static BardingBodyFit Of(string unitBlueprintGuid) => unitBlueprintGuid != null && ByUnit.TryGetValue(unitBlueprintGuid, out var fit) ? fit : null;

        private static PoseVector3 V(float x, float y, float z) => new PoseVector3(x, y, z);
        private static BardingBodyFit Fit(string anchor, PoseVector3 origin, PoseVector3 up, PoseVector3 forward, float saddle, float rear, float front, float middle, float belly, float chestTop, float chestBottom, float chestMiddle, bool ridge = true, bool bareback = false) =>
            new BardingBodyFit(anchor, origin, up, forward, saddle, new BardingCut(rear, front, middle, belly, chestTop, chestBottom, chestMiddle, ridge), bareback);
    }
}
