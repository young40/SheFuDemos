using Godot;
using Shefu.Runtime;

namespace Flower
{
    /// <summary>
    /// 摆动炮弹：直线前进叠加正弦横向摆动（用于等离子/特殊弹）。
    /// </summary>
    public partial class EntityWobblingProjectile : EntityProjectile
    {
        [Export] public float WobbleFrequency { get; set; } = 8f;
        [Export] public float WobbleAmplitude { get; set; } = 0.35f;
        [Export] public float HitRadius { get; set; } = 0.45f;
        [Export] public EnumEntity HitEffect { get; set; } = EnumEntity.LaserImpactPFX;

        private Vector3 baseDirection;
        private Vector3 sideAxis;
        private float phase;

        protected override void OnProjectileShow()
        {
            baseDirection = direction.Normalized();
            sideAxis = baseDirection.Cross(Vector3.Up);
            if (sideAxis.LengthSquared() < 0.0001f)
            {
                sideAxis = Vector3.Right;
            }
            else
            {
                sideAxis = sideAxis.Normalized();
            }

            phase = 0f;
        }

        protected override void TickProjectile(float delta)
        {
            phase += WobbleFrequency * delta;
            Vector3 wobble = sideAxis * (Mathf.Sin(phase) * WobbleAmplitude);
            Vector3 move = (baseDirection + wobble).Normalized() * Speed * delta;
            GlobalPosition += move;

            if (target != null && target.IsTargetable)
            {
                float dist = GlobalPosition.DistanceTo(target.TargetPosition);
                if (dist <= HitRadius)
                {
                    DealDamage(target);
                    OnHit(GlobalPosition, HitEffect);
                    return;
                }

                // 缓慢修正基方向
                Vector3 toTarget = (target.TargetPosition - GlobalPosition).Normalized();
                baseDirection = baseDirection.Slerp(toTarget, Mathf.Clamp(4f * delta, 0f, 1f)).Normalized();
                sideAxis = baseDirection.Cross(Vector3.Up);
                if (sideAxis.LengthSquared() > 0.0001f)
                {
                    sideAxis = sideAxis.Normalized();
                }
            }

            GlobalRotation = EntityLogicEx.LookRotationY(GlobalPosition, GlobalPosition + baseDirection);
        }
    }
}
