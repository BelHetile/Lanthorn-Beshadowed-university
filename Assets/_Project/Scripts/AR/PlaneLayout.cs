using System.Collections.Generic;
using UnityEngine;

namespace ARTD.AR
{
    public static class PlaneLayout
    {
        public struct Plane
        {
            public Pose pose;
            public Vector3 normal;
            public Vector3 center;
            public float area;
            public Vector2[] boundary;
            public bool tracking;
            public bool subsumed;
        }

        public struct Result
        {
            public bool visible;
            public int cluster;
        }

        public const int MaxCluster = 63;

        public static float minArea = 0.03f;
        public static float coplanarDistance = 0.04f;
        public static float coplanarAngle = 12f;
        public static float containedFraction = 0.7f;

        struct Cluster { public Vector3 normal; public Vector3 point; public int id; }

        static readonly List<int> s_Order = new();
        static readonly List<Cluster> s_Clusters = new();

        public static void Solve(IReadOnlyList<Plane> planes, Result[] results)
        {
            s_Order.Clear();
            for (int i = 0; i < planes.Count; i++)
                s_Order.Add(i);
            s_Order.Sort((a, b) => planes[b].area.CompareTo(planes[a].area));
            s_Clusters.Clear();
            float cosAngle = Mathf.Cos(coplanarAngle * Mathf.Deg2Rad);

            for (int k = 0; k < s_Order.Count; k++)
            {
                int i = s_Order[k];
                var p = planes[i];
                results[i] = default;
                if (p.subsumed || !p.tracking)
                    continue;

                int cluster = -1;
                for (int c = 0; c < s_Clusters.Count; c++)
                {
                    var cl = s_Clusters[c];
                    if (Vector3.Dot(cl.normal, p.normal) >= cosAngle && Mathf.Abs(Vector3.Dot(p.center - cl.point, cl.normal)) <= coplanarDistance)
                    {
                        cluster = cl.id;
                        break;
                    }
                }
                if (cluster < 0)
                {
                    cluster = s_Clusters.Count % MaxCluster + 1;
                    s_Clusters.Add(new Cluster { normal = p.normal, point = p.center, id = cluster });
                }

                bool visible = p.area >= minArea;
                for (int m = 0; m < k && visible; m++)
                {
                    int j = s_Order[m];
                    if (results[j].visible && results[j].cluster == cluster && MostlyInside(p, planes[j]))
                        visible = false;
                }
                results[i] = new Result { visible = visible, cluster = cluster };
            }
        }

        public static bool MostlyInside(in Plane inner, in Plane outer)
        {
            if (outer.boundary == null || outer.boundary.Length < 3)
                return false;
            if (inner.boundary == null || inner.boundary.Length == 0)
                return Contains(outer, inner.center);
            int inside = 0;
            foreach (var b in inner.boundary)
                if (Contains(outer, inner.pose.position + inner.pose.rotation * new Vector3(b.x, 0f, b.y)))
                    inside++;
            return inside >= inner.boundary.Length * containedFraction;
        }

        public static bool Contains(in Plane plane, Vector3 world)
        {
            var local = Quaternion.Inverse(plane.pose.rotation) * (world - plane.pose.position);
            return PointInPolygon(new Vector2(local.x, local.z), plane.boundary);
        }

        public static bool PointInPolygon(Vector2 p, Vector2[] poly)
        {
            if (poly == null || poly.Length < 3)
                return false;
            bool inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                var a = poly[i];
                var b = poly[j];
                if ((a.y > p.y) != (b.y > p.y) && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x)
                    inside = !inside;
            }
            return inside;
        }

        public static float DistanceOutside(Vector2 local, Vector2 center, Vector2 extents)
        {
            float dx = Mathf.Max(0f, Mathf.Abs(local.x - center.x) - extents.x);
            float dy = Mathf.Max(0f, Mathf.Abs(local.y - center.y) - extents.y);
            return Mathf.Sqrt(dx * dx + dy * dy);
        }
    }
}
