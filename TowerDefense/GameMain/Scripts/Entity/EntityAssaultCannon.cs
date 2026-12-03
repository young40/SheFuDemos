using Flower.Data;

namespace Flower
{
    /// <summary>
    /// 突击加农炮：高速直射，可对地。
    /// </summary>
    public partial class EntityAssaultCannon : EntityTowerBase
    {
        protected static readonly EnumSound[] FireSounds =
        {
            EnumSound.MG1, EnumSound.MG2, EnumSound.MG3, EnumSound.MG4,
            EnumSound.MG5, EnumSound.MG6, EnumSound.MG7, EnumSound.MG8,
            EnumSound.MG9, EnumSound.MG10, EnumSound.MG11, EnumSound.MG12,
            EnumSound.MG13, EnumSound.MG14,
        };

        public override void OnShow(object userData)
        {
            base.OnShow(userData);
            Attacker?.ConfigureFireSounds(FireSounds);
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
