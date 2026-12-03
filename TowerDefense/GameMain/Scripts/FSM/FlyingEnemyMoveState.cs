using Godot;
using Shefu.Runtime;
using Shefu.Fsm;

namespace Flower
{
    /// <summary>
    /// 飞行敌人移动：水平沿路径；到达终点后仍走基地攻击；可被切换为穿越状态。
    /// </summary>
    public class FlyingEnemyMoveState : FsmState<EntityEnemy>
    {
        private const float SearchTowerInterval = 0.5f;
        private float searchTimer;

        protected internal override void OnEnter(IFsm<EntityEnemy> fsm)
        {
            base.OnEnter(fsm);
            searchTimer = 0f;
        }

        protected internal override void OnUpdate(IFsm<EntityEnemy> fsm, float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(fsm, elapseSeconds, realElapseSeconds);

            EntityEnemy enemy = fsm.Owner;
            if (!(enemy is EntityFlyingEnemy flying) || flying.IsDeath)
            {
                return;
            }

            if (flying.MoveHorizontallyTowardsNextPoint(elapseSeconds))
            {
                ChangeState(fsm, typeof(EnemyAttackHomeBaseState));
                return;
            }

            searchTimer -= elapseSeconds;
            if (searchTimer <= 0f)
            {
                searchTimer = SearchTowerInterval;

                // 被拦截时尝试穿越
                if (flying.IsPushingThrough)
                {
                    ChangeState(fsm, typeof(FlyingEnemyPushingThroughState));
                    return;
                }

                EntityTowerBase tower = FindTowerInRange(flying);
                if (tower != null)
                {
                    flying.Attacker?.SetTarget(tower);
                    ChangeState(fsm, typeof(EnemyAttackTowerState));
                }
            }
        }

        private static EntityTowerBase FindTowerInRange(EntityEnemy enemy)
        {
            float range = enemy.EnemyData?.Range ?? 0f;
            if (range <= 0f)
            {
                return null;
            }

            // 飞行敌人只攻击对空塔：Targetter 可标记 CanAttackAir
            if (enemy.Targetter != null)
            {
                EntityTargetable t = enemy.Targetter.FindClosest(range);
                if (t is EntityTowerBase towerFromTargetter && towerFromTargetter.CanAttackAir)
                {
                    return towerFromTargetter;
                }
            }

            Godot.Collections.Array<Godot.Collections.Dictionary> hits = EntityLogicEx.OverlapSphere(
                enemy, enemy.GlobalPosition, range, Constant.PhysicsLayer.Towers);

            foreach (Godot.Collections.Dictionary hit in hits)
            {
                if (hit.Count == 0 || hit["collider"].AsGodotObject() is not Node collider)
                {
                    continue;
                }

                EntityTowerBase tower = EntityLogicEx.FindInAncestors<EntityTowerBase>(collider);
                if (tower != null && tower.IsTargetable && tower.CanAttackAir)
                {
                    return tower;
                }
            }

            return null;
        }
    }
}
