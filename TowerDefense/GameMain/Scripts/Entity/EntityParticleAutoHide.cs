using Godot;

namespace Flower
{
    /// <summary>
    /// 自动隐藏粒子：播完或到时后隐藏。
    /// </summary>
    public partial class EntityParticleAutoHide : EntityParticle
    {
        [Export] public float LifeTime { get; set; } = 2f;

        private float timer;
        private bool hidden;

        public override void OnShow(object userData)
        {
            base.OnShow(userData);
            timer = 0f;
            hidden = false;
        }

        public override void OnUpdate(float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(elapseSeconds, realElapseSeconds);

            if (hidden)
            {
                return;
            }

            timer += realElapseSeconds;
            if (timer >= LifeTime)
            {
                hidden = true;
                GameEntry.Event.FireNow(this, HideEntityInLevelEventArgs.Create(Id));
            }
        }
    }
}
