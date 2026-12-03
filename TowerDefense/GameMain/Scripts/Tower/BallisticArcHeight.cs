using Godot;

namespace Flower
{
    /// <summary>
    /// 弹道发射模式。
    /// </summary>
    public enum BallisticFireMode
    {
        /// <summary>按固定仰角发射。</summary>
        FixedAngle = 0,

        /// <summary>按目标距离自动抬高仰角。</summary>
        AutoArc = 1,

        /// <summary>锁定弧高（到目标的最高点高度）。</summary>
        LockedArcHeight = 2,
    }

    /// <summary>
    /// 弹道弧高：LockedArcHeight 模式下的最高点高度。
    /// </summary>
    public class BallisticArcHeight
    {
        public float Height { get; set; } = 4f;

        public BallisticArcHeight()
        {
        }

        public BallisticArcHeight(float height)
        {
            Height = height;
        }
    }
}
