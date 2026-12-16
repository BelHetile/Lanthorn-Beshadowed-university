using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = System.Random;

namespace ARTD.Game
{
    [Serializable]
    public class PropEntry
    {
        public GameObject prefab;
        public float weight = 1f;
        [Tooltip("Small props may stand right next to the road")]
        public bool allowNearPath = true;
        public float minScale = 0.85f;
        public float maxScale = 1.2f;
    }

    public class BoardGenerator : MonoBehaviour
    {
        [SerializeField] BoardRuntime m_Runtime;
        [SerializeField] Transform m_Content;
        [SerializeField] bool m_GenerateOnAwake = true;

        [Header("Prefabs")]
        [SerializeField] GameObject[] m_GroundTiles;
        [SerializeField] GameObject[] m_PathTiles;
        [SerializeField] GameObject m_PadPrefab;
        [SerializeField] GameObject m_PortalPrefab;
        [SerializeField] GameObject m_CastlePrefab;
        [SerializeField] GameObject m_LanternPrefab;
        [SerializeField] PropEntry[] m_Props;

        [Header("Rules")]
        [SerializeField] int m_MinPathCells = 30;
        [SerializeField] int m_MaxPathCells = 38;
        [SerializeField] int m_PadCount = 15;
        [SerializeField, Range(0f, 1f)] float m_PropDensity = 0.5f;
        [SerializeField, Range(0f, 1f)] float m_LanternChance = 0.14f;

        const float TileTop = 0.0042f;
        const float RoadTop = 0.0048f;

        Transform m_Generated;

        void Awake()
        {
            if (m_GenerateOnAwake)
                Generate(Environment.TickCount);
        }

        public void Generate(int newSeed)
        {
            var rnd = new Random(newSeed);
            int n = LevelLayout.GridSize;
            float top = LevelLayout.GroundHeight;

            Clear();
            m_Generated = new GameObject("Generated").transform;
            m_Generated.SetParent(m_Content, false);

            var path = GeneratePath(rnd, n);
            var pathSet = new HashSet<Vector2Int>(path);
            var start = path[0];
            var end = path[^1];

            var reserved = new HashSet<Vector2Int>();
            foreach (var c in new[] { start, end })
                for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                    reserved.Add(new Vector2Int(c.x + dx, c.y + dy));

            var tiles = Child("Tiles");
            for (int x = 0; x < n; x++)
            for (int y = 0; y < n; y++)
            {
                var cell = new Vector2Int(x, y);
                var set = pathSet.Contains(cell) ? m_PathTiles : m_GroundTiles;
                if (set == null || set.Length == 0) continue;
                var prefab = set[rnd.Next(set.Length)];
                Spawn(prefab, tiles, LevelLayout.CellToLocal(cell, top), Quaternion.Euler(0f, 90f * rnd.Next(4), 0f), 1f);
            }

            var corners = new List<Vector2Int> { path[0] };
            for (int i = 1; i < path.Count - 1; i++)
                if (path[i] - path[i - 1] != path[i + 1] - path[i])
                    corners.Add(path[i]);
            corners.Add(end);
            var waypoints = corners.Select(c => LevelLayout.CellToLocal(c, top + RoadTop)).ToArray();

            var portal = Spawn(m_PortalPrefab, m_Generated, LevelLayout.CellToLocal(start, top + TileTop),
                Quaternion.LookRotation(waypoints[1] - waypoints[0], Vector3.up), 1f);
            var castle = Spawn(m_CastlePrefab, m_Generated, LevelLayout.CellToLocal(end, top + TileTop),
                Quaternion.LookRotation(waypoints[^2] - waypoints[^1], Vector3.up), 1f);
            waypoints[^1] = Vector3.Lerp(waypoints[^1], waypoints[^2], 0.3f / Mathf.Max(1, (corners[^1] - corners[^2]).magnitude));

            var padCells = ChoosePads(rnd, n, pathSet, reserved);
            var pads = new List<BuildPad>();
            var padRoot = Child("Pads");
            foreach (var c in padCells)
            {
                var go = Spawn(m_PadPrefab, padRoot, LevelLayout.CellToLocal(c, top + TileTop), Quaternion.Euler(0f, 30f * rnd.Next(12), 0f), 1f);
                go.name = $"Pad {c.x},{c.y}";
                pads.Add(go.GetComponent<BuildPad>());
            }

            var props = Child("Props");
            var padSet = new HashSet<Vector2Int>(padCells);
            for (int x = 0; x < n; x++)
            for (int y = 0; y < n; y++)
            {
                var cell = new Vector2Int(x, y);
                if (pathSet.Contains(cell) || padSet.Contains(cell) || reserved.Contains(cell))
                    continue;
                bool nearRoad = Neighbors4(cell).Any(pathSet.Contains);

                if (nearRoad && m_LanternPrefab != null && rnd.NextDouble() < m_LanternChance)
                {
                    var road = Neighbors4(cell).First(pathSet.Contains);
                    var toRoad = LevelLayout.CellToLocal(road) - LevelLayout.CellToLocal(cell);
                    Spawn(m_LanternPrefab, props, LevelLayout.CellToLocal(cell, top + TileTop) + toRoad * 0.38f,
                        Quaternion.LookRotation(toRoad, Vector3.up), 1f);
                    continue;
                }

                if (rnd.NextDouble() > m_PropDensity)
                    continue;
                var entry = PickProp(rnd, nearRoad);
                if (entry == null)
                    continue;
                var jitter = new Vector3((float)(rnd.NextDouble() * 2 - 1), 0f, (float)(rnd.NextDouble() * 2 - 1)) * (LevelLayout.CellSize * 0.18f);
                float scale = Mathf.Lerp(entry.minScale, entry.maxScale, (float)rnd.NextDouble());
                Spawn(entry.prefab, props, LevelLayout.CellToLocal(cell, top + TileTop) + jitter, Quaternion.Euler(0f, (float)rnd.NextDouble() * 360f, 0f), scale);
            }

            if (m_Runtime != null)
                m_Runtime.SetLayout(waypoints, pads.ToArray(), castle.transform, portal.transform);
        }

        void Clear()
        {
            if (m_Content == null)
                m_Content = transform;
            var old = m_Content.Find("Generated");
            while (old != null)
            {
                old.name = "Generated (old)";
                old.gameObject.SetActive(false);
                if (Application.isPlaying) Destroy(old.gameObject);
                else DestroyImmediate(old.gameObject);
                old = m_Content.Find("Generated");
            }
        }

        Transform Child(string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(m_Generated, false);
            return t;
        }

        static GameObject Spawn(GameObject prefab, Transform parent, Vector3 localPos, Quaternion localRot, float scale)
        {
            var go = Instantiate(prefab, parent);
            go.name = prefab.name;
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = Vector3.one * scale;
            return go;
        }

        PropEntry PickProp(Random rnd, bool nearRoad)
        {
            var options = m_Props.Where(p => p.prefab != null && (!nearRoad || p.allowNearPath)).ToArray();
            float total = options.Sum(p => p.weight);
            if (total <= 0f) return null;
            double r = rnd.NextDouble() * total;
            foreach (var p in options)
            {
                r -= p.weight;
                if (r <= 0) return p;
            }
            return options[^1];
        }

        static readonly Vector2Int[] s_Dirs = { Vector2Int.left, Vector2Int.right, Vector2Int.down, Vector2Int.up };

        static IEnumerable<Vector2Int> Neighbors4(Vector2Int c)
        {
            foreach (var d in s_Dirs)
                yield return c + d;
        }

        List<Vector2Int> GeneratePath(Random rnd, int n)
        {
            for (int attempt = 0; attempt < 400; attempt++)
            {
                var start = new Vector2Int(rnd.Next(1, n - 1), n - 1);
                var path = new List<Vector2Int> { start };
                var set = new HashSet<Vector2Int> { start };
                int budget = 6000;
                if (Extend(rnd, n, path, set, ref budget))
                    return path;
            }

            var cells = new List<Vector2Int>();
            var c = LevelLayout.PathCorners;
            for (int i = 0; i < c.Length - 1; i++)
            {
                var step = new Vector2Int(Math.Sign(c[i + 1].x - c[i].x), Math.Sign(c[i + 1].y - c[i].y));
                for (var p = c[i]; p != c[i + 1]; p += step) cells.Add(p);
            }
            cells.Add(c[^1]);
            return cells;
        }

        bool Extend(Random rnd, int n, List<Vector2Int> path, HashSet<Vector2Int> set, ref int budget)
        {
            if (--budget < 0)
                return false;
            var cur = path[^1];
            if (cur.y == 0)
                return path.Count >= m_MinPathCells && cur.x > 0 && cur.x < n - 1;
            if (path.Count >= m_MaxPathCells)
                return false;

            var order = new List<(Vector2Int dir, double key)>();
            foreach (var d in s_Dirs)
            {
                double w = d == Vector2Int.down ? 1.0 : d == Vector2Int.up ? 0.3 : 1.7;
                order.Add((d, Math.Pow(rnd.NextDouble(), 1.0 / w)));
            }
            order.Sort((a, b) => b.key.CompareTo(a.key));

            foreach (var (d, _) in order)
            {
                var next = cur + d;
                if (next.x < 0 || next.x >= n || next.y < 0 || next.y >= n) continue;
                if (set.Contains(next)) continue;
                if (next.y == 0 && path.Count + 1 < m_MinPathCells) continue;
                if (next.y == n - 1 && d != Vector2Int.left && d != Vector2Int.right) continue;
                bool touches = false;
                foreach (var nb in Neighbors4(next))
                    if (nb != cur && set.Contains(nb)) { touches = true; break; }
                if (touches) continue;

                path.Add(next);
                set.Add(next);
                if (Extend(rnd, n, path, set, ref budget))
                    return true;
                path.RemoveAt(path.Count - 1);
                set.Remove(next);
            }
            return false;
        }

        List<Vector2Int> ChoosePads(Random rnd, int n, HashSet<Vector2Int> pathSet, HashSet<Vector2Int> reserved)
        {
            const float coverRadius = 2.2f;
            var candidates = new List<(Vector2Int cell, double score)>();
            for (int x = 0; x < n; x++)
            for (int y = 0; y < n; y++)
            {
                var c = new Vector2Int(x, y);
                if (pathSet.Contains(c) || reserved.Contains(c)) continue;
                bool nearRoad = false;
                for (int dx = -1; dx <= 1 && !nearRoad; dx++)
                for (int dy = -1; dy <= 1 && !nearRoad; dy++)
                    nearRoad = pathSet.Contains(new Vector2Int(x + dx, y + dy));
                if (!nearRoad) continue;
                int cover = pathSet.Count(p => (p - c).sqrMagnitude <= coverRadius * coverRadius);
                candidates.Add((c, cover + rnd.NextDouble() * 1.5));
            }

            var chosen = new List<Vector2Int>();
            foreach (var (cell, _) in candidates.OrderByDescending(c => c.score))
            {
                if (chosen.Count >= m_PadCount) break;
                if (chosen.Any(p => Mathf.Abs(p.x - cell.x) + Mathf.Abs(p.y - cell.y) <= 1)) continue;
                chosen.Add(cell);
            }
            return chosen;
        }
    }
}
