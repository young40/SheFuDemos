using Flower.Data;

namespace Flower
{
    /// <summary>
    /// 火箭平台：抛物线弹道，范围伤害。
    /// </summary>
    public partial class EntityRocketPlatform : EntityTowerBase
    {
        public override void OnShow(object userData)
        {
            base.OnShow(userData);
            Attacker?.ConfigureFireSounds(new[] { EnumSound.RocketTowerShoot });
        }

        protected override AttackerData CreateAttackerData(Tower tower)
        {
            return AttackerData.FromTower(tower);
        }

        protected override ILauncher CreateLauncher()
        {
            CommonLauncher launcher = new CommonLauncher
            {
                ForceBallistic = true,
                FireMode = BallisticFireMode.AutoArc,
                ArcHeight = 5f
            };
            return launcher;
        }
    }
}
