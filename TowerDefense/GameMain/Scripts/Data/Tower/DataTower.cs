using System.Collections.Generic;
using Godot;
using Shefu.DataTable;

namespace Flower.Data
{
    public sealed class TowerLevelData
    {
        private DRTowerLevel dR;

        public int Id => dR.Id;
        public string DesId => dR.DesId;
        public string UpgradeDesId => dR.UpgradeDesId;
        public int EntityId => dR.EntityId;
        public int ProjectileData => dR.ProjectileData;
        public float FireRate => dR.FireRate;
        public float Range => dR.Range;
        public float SpeedDownRate => dR.SpeedDownRate;
        public float EnergyRaise => dR.EnergyRaise;
        public float EnergyRaiseRate => dR.EnergyRaiseRate;
        public int BuildEnergy => dR.BuildEnergy;
        public int SellEnergy => dR.SellEnergy;

        public TowerLevelData(DRTowerLevel dR)
        {
            this.dR = dR;
        }
    }

    public sealed class TowerData
    {
        private DRTower dRTower;
        private TowerLevelData[] towerLevelDatas;
        private EntityData previewEntityData;

        public int Id => dRTower.Id;
        public string Name => dRTower.NameId;
        public string Icon => dRTower.Icon;
        public int PreviewEntityId => dRTower.PreviewEntityId;
        public int EntityId => dRTower.EntityId;
        public int ProjectileEntityId => dRTower.ProjectileEntityId;
        public string ProjectileType => dRTower.ProjectileType;
        public bool IsMultiAttack => dRTower.IsMultiAttack;
        public float MaxHP => dRTower.MaxHP;
        public int[] Dimensions => dRTower.Dimensions;
        public string Type => dRTower.Type;
        public int[] Levels => dRTower.Levels;
        public EntityData PreviewEntityData => previewEntityData;

        public TowerData(DRTower dRTower, TowerLevelData[] towerLevelDatas, EntityData previewEntityData)
        {
            this.dRTower = dRTower;
            this.towerLevelDatas = towerLevelDatas;
            this.previewEntityData = previewEntityData;
        }

        public TowerLevelData GetTowerLevelData(int level)
        {
            if (towerLevelDatas == null || level < 0 || level >= towerLevelDatas.Length)
            {
                return null;
            }

            return towerLevelDatas[level];
        }

        public TowerLevelData[] GetAllTowerLevelData()
        {
            return towerLevelDatas ?? System.Array.Empty<TowerLevelData>();
        }
    }

    public sealed partial class DataTower : DataBase
    {
        private IDataTable<DRTower> dtTower;
        private IDataTable<DRTowerLevel> dtTowerLevel;
        private Dictionary<int, TowerData> dicTowerData;
        private TowerData[] towerDatas;

        protected override void OnPreload()
        {
            LoadDataTable("Tower");
            LoadDataTable("TowerLevel");
        }

        protected override void OnLoad()
        {
            dtTower = GameEntry.DataTable.GetDataTable<DRTower>();
            dtTowerLevel = GameEntry.DataTable.GetDataTable<DRTowerLevel>();
            if (dtTower == null || dtTowerLevel == null)
            {
                throw new System.Exception("Can not get data table Tower/TowerLevel");
            }

            dicTowerData = new Dictionary<int, TowerData>();
            DataEntity dataEntity = GameEntry.Data.GetData<DataEntity>();

            DRTower[] rows = dtTower.GetAllDataRows();
            towerDatas = new TowerData[rows.Length];

            for (int i = 0; i < rows.Length; i++)
            {
                DRTower drTower = rows[i];
                int[] levelIds = drTower.Levels ?? System.Array.Empty<int>();
                TowerLevelData[] levelDatas = new TowerLevelData[levelIds.Length];
                for (int j = 0; j < levelIds.Length; j++)
                {
                    DRTowerLevel drLevel = dtTowerLevel.GetDataRow(levelIds[j]);
                    if (drLevel != null)
                    {
                        levelDatas[j] = new TowerLevelData(drLevel);
                    }
                }

                EntityData previewEntityData = dataEntity.GetEntityData(drTower.PreviewEntityId);
                TowerData towerData = new TowerData(drTower, levelDatas, previewEntityData);
                dicTowerData[drTower.Id] = towerData;
                towerDatas[i] = towerData;
            }
        }

        public TowerData GetTowerData(int id)
        {
            return dicTowerData != null && dicTowerData.TryGetValue(id, out TowerData data) ? data : null;
        }

        public TowerData[] GetAllTowerData()
        {
            return towerDatas ?? System.Array.Empty<TowerData>();
        }

        protected override void OnUnload()
        {
            dtTower = null;
            dtTowerLevel = null;
            dicTowerData = null;
            towerDatas = null;
        }
    }
}
