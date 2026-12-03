using Flower.Data;

namespace Flower
{
    /// <summary>
    /// 等离子喷枪：高速直射激光（Hitscan 由弹道类型决定）。
    /// </summary>
    public partial class EntityPlasmaLance : EntityTowerBase
    {
        public override void OnShow(object userData)
        {
            base.OnShow(userData);
            Attacker?.ConfigureFireSounds(new[] { EnumSound.LaserFire });
        }

        protected override AttackerData CreateAttackerData(Tower tower)
        {
            return AttackerData.FromTower(tower);
        }

        protected override ILauncher CreateLauncher()
        {
            return new CommonLauncher();
        }
    }
}
