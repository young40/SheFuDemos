using Godot;
using Shefu.Runtime;

namespace Flower
{
    /// <summary>
    /// 直线飞行炮弹：每帧沿方向移动，命中目标或射线检测。
    /// </summary>
    public partial class EntityStraightProjectile : EntityProjectile
    {
        [Export] public float HitRadius { get; set; } = 0.4f;
        [Export] public EnumEntity HitEffect { get; set; } = EnumEntity.BulletHit;

        protected override void OnProjectileShow()
        {
            if (direction.LengthSquared() > 0.0001f)
            {
                GlobalRotation = new Vector3(0f, Mathf.Atan2(direction.X, direction.Z), 0f);
            }
        }

        protected override void TickProjectile(float delta)
        {
            Vector3 step = direction.Normalized() * Speed * delta;
            GlobalPosition += step;

            // 追踪目标时修正方向
            if (target != null && target.IsTargetable)
            {
                Vector3 toTarget = target.TargetPosition - GlobalPosition;
                if (toTarget.Length() <= HitRadius + 0.3f)
                {
                    DealDamage(target);
                    OnHit(GlobalPosition, HitEffect);
                    return;
                }

                direction = toTarget.Normalized();
                GlobalRotation = new Vector3(0f, Mathf.Atan2(direction.X, direction.Z), 0f);
            }

            // 射线检测敌人层
            PhysicsDirectSpaceState3D spaceState = GetWorld3D()?.DirectSpaceState;
            if (spaceState != null)
            {
                PhysicsRayQueryParameters3D query = PhysicsRayQueryParameters3D.Create(
                    GlobalPosition - step,
                    GlobalPosition,
                    Constant.PhysicsLayer.Enemies | Constant.PhysicsLayer.World | Constant.PhysicsLayer.Towers);
                Godot.Collections.Dictionary result = spaceState.IntersectRay(query);
                if (result.Count > 0)
                {
                    Vector3 hitPos = (Vector3)result["position"];
                    if (result["collider"].AsGodotObject() is Node collider)
                    {
                        EntityTargetable victim = EntityLogicEx.FindInAncestors<EntityTargetable>(collider);
                        if (victim != null && victim != target)
                        {
                            DealDamage(victim);
                        }
                        else if (target != null && target.IsTargetable)
                        {
                            DealDamage(target);
                        }
                    }

                    OnHit(hitPos, HitEffect);
                }
            }
        }
    }
}
