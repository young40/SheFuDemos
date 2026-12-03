using Godot;

namespace Flower
{
    /// <summary>
    /// 整型二维向量（放置网格坐标）。
    /// </summary>
    public struct IntVector2 : System.IEquatable<IntVector2>
    {
        public int x;
        public int y;

        public static readonly IntVector2 zero = new IntVector2(0, 0);
        public static readonly IntVector2 one = new IntVector2(1, 1);

        public IntVector2(int x, int y)
        {
            this.x = x;
            this.y = y;
        }

        public bool Equals(IntVector2 other)
        {
            return x == other.x && y == other.y;
        }

        public override bool Equals(object obj)
        {
            return obj is IntVector2 other && Equals(other);
        }

        public override int GetHashCode()
        {
            return x * 397 ^ y;
        }

        public static bool operator ==(IntVector2 a, IntVector2 b) => a.Equals(b);
        public static bool operator !=(IntVector2 a, IntVector2 b) => !a.Equals(b);

        public override string ToString()
        {
            return string.Format("({0}, {1})", x, y);
        }
    }

    public enum TowerFitStatus : int
    {
        Fits = 0,
        Overlaps = 1,
        OutOfBounds = 2,
    }

    public interface IPlacementArea
    {
        TowerFitStatus GetTowerFitStatus(IntVector2 position, IntVector2 size);
        void Occupy(IntVector2 position, IntVector2 size);
        void Clear(IntVector2 position, IntVector2 size);
        Vector3 GridToWorldPosition(IntVector2 gridPosition, IntVector2 size);
        IntVector2 WorldToGridPosition(Vector3 worldPosition);
    }
}
