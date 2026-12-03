using Godot;
using Shefu.Runtime;
using Flower.Data;

namespace Flower
{
    /// <summary>
    /// 命中扫描炮弹：瞬时直线检测，命中后播特效并隐藏。
    /// </summary>
    public partial class EntityHitscanProjectile : EntityProjectile
    {
        [Export] public float MaxDistance { get; set; } = 40f;
        [Export] public EnumEntity HitEffect { get; set; } = EnumEntity.LaserImpactPFX;

        protected override void OnProjectileShow()
        {
            // 立即结算
            FireHitscan();
        }

        protected override void TickProjectile(float delta)
        {
            // 已在 Show 时结算
        }

        private void FireHitscan()
        {
            Vector3 origin = GlobalPosition;
            Vector3 dir = direction.Normalized();
            Vector3 end = origin + dir * MaxDistance;

            PhysicsDirectSpaceState3D spaceState = GetWorld3D()?.DirectSpaceState;
            Vector3 hitPos = end;
            EntityTargetable victim = null;

            if (target != null && target.IsTargetable)
            {
                victim = target;
                hitPos = target.TargetPosition;
            }
            else if (spaceState != null)
            {
                PhysicsRayQueryParameters3D query = PhysicsRayQueryParameters3D.Create(
                    origin, end, Constant.PhysicsLayer.Enemies | Constant.PhysicsLayer.Towers);
                Godot.Collections.Dictionary result = spaceState.IntersectRay(query);
                if (result.Count > 0)
                {
                    hitPos = (Vector3)result["position"];
                    if (result["collider"].AsGodotObject() is Node collider)
                    {
                        victim = EntityLogicEx.FindInAncestors<EntityTargetable>(collider);
                    }
                }
            }

            if (victim != null)
            {
                DealDamage(victim);
            }

            OnHit(hitPos, HitEffect);
        }
    }
}
