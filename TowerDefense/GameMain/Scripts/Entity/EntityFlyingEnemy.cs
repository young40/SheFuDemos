using Godot;
using Shefu.Runtime;
using Shefu.Fsm;
using System;
using System.Collections.Generic;

namespace Flower
{
    /// <summary>
    /// 飞行敌人：额外高度与穿越推进行为。
    /// 场景可选子节点 PathFollower / VisualRoot。
    /// </summary>
    public abstract partial class EntityFlyingEnemy : EntityEnemy
    {
        [Export] public float FlyHeight { get; set; } = 2.5f;

        private Vector3 groundPosition;

        public Vector3 GroundPosition => groundPosition;
        public bool IsPushingThrough { get; set; }

        public override void OnShow(object userData)
        {
            base.OnShow(userData);

            groundPosition = GlobalPosition;
            GlobalPosition = groundPosition + Vector3.Up * FlyHeight;
            IsPushingThrough = false;
        }

        protected override IEnumerable<FsmState<EntityEnemy>> CreateFsmStates()
        {
            yield return new FlyingEnemyMoveState();
            yield return new FlyingEnemyPushingThroughState();
            yield return new EnemyAttackTowerState();
            yield return new EnemyAttackHomeBaseState();
        }

        protected override Type InitialStateType => typeof(FlyingEnemyMoveState);

        /// <summary>
        /// 设置水平地面坐标，保持飞行高度。
        /// </summary>
        public void SetGroundPosition(Vector3 position)
        {
            groundPosition = position;
            GlobalPosition = groundPosition + Vector3.Up * FlyHeight;
        }

        /// <summary>
        /// 水平移动（保持高度）。返回是否到达终点。
        /// </summary>
        public bool MoveHorizontallyTowardsNextPoint(float delta)
        {
            Vector3 before = GlobalPosition;
            bool arrived = MoveTowardsNextPoint(delta);
            groundPosition = new Vector3(GlobalPosition.X, groundPosition.Y, GlobalPosition.Z);
            GlobalPosition = groundPosition + Vector3.Up * FlyHeight;

            // 保持朝向
            Vector3 dir = GlobalPosition - before;
            dir.Y = 0f;
            if (dir.LengthSquared() > 0.0001f)
            {
                GlobalRotation = EntityLogicEx.LookRotationY(GlobalPosition, GlobalPosition + dir);
            }

            return arrived;
        }
    }
}
