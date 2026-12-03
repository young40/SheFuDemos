using Godot;
using Shefu.Runtime;
using Flower.Data;

namespace Flower
{
    /// <summary>
    /// 炮弹实体基类。
    /// 支持 userData：EntityDataProjectile 或 ProjectileLaunchContext。
    /// </summary>
    public abstract partial class EntityProjectile : Entity
    {
        [Export] public float Speed { get; set; } = 20f;
        [Export] public float MaxLifetime { get; set; } = 5f;

        protected ProjectileData projectileData;
        protected EntityTargetable target;
        protected Vector3 direction;
        protected float lifetime;
        protected bool isDead;

        public ProjectileData ProjectileData => projectileData;
        public EntityTargetable Target => target;
        public Vector3 Direction => direction;

        public override void OnShow(object userData)
        {
            base.OnShow(userData);

            isDead = false;
            lifetime = 0f;

            if (userData is ProjectileLaunchContext ctx)
            {
                projectileData = ctx.ProjectileData?.ProjectileData;
                target = ctx.Target;
                direction = ctx.ProjectileData?.Direction ?? Vector3.Forward;
                GlobalPosition = ctx.Position;
                Quaternion = ctx.Rotation;
                OnLaunchContext(ctx);
            }
            else if (userData is EntityDataProjectile projData)
            {
                projectileData = projData.ProjectileData;
                direction = projData.Direction;
                target = null;
                OnLaunchContext(null);
            }
            else
            {
                Log.Warning("EntityProjectile userData type unexpected: {0}", userData?.GetType().Name ?? "null");
            }

            if (direction.LengthSquared() < 0.0001f)
            {
                direction = Vector3.Forward;
            }

            OnProjectileShow();
        }

        /// <summary>
        /// 子类扩展上下文处理。
        /// </summary>
        protected virtual void OnLaunchContext(ProjectileLaunchContext context)
        {
        }

        protected abstract void OnProjectileShow();

        public override void OnUpdate(float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(elapseSeconds, realElapseSeconds);

            if (isDead)
            {
                return;
            }

            lifetime += elapseSeconds;
            if (lifetime >= MaxLifetime)
            {
                OnExpire();
                return;
            }

            TickProjectile(elapseSeconds);
        }

        protected abstract void TickProjectile(float delta);

        /// <summary>
        /// 对目标造成伤害。
        /// </summary>
        protected virtual void DealDamage(EntityTargetable victim)
        {
            if (victim == null || projectileData == null)
            {
                return;
            }

            float damage = projectileData.Damage;

            if (victim is EntityEnemy enemy)
            {
                enemy.TakeDamage(damage);
            }
            else if (victim is EntityTowerBase tower)
            {
                tower.TakeDamage(damage);
            }

            // 溅射
            if (projectileData.SplashRange > 0f && projectileData.SplashDamage > 0f)
            {
                ApplySplash(GlobalPosition, projectileData.SplashRange, projectileData.SplashDamage, victim);
            }
        }

        protected virtual void ApplySplash(Vector3 center, float range, float damage, EntityTargetable exclude)
        {
            Godot.Collections.Array<Godot.Collections.Dictionary> hits = EntityLogicEx.OverlapSphere(
                this, center, range, Constant.PhysicsLayer.Enemies);

            foreach (Godot.Collections.Dictionary hit in hits)
            {
                if (hit.Count == 0 || hit["collider"].AsGodotObject() is not Node collider)
                {
                    continue;
                }

                EntityEnemy enemy = EntityLogicEx.FindInAncestors<EntityEnemy>(collider);
                if (enemy == null || enemy == exclude || enemy.IsDeath)
                {
                    continue;
                }

                enemy.TakeDamage(damage);
            }
        }

        protected virtual void OnExpire()
        {
            if (isDead)
            {
                return;
            }

            isDead = true;
            GameEntry.Event.FireNow(this, HideEntityInLevelEventArgs.Create(Id));
        }

        /// <summary>
        /// 命中后隐藏并播特效。
        /// </summary>
        protected virtual void OnHit(Vector3 hitPosition, EnumEntity hitEffect = EnumEntity.None)
        {
            if (isDead)
            {
                return;
            }

            if (hitEffect != EnumEntity.None)
            {
                GameEntry.Event.FireNow(this, ShowEntityInLevelEventArgs.Create(
                    (int)hitEffect,
                    typeof(EntityParticleAutoHide),
                    null,
                    EntityData.Create(hitPosition, Quaternion.Identity)));
            }

            OnExpire();
        }
    }
}
