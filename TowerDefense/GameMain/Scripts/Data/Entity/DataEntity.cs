using System.Collections.Generic;
using Shefu.DataTable;

namespace Flower.Data
{
    public sealed class EntityGroupData
    {
        private DREntityGroup dREntityGroup;
        private PoolParamData poolParamData;

        public int Id => dREntityGroup.Id;
        public string Name => dREntityGroup.Name;
        public PoolParamData PoolParamData => poolParamData;

        public EntityGroupData(DREntityGroup dREntityGroup, PoolParamData poolParamData)
        {
            this.dREntityGroup = dREntityGroup;
            this.poolParamData = poolParamData;
        }
    }

    public sealed class EntityData
    {
        private DREntity dREntity;
        private string godotAssetName;
        private EntityGroupData entityGroupData;

        public int Id => dREntity.Id;
        public string Name => dREntity.Name;
        public string AssetPath => godotAssetName;
        public EntityGroupData EntityGroupData => entityGroupData;

        public EntityData(DREntity dREntity, string godotAssetName, EntityGroupData entityGroupData)
        {
            this.dREntity = dREntity;
            this.godotAssetName = godotAssetName;
            this.entityGroupData = entityGroupData;
        }
    }

    public sealed class DataEntity : DataBase
    {
        private IDataTable<DREntity> dtEntity;
        private IDataTable<DREntityGroup> dtEntityGroup;
        private Dictionary<int, EntityData> dicEntityData;
        private Dictionary<int, EntityGroupData> dicEntityGroupData;

        protected override void OnPreload()
        {
            LoadDataTable("Entity");
            LoadDataTable("EntityGroup");
        }

        protected override void OnLoad()
        {
            dtEntity = GameEntry.DataTable.GetDataTable<DREntity>();
            dtEntityGroup = GameEntry.DataTable.GetDataTable<DREntityGroup>();
            if (dtEntity == null || dtEntityGroup == null)
            {
                throw new System.Exception("Can not get data table Entity/EntityGroup");
            }

            dicEntityData = new Dictionary<int, EntityData>();
            dicEntityGroupData = new Dictionary<int, EntityGroupData>();

            DataAssetsPath dataAssetsPath = GameEntry.Data.GetData<DataAssetsPath>();
            DataPoolParam dataPoolParam = GameEntry.Data.GetData<DataPoolParam>();

            foreach (DREntity drEntity in dtEntity.GetAllDataRows())
            {
                if (!dicEntityGroupData.TryGetValue(drEntity.EntityGroupId, out EntityGroupData entityGroupData))
                {
                    DREntityGroup drGroup = dtEntityGroup.GetDataRow(drEntity.EntityGroupId);
                    if (drGroup == null)
                    {
                        throw new System.Exception("Can not find EntityGroup id: " + drEntity.EntityGroupId);
                    }

                    PoolParamData poolParamData = dataPoolParam.GetPoolParamData(drGroup.PoolParamId);
                    entityGroupData = new EntityGroupData(drGroup, poolParamData);
                    dicEntityGroupData[drGroup.Id] = entityGroupData;
                }

                string assetName = dataAssetsPath.GetGodotAssetName(drEntity.AssetId);
                dicEntityData[drEntity.Id] = new EntityData(drEntity, assetName, entityGroupData);
            }
        }

        public EntityData GetEntityData(int id)
        {
            return dicEntityData != null && dicEntityData.TryGetValue(id, out EntityData data) ? data : null;
        }

        public EntityGroupData GetEntityGroupData(int id)
        {
            return dicEntityGroupData != null && dicEntityGroupData.TryGetValue(id, out EntityGroupData data) ? data : null;
        }

        public EntityData[] GetAllEntityData()
        {
            if (dicEntityData == null)
            {
                return System.Array.Empty<EntityData>();
            }

            EntityData[] results = new EntityData[dicEntityData.Count];
            dicEntityData.Values.CopyTo(results, 0);
            return results;
        }

        public EntityGroupData[] GetAllEntityGroupData()
        {
            if (dicEntityGroupData == null)
            {
                return System.Array.Empty<EntityGroupData>();
            }

            EntityGroupData[] results = new EntityGroupData[dicEntityGroupData.Count];
            dicEntityGroupData.Values.CopyTo(results, 0);
            return results;
        }

        protected override void OnUnload()
        {
            dtEntity = null;
            dtEntityGroup = null;
            dicEntityData = null;
            dicEntityGroupData = null;
        }
    }
}
