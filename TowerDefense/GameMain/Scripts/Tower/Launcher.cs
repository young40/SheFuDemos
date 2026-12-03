using Godot;
using Shefu.Runtime;
using Shefu;
using Flower.Data;

namespace Flower
{
    /// <summary>
    /// 发射器基类：解析弹道类型并生成弹道实体。
    /// </summary>
    public abstract class Launcher : ILauncher
    {
        public abstract void Launch(Attacker attacker, EntityTargetable target);

        /// <summary>
        /// 获取攻击者所属炮塔的运行时数据（若有）。
        /// </summary>
        protected static Tower GetTower(Attacker attacker)
        {
            EntityLogic logic = EntityLogicEx.FindInAncestors<EntityLogic>(attacker);
            if (logic is EntityTowerBase towerBase)
            {
                return towerBase.Tower;
            }

            return null;
        }

        /// <summary>
        /// 生成弹道实体。
        /// </summary>
        protected void LaunchProjectile(Attacker attacker, EntityTargetable target, int projectileEntityId, int projectileDataId, Vector3 direction, bool ballistic, BallisticFireMode mode, float arcHeight)
        {
            Tower tower = GetTower(attacker);
            Node3D muzzle = attacker.GetEffectPoint();
            Vector3 origin = muzzle != null ? muzzle.GlobalPosition : attacker.GlobalPosition;
            Vector3 targetPos = target.TargetPosition;

            ProjectileData projectileData = GameEntry.Data.GetData<DataProjectile>()?.GetProjectileData(projectileDataId);

            Vector3 euler = direction.LengthSquared() > 0.0001f
                ? new Vector3(0f, Mathf.Atan2(direction.X, direction.Z), 0f)
                : EntityLogicEx.LookRotationY(origin, targetPos);
            Quaternion rotation = Quaternion.FromEuler(euler);

            EntityDataProjectile entityDataProjectile = EntityDataProjectile.Create(
                projectileData,
                origin,
                rotation,
                direction);

            // 附带目标引用：用 userData 字典扩展
            ProjectileLaunchContext context = ProjectileLaunchContext.Create(
                projectileEntityId,
                entityDataProjectile,
                target,
                ballistic,
                mode,
                arcHeight);

            GameEntry.Event.FireNow(attacker, ShowEntityInLevelEventArgs.Create(
                projectileEntityId,
                typeof(EntityProjectile),
                null,
                context));
        }
    }

    /// <summary>
    /// 弹道生成上下文（userData）。
    /// </summary>
    public class ProjectileLaunchContext : EntityData
    {
        public int ProjectileEntityId { get; private set; }
        public EntityDataProjectile ProjectileData { get; private set; }
        public EntityTargetable Target { get; private set; }
        public bool Ballistic { get; private set; }
        public BallisticFireMode FireMode { get; private set; }
        public float ArcHeight { get; private set; }

        public static ProjectileLaunchContext Create(
            int projectileEntityId,
            EntityDataProjectile projectileData,
            EntityTargetable target,
            bool ballistic,
            BallisticFireMode fireMode,
            float arcHeight)
        {
            ProjectileLaunchContext ctx = ReferencePool.Acquire<ProjectileLaunchContext>();
            ctx.ProjectileEntityId = projectileEntityId;
            ctx.ProjectileData = projectileData;
            ctx.Target = target;
            ctx.Ballistic = ballistic;
            ctx.FireMode = fireMode;
            ctx.ArcHeight = arcHeight;
            if (projectileData != null)
            {
                ctx.Position = projectileData.Position;
                ctx.Rotation = projectileData.Rotation;
            }

            return ctx;
        }

        public new void Clear()
        {
            ProjectileEntityId = 0;
            ProjectileData = null;
            Target = null;
            Ballistic = false;
            FireMode = BallisticFireMode.AutoArc;
            ArcHeight = 0f;
            base.Clear();
        }
    }
}
