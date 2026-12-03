using Godot;

namespace Flower
{
    /// <summary>
    /// 特效挂点数据。
    /// </summary>
    public class EffectPointData
    {
        public Node3D Point { get; private set; }
        public float Time { get; private set; }
        public EnumAlignment Alignment { get; private set; }

        public EffectPointData(Node3D point, float time, EnumAlignment alignment)
        {
            Point = point;
            Time = time;
            Alignment = alignment;
        }
    }
}
