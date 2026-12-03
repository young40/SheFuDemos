using Godot;
using Flower.Data;

namespace Flower
{
    /// <summary>
    /// 玩家基地实体：被敌人抵达时扣血（逻辑在敌方 ReachHomeBase）。
    /// 本实体主要提供位置与受击反馈。
    /// </summary>
    public partial class EntityPlayer : Entity, IPause
    {
        private bool pause;
        private DataPlayer dataPlayer;

        public DataPlayer Player => dataPlayer;
        public int HP => dataPlayer?.HP ?? 0;
        public int MaxHP => dataPlayer?.MaxHP ?? 0;
        public float HPRatio => MaxHP > 0 ? Mathf.Clamp((float)HP / MaxHP, 0f, 1f) : 0f;

        public override void OnShow(object userData)
        {
            base.OnShow(userData);
            dataPlayer = GameEntry.Data.GetData<DataPlayer>();
            pause = false;
        }

        public override void OnHide(bool isShutdown, object userData)
        {
            dataPlayer = null;
            base.OnHide(isShutdown, userData);
        }

        /// <summary>
        /// 直接对基地造成伤害（由敌人调用亦可）。
        /// </summary>
        public void TakeDamage(int damage)
        {
            if (dataPlayer == null || damage <= 0)
            {
                return;
            }

            int lastHP = dataPlayer.HP;
            dataPlayer.HP = Mathf.Max(0, dataPlayer.HP - damage);
            GameEntry.Event.FireNow(this, PlayerHPChangeEventArgs.Create(lastHP, dataPlayer.HP));

            if (dataPlayer.HP <= 0)
            {
                GameEntry.Data.GetData<DataLevel>()?.GameFail();
            }
        }

        public void Pause()
        {
            pause = true;
            ProcessMode = ProcessModeEnum.Disabled;
        }

        public void Resume()
        {
            pause = false;
            ProcessMode = ProcessModeEnum.Inherit;
        }
    }
}
