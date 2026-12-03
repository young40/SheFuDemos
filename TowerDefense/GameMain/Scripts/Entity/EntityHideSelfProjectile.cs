using Godot;

namespace Flower
{
    /// <summary>
    /// 自隐藏炮弹：定时隐藏，无伤害逻辑（装饰/占位）。
    /// </summary>
    public partial class EntityHideSelfProjectile : Entity
    {
        [Export] public float HideDelay { get; set; } = 1.5f;
        [Export] public float MoveSpeed { get; set; } = 10f;
        [Export] public Vector3 MoveDirection { get; set; } = Vector3.Forward;

        private float timer;

        public override void OnShow(object userData)
        {
            base.OnShow(userData);
            timer = 0f;

            if (userData is EntityDataProjectile projData && projData.Direction.LengthSquared() > 0.0001f)
            {
                MoveDirection = projData.Direction.Normalized();
            }
        }

        public override void OnUpdate(float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(elapseSeconds, realElapseSeconds);

            GlobalPosition += MoveDirection * MoveSpeed * elapseSeconds;
            timer += elapseSeconds;
            if (timer >= HideDelay)
            {
                GameEntry.Event.FireNow(this, HideEntityInLevelEventArgs.Create(Id));
            }
        }
    }
}
