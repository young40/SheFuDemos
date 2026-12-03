using Flower.Data;

namespace Flower
{
    /// <summary>
    /// 攻击者配置数据。
    /// </summary>
    public class AttackerData
    {
        public float FireRate { get; set; } = 1f;
        public float Range { get; set; } = 6f;
        public bool IsMultiAttack { get; set; }
        public int ProjectileEntityId { get; set; }
        public string ProjectileType { get; set; }
        public int ProjectileDataId { get; set; }

        public static AttackerData FromTower(Tower tower)
        {
            if (tower == null)
            {
                return null;
            }

            return new AttackerData
            {
                FireRate = tower.FireRate,
                Range = tower.Range,
                IsMultiAttack = tower.IsMultiAttack,
                ProjectileEntityId = tower.ProjectileEntityId,
                ProjectileType = tower.ProjectileType,
                ProjectileDataId = tower.ProjectileDataId,
            };
        }

        public static AttackerData FromEnemy(EnemyData enemyData)
        {
            if (enemyData == null)
            {
                return null;
            }

            return new AttackerData
            {
                FireRate = enemyData.FireRate,
                Range = enemyData.Range,
                IsMultiAttack = enemyData.IsMultiAttack,
                ProjectileEntityId = enemyData.ProjectileEntityId,
                ProjectileType = enemyData.ProjectileType,
                ProjectileDataId = enemyData.ProjectileData,
            };
        }
    }
}
