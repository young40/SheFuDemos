using Godot;
using Shefu.Fsm;

namespace Flower
{
    /// <summary>
    /// 飞行敌人穿越：短暂无视阻挡直线推进，结束后回到移动。
    /// </summary>
    public class FlyingEnemyPushingThroughState : FsmState<EntityEnemy>
    {
        private const float PushDuration = 1.5f;
        private float timer;

        protected internal override void OnEnter(IFsm<EntityEnemy> fsm)
        {
            base.OnEnter(fsm);
            timer = PushDuration;
            if (fsm.Owner is EntityFlyingEnemy flying)
            {
                flying.IsPushingThrough = true;
            }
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
                flying.IsPushingThrough = false;
                ChangeState(fsm, typeof(EnemyAttackHomeBaseState));
                return;
            }

            timer -= elapseSeconds;
            if (timer <= 0f)
            {
                flying.IsPushingThrough = false;
                ChangeState(fsm, typeof(FlyingEnemyMoveState));
            }
        }

        protected internal override void OnLeave(IFsm<EntityEnemy> fsm, bool isShutdown)
        {
            if (fsm.Owner is EntityFlyingEnemy flying)
            {
                flying.IsPushingThrough = false;
            }

            base.OnLeave(fsm, isShutdown);
        }
    }
}
