using Godot;
using Shefu.Runtime;
using Shefu.Fsm;

namespace Flower
{
    /// <summary>
    /// 地面敌人移动：沿路径前进；进入射程后切换攻击状态。
    /// </summary>
    public class EnemyMoveState : FsmState<EntityEnemy>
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
            if (enemy == null || enemy.IsDeath)
            {
                return;
            }

            if (enemy.MoveTowardsNextPoint(elapseSeconds))
            {
                ChangeState(fsm, typeof(EnemyAttackHomeBaseState));
                return;
            }

            searchTimer -= elapseSeconds;
            if (searchTimer <= 0f)
            {
                searchTimer = SearchTowerInterval;
                EntityTowerBase tower = FindTowerInRange(enemy);
                if (tower != null)
                {
                    enemy.Attacker?.SetTarget(tower);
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

            if (enemy.Targetter != null)
            {
                EntityTargetable t = enemy.Targetter.FindClosest(range);
                if (t is EntityTowerBase towerFromTargetter)
                {
                    return towerFromTargetter;
                }
            }

            Godot.Collections.Array<Godot.Collections.Dictionary> hits = EntityLogicEx.OverlapSphere(
                enemy, enemy.GlobalPosition, range, Constant.PhysicsLayer.Towers);

            EntityTowerBase best = null;
            float bestDist = float.MaxValue;
            foreach (Godot.Collections.Dictionary hit in hits)
            {
                if (hit.Count == 0 || hit["collider"].AsGodotObject() is not Node collider)
                {
                    continue;
                }

                EntityTowerBase tower = EntityLogicEx.FindInAncestors<EntityTowerBase>(collider);
                if (tower == null || !tower.IsTargetable)
                {
                    continue;
                }

                float d = enemy.GlobalPosition.DistanceTo(tower.GlobalPosition);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = tower;
                }
            }

            return best;
        }
    }
}
