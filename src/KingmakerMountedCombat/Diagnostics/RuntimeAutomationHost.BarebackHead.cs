using System;
using System.Collections.Generic;
using System.Linq;
using KingmakerMountedCombat.Domain;
using Kingmaker.EntitySystem.Entities;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerMountedCombat.Diagnostics
{
    // Stock companion seat evidence: the animal's drawn head and antlers against the rider's drawn body, face against face.
    internal sealed partial class RuntimeAutomationHost
    {
        // Under this the gap itself is recorded, beyond it only that nothing is nearer (world metres).
        private const float PlanHeadReach = 0.05f;
        // Only what lies this near the line from the rider's hips to their head is compared, the arms with it, and only above the lap: the neck may touch a knee.
        private const float PlanHeadZone = 0.80f, PlanHeadLap = 0.15f;

        // skin, hips and head in the mount root's frame. Every drawn skinned mesh of the rider counts, whatever moves it: body, hair, clothes, pack.
        // Rigid things in the hands do not. touching: triangles of the head that cross one of the rider's; gap: the nearest, null beyond PlanHeadReach.
        // line: how near a face of the head, not only its corners, comes to that line; null beyond PlanHeadZone.
        private static JObject PlanHeadContact(UnitEntityData rider, UnitEntityData mount, PlanSurface skin, Vector3 hips, Vector3 head)
        {
            var result = new JObject { ["headTriangles"] = 0, ["riderTriangles"] = 0, ["unread"] = 0, ["touching"] = 0, ["gap"] = null, ["part"] = null, ["at"] = null, ["line"] = null };
            try
            {
                var root = mount.View.transform; var low = root.TransformPoint(hips); var high = root.TransformPoint(head); var up = high - low;
                Func<Vector3[], PoseVector3[]> pose = corners => corners.Select(corner => new PoseVector3(corner.x, corner.y, corner.z)).ToArray();
                var axis = pose(new[] { low, high, high }); var line = float.MaxValue;
                // A face can pass nearer than its corners, by less than its longest edge.
                Func<Vector3[], float> toLine = corners =>
                {
                    var nearest = corners.Min(corner => PlanSegmentDistance(corner, low, high)); var edge = Math.Max((corners[0] - corners[1]).magnitude, Math.Max((corners[1] - corners[2]).magnitude, (corners[2] - corners[0]).magnitude));
                    return nearest - edge >= PlanHeadZone ? nearest : TriangleGap.Between(axis, pose(corners));
                };
                var tines = new List<Vector3[]>();
                for (var index = 0; index + 2 < skin.Triangles.Length; index += 3)
                {
                    int a = skin.Triangles[index], b = skin.Triangles[index + 1], c = skin.Triangles[index + 2];
                    if ((skin.Head[a] ? 1 : 0) + (skin.Head[b] ? 1 : 0) + (skin.Head[c] ? 1 : 0) < 2) continue;
                    var corners = new[] { root.TransformPoint(skin.Points[a]), root.TransformPoint(skin.Points[b]), root.TransformPoint(skin.Points[c]) };
                    var apart = toLine(corners); if (apart >= PlanHeadZone) continue;
                    line = Math.Min(line, apart); tines.Add(corners);
                }
                result["headTriangles"] = tines.Count;
                if (tines.Count == 0) return result;
                result["line"] = Math.Round(line, 4);
                var reach = Vector3.one * PlanHeadReach; Vector3 least = tines[0][0], most = least;
                foreach (var corner in tines.SelectMany(tine => tine)) { least = Vector3.Min(least, corner); most = Vector3.Max(most, corner); }
                least -= reach; most += reach;
                var boxes = tines.Select(tine => new[] { Vector3.Min(tine[0], Vector3.Min(tine[1], tine[2])) - reach, Vector3.Max(tine[0], Vector3.Max(tine[1], tine[2])) + reach }).ToArray();
                var tinePoses = tines.Select(pose).ToArray(); var touched = new HashSet<int>();
                int compared = 0, unread = 0; var gap = float.MaxValue;
                foreach (var renderer in rider.View.GetComponentsInChildren<SkinnedMeshRenderer>(false).Where(value => value.enabled && value.sharedMesh != null))
                {
                    var mesh = new Mesh();
                    try
                    {
                        renderer.BakeMesh(mesh);
                        var toWorld = Matrix4x4.TRS(renderer.transform.position, renderer.transform.rotation, Vector3.one);
                        var points = mesh.vertices.Select(vertex => toWorld.MultiplyPoint3x4(vertex)).ToArray(); var triangles = mesh.triangles;
                        if (points.Length == 0 || triangles.Length == 0) { unread++; continue; }
                        for (var index = 0; index + 2 < triangles.Length; index += 3)
                        {
                            var corners = new[] { points[triangles[index]], points[triangles[index + 1]], points[triangles[index + 2]] };
                            var middle = (corners[0] + corners[1] + corners[2]) / 3f;
                            if (corners.All(corner => Vector3.Dot(corner - low, up) < PlanHeadLap * up.sqrMagnitude)) continue;
                            compared++;
                            Vector3 from = Vector3.Min(corners[0], Vector3.Min(corners[1], corners[2])), to = Vector3.Max(corners[0], Vector3.Max(corners[1], corners[2]));
                            if (PlanApart(from, to, least, most)) continue;
                            // Only its part above the lap.
                            PoseVector3[][] body = null;
                            for (var tine = 0; tine < boxes.Length; tine++)
                            {
                                if (PlanApart(from, to, boxes[tine][0], boxes[tine][1])) continue;
                                if (body == null) body = TriangleGap.Above(pose(corners), axis[0], axis[1] - axis[0], PlanHeadLap * up.sqrMagnitude);
                                if (body.Length == 0) break;
                                var distance = body.Min(part => TriangleGap.Between(tinePoses[tine], part));
                                if (distance <= 0f) touched.Add(tine);
                                if (distance >= gap) continue;
                                gap = distance; result["part"] = renderer.name; result["at"] = PlanVector(root.InverseTransformPoint(middle));
                            }
                        }
                    }
                    catch (Exception) { unread++; }
                    finally { UnityEngine.Object.Destroy(mesh); }
                }
                result["riderTriangles"] = compared; result["unread"] = unread; result["touching"] = touched.Count;
                if (gap <= PlanHeadReach) result["gap"] = Math.Round(gap, 4);
            }
            catch (Exception error) { result["fault"] = error.GetType().Name + ": " + error.Message; }
            return result;
        }

        private static bool PlanApart(Vector3 from, Vector3 to, Vector3 least, Vector3 most) =>
            to.x < least.x || to.y < least.y || to.z < least.z || from.x > most.x || from.y > most.y || from.z > most.z;
    }
}
