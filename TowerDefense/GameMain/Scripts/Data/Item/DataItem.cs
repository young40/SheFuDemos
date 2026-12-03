using System.Collections.Generic;
using Shefu.DataTable;

namespace Flower.Data
{
    public sealed class ItemGroupData
    {
        private DRItemGroup dR;
        private PoolParamData poolParamData;

        public int Id => dR.Id;
        public string Name => dR.Name;
        public PoolParamData PoolParamData => poolParamData;

        public ItemGroupData(DRItemGroup dR, PoolParamData poolParamData)
        {
            this.dR = dR;
            this.poolParamData = poolParamData;
        }
    }

    public sealed class ItemData
    {
        private DRItem dR;
        private string godotAssetName;
        private ItemGroupData itemGroupData;

        public int Id => dR.Id;
        public string Name => dR.Name;
        public string AssetPath => godotAssetName;
        public ItemGroupData ItemGroupData => itemGroupData;

        public ItemData(DRItem dR, string godotAssetName, ItemGroupData itemGroupData)
        {
            this.dR = dR;
            this.godotAssetName = godotAssetName;
            this.itemGroupData = itemGroupData;
        }
    }

    public sealed class DataItem : DataBase
    {
        private IDataTable<DRItem> dtItem;
        private IDataTable<DRItemGroup> dtItemGroup;
        private Dictionary<int, ItemData> dicItemData;
        private Dictionary<int, ItemGroupData> dicItemGroupData;

        protected override void OnPreload()
        {
            LoadDataTable("Item");
            LoadDataTable("ItemGroup");
        }

        protected override void OnLoad()
        {
            dtItem = GameEntry.DataTable.GetDataTable<DRItem>();
            dtItemGroup = GameEntry.DataTable.GetDataTable<DRItemGroup>();
            if (dtItem == null || dtItemGroup == null)
            {
                throw new System.Exception("Can not get data table Item/ItemGroup");
            }

            dicItemData = new Dictionary<int, ItemData>();
            dicItemGroupData = new Dictionary<int, ItemGroupData>();

            DataAssetsPath dataAssetsPath = GameEntry.Data.GetData<DataAssetsPath>();
            DataPoolParam dataPoolParam = GameEntry.Data.GetData<DataPoolParam>();

            foreach (DRItemGroup drGroup in dtItemGroup.GetAllDataRows())
            {
                PoolParamData poolParamData = dataPoolParam.GetPoolParamData(drGroup.PoolParamId);
                dicItemGroupData[drGroup.Id] = new ItemGroupData(drGroup, poolParamData);
            }

            foreach (DRItem drItem in dtItem.GetAllDataRows())
            {
                if (!dicItemGroupData.TryGetValue(drItem.ItemGroupId, out ItemGroupData groupData))
                {
                    throw new System.Exception("Can not find ItemGroup id: " + drItem.ItemGroupId);
                }

                string assetName = dataAssetsPath.GetGodotAssetName(drItem.AssetId);
                dicItemData[drItem.Id] = new ItemData(drItem, assetName, groupData);
            }
        }

        public ItemData GetItemData(int id)
        {
            return dicItemData != null && dicItemData.TryGetValue(id, out ItemData data) ? data : null;
        }

        public ItemGroupData[] GetAllItemGroupData()
        {
            if (dicItemGroupData == null)
            {
                return System.Array.Empty<ItemGroupData>();
            }

            ItemGroupData[] results = new ItemGroupData[dicItemGroupData.Count];
            dicItemGroupData.Values.CopyTo(results, 0);
            return results;
        }

        protected override void OnUnload()
        {
            dtItem = null;
            dtItemGroup = null;
            dicItemData = null;
            dicItemGroupData = null;
        }
    }
}
