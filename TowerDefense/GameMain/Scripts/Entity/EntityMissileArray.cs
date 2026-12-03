using Flower.Data;

namespace Flower
{
    /// <summary>
    /// 导弹阵列：超级塔，齐射多枚导弹。
    /// </summary>
    public partial class EntityMissileArray : EntityTowerBase
    {
        protected static readonly EnumSound[] FireSounds =
        {
            EnumSound.SuperTowerShot1, EnumSound.SuperTowerShot2, EnumSound.SuperTowerShot3,
            EnumSound.SuperTowerShot4, EnumSound.SuperTowerShot5, EnumSound.SuperTowerShot6,
            EnumSound.SuperTowerShot7,
        };

        public override void OnShow(object userData)
        {
            base.OnShow(userData);
            CanAttackAir = true;
            Attacker?.ConfigureFireSounds(FireSounds);
        }

        protected override AttackerData CreateAttackerData(Tower tower)
        {
            return AttackerData.FromTower(tower);
        }

        protected override ILauncher CreateLauncher()
        {
            return new SuperTowerLauncher
            {
                MaxMissiles = 4,
                FireMode = BallisticFireMode.LockedArcHeight,
                ArcHeight = 8f
            };
        }
    }
}
