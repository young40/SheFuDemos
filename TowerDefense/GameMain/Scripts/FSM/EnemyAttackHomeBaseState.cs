using Shefu.Fsm;

namespace Flower
{
    /// <summary>
    /// 敌人抵达基地：扣血并隐藏自身。
    /// </summary>
    public class EnemyAttackHomeBaseState : FsmState<EntityEnemy>
    {
        private bool triggered;

        protected internal override void OnEnter(IFsm<EntityEnemy> fsm)
        {
            base.OnEnter(fsm);
            triggered = false;
        }

        protected internal override void OnUpdate(IFsm<EntityEnemy> fsm, float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(fsm, elapseSeconds, realElapseSeconds);

            if (triggered)
            {
                return;
            }

            EntityEnemy enemy = fsm.Owner;
            if (enemy == null)
            {
                return;
            }

            triggered = true;
            enemy.ReachHomeBase();
        }
    }
}
