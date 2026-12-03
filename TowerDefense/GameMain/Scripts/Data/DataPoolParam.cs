using System.Collections.Generic;
using Shefu.DataTable;

namespace Flower.Data
{
    public sealed class PoolParamData
    {
        private DRPoolParam dRPoolParam;

        public int Id => dRPoolParam.Id;
        public string GroupName => dRPoolParam.GroupName;
        public float InstanceAutoReleaseInterval => dRPoolParam.InstanceAutoReleaseInterval;
        public int InstanceCapacity => dRPoolParam.InstanceCapacity;
        public float InstanceExpireTime => dRPoolParam.InstanceExpireTime;
        public int InstancePriority => dRPoolParam.InstancePriority;

        public PoolParamData(DRPoolParam dRPoolParam)
        {
            this.dRPoolParam = dRPoolParam;
        }
    }

    public sealed class DataPoolParam : DataBase
    {
        private IDataTable<DRPoolParam> dtPoolParam;
        private Dictionary<int, PoolParamData> dicPoolParam;

        protected override void OnPreload()
        {
            LoadDataTable("PoolParam");
        }

        protected override void OnLoad()
        {
            dtPoolParam = GameEntry.DataTable.GetDataTable<DRPoolParam>();
            if (dtPoolParam == null)
            {
                throw new System.Exception("Can not get data table PoolParam");
            }

            dicPoolParam = new Dictionary<int, PoolParamData>();
            foreach (DRPoolParam row in dtPoolParam.GetAllDataRows())
            {
                dicPoolParam[row.Id] = new PoolParamData(row);
            }
        }

        public PoolParamData GetPoolParamData(int id)
        {
            return dicPoolParam != null && dicPoolParam.TryGetValue(id, out PoolParamData data) ? data : null;
        }

        public PoolParamData[] GetAllPoolParamData()
        {
            if (dicPoolParam == null)
            {
                return System.Array.Empty<PoolParamData>();
            }

            PoolParamData[] results = new PoolParamData[dicPoolParam.Count];
            dicPoolParam.Values.CopyTo(results, 0);
            return results;
        }

        protected override void OnUnload()
        {
            dtPoolParam = null;
            dicPoolParam = null;
        }
    }

    public sealed class AssetsPathData
    {
        private DRAssetsPath dRAssetsPath;

        public int Id => dRAssetsPath.Id;
        public string AssetPath => dRAssetsPath.AssetPath;
        public string GodotAssetName => AssetPathUtility.ToGodotAssetName(dRAssetsPath.AssetPath);
        public string GodotResPath => AssetPathUtility.ToGodotResPath(dRAssetsPath.AssetPath);

        public AssetsPathData(DRAssetsPath dRAssetsPath)
        {
            this.dRAssetsPath = dRAssetsPath;
        }
    }

    public sealed class DataAssetsPath : DataBase
    {
        private IDataTable<DRAssetsPath> dtAssetsPath;
        private Dictionary<int, AssetsPathData> dicAssetsPath;

        protected override void OnPreload()
        {
            LoadDataTable("AssetsPath");
        }

        protected override void OnLoad()
        {
            dtAssetsPath = GameEntry.DataTable.GetDataTable<DRAssetsPath>();
            if (dtAssetsPath == null)
            {
                throw new System.Exception("Can not get data table AssetsPath");
            }

            dicAssetsPath = new Dictionary<int, AssetsPathData>();
            foreach (DRAssetsPath row in dtAssetsPath.GetAllDataRows())
            {
                dicAssetsPath[row.Id] = new AssetsPathData(row);
            }
        }

        public AssetsPathData GetAssetsPathData(int id)
        {
            return dicAssetsPath != null && dicAssetsPath.TryGetValue(id, out AssetsPathData data) ? data : null;
        }

        public string GetGodotAssetName(int assetsId)
        {
            AssetsPathData data = GetAssetsPathData(assetsId);
            return data?.GodotAssetName;
        }

        protected override void OnUnload()
        {
            dtAssetsPath = null;
            dicAssetsPath = null;
        }
    }
}
