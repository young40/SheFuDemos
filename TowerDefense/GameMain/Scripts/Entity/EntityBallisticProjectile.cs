using Godot;
using Shefu.Runtime;
using Flower.Data;

namespace Flower
{
    /// <summary>
    /// 抛物线炮弹：按初速度积分重力。
    /// </summary>
    public partial class EntityBallisticProjectile : EntityProjectile
    {
        [Export] public float Gravity { get; set; } = Ballistics.DefaultGravity;
        [Export] public float HitRadius { get; set; } = 0.5f;
        [Export] public EnumEntity HitEffect { get; set; } = EnumEntity.RocketExplosionPfx;
        [Export] public EnumEntity TrailEffect { get; set; } = EnumEntity.RocketTrail;

        private Vector3 velocity;
        private BallisticFireMode fireMode;
        private float arcHeight;
        private Vector3 launchOrigin;
        private bool trailSpawned;

        protected override void OnLaunchContext(ProjectileLaunchContext context)
        {
            if (context != null)
            {
                fireMode = context.FireMode;
                arcHeight = context.ArcHeight;
            }
        }

        protected override void OnProjectileShow()
        {
            launchOrigin = GlobalPosition;
            trailSpawned = false;

            Vector3 aimPoint = target != null && target.IsTargetable
                ? target.TargetPosition
                : GlobalPosition + direction.Normalized() * 10f;

            if (!Ballistics.TryCalculateLaunchVelocity(
                    GlobalPosition, aimPoint, Gravity, fireMode, 45f, arcHeight,
                    out velocity, out _))
            {
                velocity = direction.Normalized() * Speed + Vector3.Up * (Speed * 0.5f);
            }

            SpawnTrail();
        }

        private void SpawnTrail()
        {
            if (trailSpawned || TrailEffect == EnumEntity.None)
            {
                return;
            }

            trailSpawned = true;
            GameEntry.Event.FireNow(this, ShowEntityInLevelEventArgs.Create(
                (int)TrailEffect,
                typeof(EntityParticle),
                (entity) =>
                {
                    // 附着到本弹
                    if (entity is EntityParticle particle)
                    {
                        particle.Follow(this, Vector3.Zero);
                    }
                },
                EntityData.Create(GlobalPosition, Quaternion.Identity)));
        }

        protected override void TickProjectile(float delta)
        {
            velocity += Vector3.Down * Gravity * delta;
            GlobalPosition += velocity * delta;

            // 面向速度方向
            if (velocity.LengthSquared() > 0.0001f)
            {
                Vector3 flat = new Vector3(velocity.X, 0f, velocity.Z);
                if (flat.LengthSquared() > 0.0001f)
                {
                    GlobalRotation = EntityLogicEx.LookRotationY(GlobalPosition, GlobalPosition + flat);
                }
            }

            // 命中目标
            if (target != null && target.IsTargetable)
            {
                if (GlobalPosition.DistanceTo(target.TargetPosition) <= HitRadius)
                {
                    DealDamage(target);
                    OnHit(GlobalPosition, HitEffect);
                    return;
                }
            }

            // 落地
            if (GlobalPosition.Y <= 0.05f)
            {
                GlobalPosition = new Vector3(GlobalPosition.X, 0f, GlobalPosition.Z);

                // 射线找附近敌人
                Godot.Collections.Array<Godot.Collections.Dictionary> hits = EntityLogicEx.OverlapSphere(
                    this, GlobalPosition, HitRadius, Constant.PhysicsLayer.Enemies);
                foreach (Godot.Collections.Dictionary hit in hits)
                {
                    if (hit.Count > 0 && hit["collider"].AsGodotObject() is Node collider)
                    {
                        EntityEnemy enemy = EntityLogicEx.FindInAncestors<EntityEnemy>(collider);
                        if (enemy != null && !enemy.IsDeath)
                        {
                            DealDamage(enemy);
                            break;
                        }
                    }
                }

                OnHit(GlobalPosition, HitEffect);
            }
        }
    }
}
