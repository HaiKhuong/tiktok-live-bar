using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace TikTokLiveGame
{
    public enum MapZoneType : byte
    {
        Walkable = 0,
        Elevated = 1,
        Slope = 2,
        Blocked = 3
    }

    [Serializable]
    internal sealed class MapZonesSaveData
    {
        public int cols;
        public int rows;
        public byte[] zones;
        public float[] elevations;
    }

    /// <summary>
    /// Lightweight 2D navigation & elevation grid for DragonMapBuilder.
    /// Zero per-frame allocations; supports 200+ dragons simultaneously.
    /// </summary>
    public sealed class DragonMapTerrain
    {
        public const int DefaultCols = 64;
        public const int DefaultRows = 36;
        private const string ZonesFileName = "map_zones.json";

        public int Cols { get; }
        public int Rows { get; }
        public Rect WorldBounds { get; }
        public float CellWidth { get; }
        public float CellHeight { get; }

        private readonly byte[] zones;
        private readonly float[] elevations;
        private readonly List<int> walkableCellIndices = new();

        // Reusable A* buffers (zero GC per path query)
        private readonly float[] gScore;
        private readonly float[] fScore;
        private readonly int[] cameFrom;
        private readonly byte[] state; // 0=unvisited, 1=open, 2=closed
        private readonly List<int> openList = new(256);
        private readonly List<int> rawPathCells = new(128);

        private static readonly int[] NeighborDx = { 1, -1, 0, 0, 1, 1, -1, -1 };
        private static readonly int[] NeighborDy = { 0, 0, 1, -1, 1, -1, 1, -1 };
        private static readonly float[] NeighborCost = { 1f, 1f, 1f, 1f, 1.4142f, 1.4142f, 1.4142f, 1.4142f };

        public DragonMapTerrain(Rect worldBounds, int cols = DefaultCols, int rows = DefaultRows)
        {
            WorldBounds = worldBounds;
            Cols = Mathf.Max(8, cols);
            Rows = Mathf.Max(8, rows);
            CellWidth = worldBounds.width / Cols;
            CellHeight = worldBounds.height / Rows;

            int total = Cols * Rows;
            zones = new byte[total];
            elevations = new float[total];
            gScore = new float[total];
            fScore = new float[total];
            cameFrom = new int[total];
            state = new byte[total];

            if (!TryLoadFromJson())
                BuildDefaultZones();

            RebuildWalkableCache();
        }

        public static string GetZonesFilePath() =>
            Path.Combine(Application.streamingAssetsPath, "Map", ZonesFileName);

        public void BuildDefaultZones()
        {
            // Default: block top 20% HUD area & 1-cell outer border; rest is walkable ground.
            int hudBlockRows = Mathf.CeilToInt(Rows * 0.20f);
            for (int r = 0; r < Rows; r++)
            {
                for (int c = 0; c < Cols; c++)
                {
                    int idx = r * Cols + c;
                    bool isBorder = c == 0 || c == Cols - 1 || r == 0 || r >= Rows - hudBlockRows;
                    zones[idx] = (byte)(isBorder ? MapZoneType.Blocked : MapZoneType.Walkable);
                    elevations[idx] = 0f;
                }
            }
            RebuildWalkableCache();
        }

        public bool TryLoadFromJson()
        {
            string path = GetZonesFilePath();
            if (!File.Exists(path)) return false;

            try
            {
                string json = File.ReadAllText(path);
                MapZonesSaveData data = JsonUtility.FromJson<MapZonesSaveData>(json);
                if (data == null || data.cols != Cols || data.rows != Rows ||
                    data.zones == null || data.zones.Length != Cols * Rows)
                    return false;

                Array.Copy(data.zones, zones, zones.Length);
                if (data.elevations != null && data.elevations.Length == elevations.Length)
                    Array.Copy(data.elevations, elevations, elevations.Length);
                else
                    Array.Clear(elevations, 0, elevations.Length);

                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[DragonMapTerrain] Failed to load {ZonesFileName}: {ex.Message}");
                return false;
            }
        }

        public void SaveToJson()
        {
            string path = GetZonesFilePath();
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            MapZonesSaveData data = new()
            {
                cols = Cols,
                rows = Rows,
                zones = zones,
                elevations = elevations
            };
            File.WriteAllText(path, JsonUtility.ToJson(data, false));
            RebuildWalkableCache();
        }

        public void RebuildWalkableCache()
        {
            walkableCellIndices.Clear();
            int total = Cols * Rows;
            for (int i = 0; i < total; i++)
            {
                if (zones[i] != (byte)MapZoneType.Blocked)
                    walkableCellIndices.Add(i);
            }
        }

        public bool WorldToCell(Vector2 worldPos, out int col, out int row)
        {
            float nx = (worldPos.x - WorldBounds.xMin) / Mathf.Max(0.0001f, CellWidth);
            float ny = (worldPos.y - WorldBounds.yMin) / Mathf.Max(0.0001f, CellHeight);
            col = Mathf.FloorToInt(nx);
            row = Mathf.FloorToInt(ny);
            bool inBounds = col >= 0 && col < Cols && row >= 0 && row < Rows;
            col = Mathf.Clamp(col, 0, Cols - 1);
            row = Mathf.Clamp(row, 0, Rows - 1);
            return inBounds;
        }

        public Vector2 CellToWorldCenter(int col, int row) => new(
            WorldBounds.xMin + (col + 0.5f) * CellWidth,
            WorldBounds.yMin + (row + 0.5f) * CellHeight);

        public MapZoneType GetZone(int col, int row)
        {
            col = Mathf.Clamp(col, 0, Cols - 1);
            row = Mathf.Clamp(row, 0, Rows - 1);
            return (MapZoneType)zones[row * Cols + col];
        }

        public float GetCellElevation(int col, int row)
        {
            col = Mathf.Clamp(col, 0, Cols - 1);
            row = Mathf.Clamp(row, 0, Rows - 1);
            return elevations[row * Cols + col];
        }

        public void SetCell(int col, int row, MapZoneType zone, float elevation)
        {
            if (col < 0 || col >= Cols || row < 0 || row >= Rows) return;
            int idx = row * Cols + col;
            zones[idx] = (byte)zone;
            elevations[idx] = zone == MapZoneType.Walkable || zone == MapZoneType.Blocked ? 0f : elevation;
        }

        public bool IsWalkable(Vector2 worldPos)
        {
            if (!WorldToCell(worldPos, out int col, out int row))
                return false;
            return zones[row * Cols + col] != (byte)MapZoneType.Blocked;
        }

        /// <summary>Smooth bilinear elevation sampling across neighboring non-blocked cells.</summary>
        public float SampleElevation(Vector2 worldPos)
        {
            float gx = (worldPos.x - WorldBounds.xMin) / Mathf.Max(0.0001f, CellWidth) - 0.5f;
            float gy = (worldPos.y - WorldBounds.yMin) / Mathf.Max(0.0001f, CellHeight) - 0.5f;

            int c0 = Mathf.Clamp(Mathf.FloorToInt(gx), 0, Cols - 1);
            int r0 = Mathf.Clamp(Mathf.FloorToInt(gy), 0, Rows - 1);
            int c1 = Mathf.Clamp(c0 + 1, 0, Cols - 1);
            int r1 = Mathf.Clamp(r0 + 1, 0, Rows - 1);

            float tx = Mathf.Clamp01(gx - c0);
            float ty = Mathf.Clamp01(gy - r0);

            float e00 = elevations[r0 * Cols + c0];
            float e10 = elevations[r0 * Cols + c1];
            float e01 = elevations[r1 * Cols + c0];
            float e11 = elevations[r1 * Cols + c1];

            float e0 = Mathf.Lerp(e00, e10, tx);
            float e1 = Mathf.Lerp(e01, e11, tx);
            return Mathf.Lerp(e0, e1, ty);
        }

        public Vector2 ClampAndPushOutOfBlocked(Vector2 worldPos)
        {
            float clampedX = Mathf.Clamp(worldPos.x, WorldBounds.xMin + CellWidth * 0.5f, WorldBounds.xMax - CellWidth * 0.5f);
            float clampedY = Mathf.Clamp(worldPos.y, WorldBounds.yMin + CellHeight * 0.5f, WorldBounds.yMax - CellHeight * 0.5f);
            Vector2 p = new(clampedX, clampedY);

            WorldToCell(p, out int col, out int row);
            if (zones[row * Cols + col] != (byte)MapZoneType.Blocked)
                return p;

            // Spiral search for nearest walkable cell within 6 cells
            float bestDistSq = float.MaxValue;
            Vector2 bestCenter = p;
            bool found = false;
            const int maxRadius = 6;
            for (int dr = -maxRadius; dr <= maxRadius; dr++)
            {
                int nr = row + dr;
                if (nr < 0 || nr >= Rows) continue;
                for (int dc = -maxRadius; dc <= maxRadius; dc++)
                {
                    int nc = col + dc;
                    if (nc < 0 || nc >= Cols) continue;
                    if (zones[nr * Cols + nc] == (byte)MapZoneType.Blocked) continue;

                    Vector2 center = CellToWorldCenter(nc, nr);
                    float dSq = (center - p).sqrMagnitude;
                    if (dSq < bestDistSq)
                    {
                        bestDistSq = dSq;
                        bestCenter = center;
                        found = true;
                    }
                }
            }
            return found ? bestCenter : p;
        }

        public bool GetRandomWalkablePosition(out Vector2 worldPos)
        {
            if (walkableCellIndices.Count == 0)
            {
                worldPos = WorldBounds.center;
                return false;
            }
            int idx = walkableCellIndices[UnityEngine.Random.Range(0, walkableCellIndices.Count)];
            int row = idx / Cols;
            int col = idx % Cols;
            Vector2 center = CellToWorldCenter(col, row);
            worldPos = new Vector2(
                center.x + UnityEngine.Random.Range(-CellWidth * 0.35f, CellWidth * 0.35f),
                center.y + UnityEngine.Random.Range(-CellHeight * 0.35f, CellHeight * 0.35f));
            return true;
        }

        public bool HasLineOfSight(Vector2 a, Vector2 b)
        {
            float dist = Vector2.Distance(a, b);
            int steps = Mathf.Clamp(Mathf.CeilToInt(dist / (Mathf.Min(CellWidth, CellHeight) * 0.45f)), 1, 64);
            for (int i = 1; i <= steps; i++)
            {
                Vector2 sample = Vector2.Lerp(a, b, i / (float)steps);
                if (!IsWalkable(sample)) return false;
            }
            return true;
        }

        public bool FindPath(Vector2 startWorld, Vector2 goalWorld, List<Vector2> outWaypoints)
        {
            outWaypoints.Clear();
            if (HasLineOfSight(startWorld, goalWorld))
            {
                outWaypoints.Add(goalWorld);
                return true;
            }

            Vector2 safeStart = ClampAndPushOutOfBlocked(startWorld);
            Vector2 safeGoal = ClampAndPushOutOfBlocked(goalWorld);
            WorldToCell(safeStart, out int sc, out int sr);
            WorldToCell(safeGoal, out int gc, out int gr);

            int startIdx = sr * Cols + sc;
            int goalIdx = gr * Cols + gc;
            if (startIdx == goalIdx)
            {
                outWaypoints.Add(safeGoal);
                return true;
            }

            Array.Clear(state, 0, state.Length);
            openList.Clear();

            gScore[startIdx] = 0f;
            fScore[startIdx] = Heuristic(sc, sr, gc, gr);
            cameFrom[startIdx] = -1;
            state[startIdx] = 1;
            openList.Add(startIdx);

            const int maxIterations = 600;
            int iterations = 0;

            while (openList.Count > 0 && iterations++ < maxIterations)
            {
                int bestOpenIdx = 0;
                int current = openList[0];
                float bestF = fScore[current];
                for (int i = 1; i < openList.Count; i++)
                {
                    int node = openList[i];
                    if (fScore[node] < bestF)
                    {
                        bestF = fScore[node];
                        current = node;
                        bestOpenIdx = i;
                    }
                }

                if (current == goalIdx)
                {
                    ReconstructWaypoints(current, safeGoal, outWaypoints);
                    return true;
                }

                int lastIdx = openList.Count - 1;
                openList[bestOpenIdx] = openList[lastIdx];
                openList.RemoveAt(lastIdx);
                state[current] = 2;

                int cc = current % Cols;
                int cr = current / Cols;

                for (int n = 0; n < 8; n++)
                {
                    int nc = cc + NeighborDx[n];
                    int nr = cr + NeighborDy[n];
                    if (nc < 0 || nc >= Cols || nr < 0 || nr >= Rows) continue;

                    int nIdx = nr * Cols + nc;
                    if (state[nIdx] == 2 || zones[nIdx] == (byte)MapZoneType.Blocked) continue;

                    // Prevent corner cutting on diagonal moves
                    if (n >= 4)
                    {
                        if (zones[cr * Cols + nc] == (byte)MapZoneType.Blocked ||
                            zones[nr * Cols + cc] == (byte)MapZoneType.Blocked)
                            continue;
                    }

                    float tentativeG = gScore[current] + NeighborCost[n];
                    if (state[nIdx] == 0 || tentativeG < gScore[nIdx])
                    {
                        cameFrom[nIdx] = current;
                        gScore[nIdx] = tentativeG;
                        fScore[nIdx] = tentativeG + Heuristic(nc, nr, gc, gr);
                        if (state[nIdx] == 0)
                        {
                            state[nIdx] = 1;
                            openList.Add(nIdx);
                        }
                    }
                }
            }

            outWaypoints.Add(safeGoal);
            return false;
        }

        private void ReconstructWaypoints(int goalIdx, Vector2 exactGoal, List<Vector2> outWaypoints)
        {
            rawPathCells.Clear();
            int cur = goalIdx;
            while (cur >= 0)
            {
                rawPathCells.Add(cur);
                cur = cameFrom[cur];
            }

            // Skip start cell (last element); sample thinned waypoints from start -> goal
            int count = rawPathCells.Count;
            for (int i = count - 2; i >= 1; i -= 2)
            {
                int cell = rawPathCells[i];
                outWaypoints.Add(CellToWorldCenter(cell % Cols, cell / Cols));
            }
            outWaypoints.Add(exactGoal);
        }

        private static float Heuristic(int c0, int r0, int c1, int r1)
        {
            int dx = Mathf.Abs(c1 - c0);
            int dy = Mathf.Abs(r1 - r0);
            return (dx + dy) + (1.4142f - 2f) * Mathf.Min(dx, dy);
        }
    }
}
