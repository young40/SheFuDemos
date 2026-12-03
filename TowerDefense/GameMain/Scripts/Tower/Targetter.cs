using Godot;
using Shefu.Runtime;
using System.Collections.Generic;

namespace Flower
{
    /// <summary>
    /// 目标选择器：在范围内寻找可攻击实体。
    /// 场景中作为 Node3D 子节点，GlobalPosition 作为探测中心。
    /// </summary>
    public partial class Targetter : Node3D
    {
        [Export] public float DefaultRange { get; set; } = 6f;
        [Export] public bool TargetAir { get; set; } = false;
        [Export] public bool TargetGround { get; set; } = true;
        [Export] public uint CollisionMask { get; set; } = Constant.PhysicsLayer.Enemies;

        private readonly List<EntityTargetable> buffer = new List<EntityTargetable>();

        /// <summary>
        /// 当前范围内最近目标（可选排除）。
        /// </summary>
        public EntityTargetable FindClosest(float range, EntityTargetable exclude = null)
        {
            buffer.Clear();
            FindAll(range, buffer);
            EntityTargetable best = null;
            float bestDist = float.MaxValue;
            Vector3 origin = GlobalPosition;

            foreach (EntityTargetable t in buffer)
            {
                if (t == null || !t.IsTargetable || t == exclude)
                {
                    continue;
                }

                float d = origin.DistanceTo(t.TargetPosition);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = t;
                }
            }

            return best;
        }

        /// <summary>
        /// 收集范围内所有可攻击目标。先走物理重叠，再回退到已加载实体扫描
        /// （占位几何体可能没有碰撞体）。
        /// </summary>
        public void FindAll(float range, List<EntityTargetable> results)
        {
            results.Clear();
            if (range <= 0f)
            {
                range = DefaultRange;
            }

            Vector3 origin = GlobalPosition;

            Godot.Collections.Array<Godot.Collections.Dictionary> hits =
                EntityLogicEx.OverlapSphere(this, origin, range, CollisionMask);

            foreach (Godot.Collections.Dictionary hit in hits)
            {
                if (!hit.TryGetValue("collider", out Godot.Variant colliderVar))
                {
                    continue;
                }

                if (colliderVar.AsGodotObject() is not Node collider)
                {
                    continue;
                }

                EntityTargetable target = EntityLogicEx.FindInAncestors<EntityTargetable>(collider);
                if (target == null || !target.IsTargetable)
                {
                    continue;
                }

                // 空/地过滤：飞行敌人高度 > 1.5 视为空中
                bool isAir = target is EntityFlyingEnemy;
                if (isAir && !TargetAir)
                {
                    continue;
                }

                if (!isAir && !TargetGround)
                {
                    continue;
                }

                if (!results.Contains(target))
                {
                    results.Add(target);
                }
            }

            if (results.Count > 0)
            {
                return;
            }

            // Fallback: scan loaded entities (placeholder meshes have no colliders).
            Shefu.Runtime.EntityComponent entityComponent = GameEntry.Entity;
            if (entityComponent == null)
            {
                return;
            }

            Shefu.Entity.IEntity[] loaded = entityComponent.GetAllLoadedEntities();
            if (loaded == null)
            {
                return;
            }

            foreach (Shefu.Entity.IEntity entity in loaded)
            {
                if (entity is not EntityTargetable target || !target.IsTargetable)
                {
                    continue;
                }

                bool isAir = target is EntityFlyingEnemy;
                if (isAir && !TargetAir)
                {
                    continue;
                }

                if (!isAir && !TargetGround)
                {
                    continue;
                }

                // Mask filter: only pick enemies when mask includes Enemies layer,
                // only pick towers when mask includes Towers layer.
                bool wantsEnemies = (CollisionMask & Constant.PhysicsLayer.Enemies) != 0;
                bool wantsTowers = (CollisionMask & Constant.PhysicsLayer.Towers) != 0;
                if (target is EntityEnemy && !wantsEnemies)
                {
                    continue;
                }

                if (target is EntityTowerBase && !wantsTowers)
                {
                    continue;
                }

                if (target is EntityEnemy == false && target is EntityTowerBase == false)
                {
                    continue;
                }

                float d = origin.DistanceTo(target.TargetPosition);
                if (d > range)
                {
                    continue;
                }

                if (!results.Contains(target))
                {
                    results.Add(target);
                }
            }
        }
    }
}
