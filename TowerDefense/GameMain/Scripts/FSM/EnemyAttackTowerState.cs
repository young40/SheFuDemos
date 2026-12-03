using Godot;
using Shefu.Runtime;
using Shefu.Fsm;

namespace Flower
{
    /// <summary>
    /// 敌人攻击炮塔：目标失效或超出射程后回到移动。
    /// </summary>
    public class EnemyAttackTowerState : FsmState<EntityEnemy>
    {
        protected internal override void OnEnter(IFsm<EntityEnemy> fsm)
        {
            base.OnEnter(fsm);
            fsm.Owner?.Attacker?.StartFire();
        }

        protected internal override void OnUpdate(IFsm<EntityEnemy> fsm, float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(fsm, elapseSeconds, realElapseSeconds);

            EntityEnemy enemy = fsm.Owner;
            if (enemy == null || enemy.IsDeath)
            {
                return;
            }

            EntityTargetable target = enemy.Attacker?.Target;
            float range = enemy.EnemyData?.Range ?? 0f;

            bool lost = target == null
                        || !target.IsTargetable
                        || enemy.GlobalPosition.DistanceTo(target.TargetPosition) > range * 1.25f;

            if (lost)
            {
                enemy.Attacker?.SetTarget(null);
                enemy.Attacker?.StopFire();
                ChangeState(fsm, typeof(EnemyMoveState));
                return;
            }

            // 面向目标
            Vector3 look = target.TargetPosition;
            enemy.GlobalRotation = EntityLogicEx.LookRotationY(enemy.GlobalPosition, look);
        }

        protected internal override void OnLeave(IFsm<EntityEnemy> fsm, bool isShutdown)
        {
            fsm.Owner?.Attacker?.StopFire();
            base.OnLeave(fsm, isShutdown);
        }
    }
}
