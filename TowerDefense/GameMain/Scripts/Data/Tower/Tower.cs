using Godot;
using Shefu;
using Flower.Data;

namespace Flower.Data
{
    /// <summary>
    /// 运行时炮塔实例（非实体节点）。
    /// </summary>
    public class Tower : IReference
    {
        private TowerData towerData;

        public int Level { get; private set; }
        public int SerialId { get; private set; }
        public string Name => towerData.Name;
        public string Icon => towerData.Icon;
        public int[] Dimensions => towerData.Dimensions;
        public string Type => towerData.Type;
        public int MaxLevel => towerData.GetAllTowerLevelData()?.Length - 1 ?? 0;
        public bool IsMaxLevel => Level >= MaxLevel;
        public float MaxHP => towerData.MaxHP;
        public float Range => GetRange(Level);
        public float FireRate => GetFireRate(Level);
        public float SpeedDownRate => GetSpeedDownRate(Level);
        public float EnergyRaise => GetEnergyRaise(Level);
        public float EnergyRaiseRate => GetEnergyRaiseRate(Level);
        public int BuildEnergy => GetBuildEnergy(Level);
        public int SellEnergy => GetSellEnergy(Level);
        public int EntityId => towerData.EntityId;
        public int PreviewEntityId => towerData.PreviewEntityId;
        public int ProjectileEntityId => towerData.ProjectileEntityId;
        public string ProjectileType => towerData.ProjectileType;
        public bool IsMultiAttack => towerData.IsMultiAttack;
        public int LevelEntityId => GetLevelEntityId(Level);
        public int ProjectileDataId => GetProjectileDataId(Level);

        public int TotalCostEnergy
        {
            get
            {
                int energy = 0;
                for (int i = 0; i <= Level; i++)
                {
                    energy += GetBuildEnergy(i);
                }

                return energy;
            }
        }

        public TowerLevelData GetTowerLevelData(int level)
        {
            if (level < 0 || level > MaxLevel)
            {
                return null;
            }

            return towerData.GetTowerLevelData(level);
        }

        public int GetLevelEntityId(int level) => GetTowerLevelData(level)?.EntityId ?? 0;
        public int GetProjectileDataId(int level) => GetTowerLevelData(level)?.ProjectileData ?? 0;
        public float GetRange(int level) => GetTowerLevelData(level)?.Range ?? 0f;
        public float GetFireRate(int level) => GetTowerLevelData(level)?.FireRate ?? 0f;
        public float GetSpeedDownRate(int level) => GetTowerLevelData(level)?.SpeedDownRate ?? 0f;
        public float GetEnergyRaise(int level) => GetTowerLevelData(level)?.EnergyRaise ?? 0f;
        public float GetEnergyRaiseRate(int level) => GetTowerLevelData(level)?.EnergyRaiseRate ?? 0f;
        public int GetBuildEnergy(int level) => GetTowerLevelData(level)?.BuildEnergy ?? 0;
        public int GetSellEnergy(int level) => GetTowerLevelData(level)?.SellEnergy ?? 0;

        public void Upgrade()
        {
            if (Level < MaxLevel)
            {
                Level++;
            }
            else
            {
                Log.Error("Tower (serialId:'{0}') has reached the highest level", SerialId);
            }
        }

        public static Tower Create(TowerData towerData, int serialId, int level = 0)
        {
            Tower tower = ReferencePool.Acquire<Tower>();
            tower.towerData = towerData;
            tower.Level = level;
            tower.SerialId = serialId;
            return tower;
        }

        public void Clear()
        {
            towerData = null;
            Level = 0;
            SerialId = 0;
        }
    }

    public partial class DataTower
    {
        private static int s_TowerSerialId = 0;

        public Tower CreateTower(int towerDataId)
        {
            TowerData towerData = GetTowerData(towerDataId);
            if (towerData == null)
            {
                return null;
            }

            return Tower.Create(towerData, ++s_TowerSerialId);
        }

        public void DestroyTower(Tower tower)
        {
            if (tower != null)
            {
                ReferencePool.Release(tower);
            }
        }
    }
}
