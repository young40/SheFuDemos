using Godot;

namespace Flower
{
    /// <summary>
    /// 菜单场景装饰：绕指定轴匀速旋转。
    /// </summary>
    public partial class Rotator : Node3D
    {
        [Export] public Vector3 Axis { get; set; } = Vector3.Up;
        [Export] public float DegreesPerSecond { get; set; } = 30f;

        public override void _Process(double delta)
        {
            if (DegreesPerSecond == 0f || Axis.LengthSquared() < 0.0001f)
            {
                return;
            }

            Rotate(Axis.Normalized(), Mathf.DegToRad(DegreesPerSecond) * (float)delta);
        }
    }
}
