using UnityEngine;

namespace ARTD.Game
{
    public static class LevelLayout
    {
        public const int GridSize = 10;
        public const float CellSize = 0.075f;
        public const float GroundHeight = 0.02f;

        public static readonly Vector2Int[] PathCorners =
        {
            new(0, 9), new(7, 9), new(7, 7), new(2, 7), new(2, 4), new(7, 4), new(7, 2), new(3, 2), new(3, 0),
        };

        public static Vector3 CellToLocal(Vector2Int cell, float height = GroundHeight)
        {
            float half = (GridSize - 1) * 0.5f;
            return new Vector3((cell.x - half) * CellSize, height, (cell.y - half) * CellSize);
        }
    }
}
