using Godot;
using Flower.Data;

namespace Flower
{
    /// <summary>
    /// 能量塔：周期产出能量，不攻击。
    /// </summary>
    public partial class EntityEnergyPylon : EntityTowerBase
    {
        private float raiseTimer;

        public override void OnShow(object userData)
        {
            base.OnShow(userData);
            raiseTimer = 0f;
            // 能量塔不攻击
            Attacker?.StopFire();
        }

        protected override AttackerData CreateAttackerData(Tower tower)
        {
            // 保留数据但禁火
            AttackerData data = AttackerData.FromTower(tower);
            data.FireRate = 0f;
            return data;
        }

        protected override ILauncher CreateLauncher()
        {
            return new CommonLauncher();
        }

        public override void OnUpdate(float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(elapseSeconds, realElapseSeconds);

            if (IsPaused || Tower == null || IsDeath)
            {
                return;
            }

            raiseTimer += elapseSeconds;
            // 与 Unity 一致：产出周期 = 1 / EnergyRaiseRate（L1=10s, L2=8s, L3=5s）
            float raiseInterval = Tower.EnergyRaiseRate > 0f
                ? 1f / Tower.EnergyRaiseRate
                : 1f;
            if (raiseTimer >= raiseInterval)
            {
                raiseTimer -= raiseInterval;

                DataPlayer dataPlayer = GameEntry.Data.GetData<DataPlayer>();
                if (dataPlayer != null)
                {
                    float lastEnergy = dataPlayer.Energy;
                    float raise = Tower.EnergyRaise;
                    if (raise <= 0f && Tower.EnergyRaiseRate > 0f)
                    {
                        raise = dataPlayer.Energy * Tower.EnergyRaiseRate;
                    }

                    if (raise > 0f)
                    {
                        dataPlayer.Energy += (int)raise;
                        GameEntry.Sound?.PlaySound(EnumSound.TDCurrency, this);
                        GameEntry.Event.FireNow(this, PlayerEnergyChangeEventArgs.Create(lastEnergy, dataPlayer.Energy));
                        // 每次产出能量爆发一次塔顶粒子（Unity effect.Play(true)）
                        PlayLevelEffect();
                    }
                }
            }
        }
    }
}
