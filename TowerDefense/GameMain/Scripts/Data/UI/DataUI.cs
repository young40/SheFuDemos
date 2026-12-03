using System.Collections.Generic;
using Shefu.DataTable;

namespace Flower.Data
{
    public sealed class UIGroupData
    {
        private DRUIGroup dRUIGroup;

        public int Id => dRUIGroup.Id;
        public string Name => dRUIGroup.Name;
        public int Depth => dRUIGroup.Depth;

        public UIGroupData(DRUIGroup dRUIGroup)
        {
            this.dRUIGroup = dRUIGroup;
        }
    }

    public sealed class UIData
    {
        private DRUIForm dRUIForm;
        private string godotAssetName;
        private UIGroupData uiGroupData;

        public int Id => dRUIForm.Id;
        public string Name => dRUIForm.Name;
        public UIGroupData UIGroupData => uiGroupData;
        public string AssetPath => godotAssetName;
        public bool AllowMultiInstance => dRUIForm.AllowMultiInstance;
        public bool PauseCoveredUIForm => dRUIForm.PauseCoveredUIForm;

        public UIData(DRUIForm dRUIForm, string godotAssetName, UIGroupData uiGroupData)
        {
            this.dRUIForm = dRUIForm;
            this.godotAssetName = godotAssetName;
            this.uiGroupData = uiGroupData;
        }
    }

    public sealed class DataUI : DataBase
    {
        private IDataTable<DRUIForm> dtUIForm;
        private IDataTable<DRUIGroup> dtUIGroup;
        private Dictionary<int, UIData> dicUIData;
        private Dictionary<int, UIGroupData> dicUIGroupData;

        protected override void OnPreload()
        {
            LoadDataTable("UIForm");
            LoadDataTable("UIGroup");
        }

        protected override void OnLoad()
        {
            dtUIForm = GameEntry.DataTable.GetDataTable<DRUIForm>();
            dtUIGroup = GameEntry.DataTable.GetDataTable<DRUIGroup>();
            if (dtUIForm == null || dtUIGroup == null)
            {
                throw new System.Exception("Can not get data table UIForm/UIGroup");
            }

            dicUIData = new Dictionary<int, UIData>();
            dicUIGroupData = new Dictionary<int, UIGroupData>();

            DataAssetsPath dataAssetsPath = GameEntry.Data.GetData<DataAssetsPath>();

            foreach (DRUIGroup drGroup in dtUIGroup.GetAllDataRows())
            {
                dicUIGroupData[drGroup.Id] = new UIGroupData(drGroup);
            }

            foreach (DRUIForm drUIForm in dtUIForm.GetAllDataRows())
            {
                if (!dicUIGroupData.TryGetValue(drUIForm.UIGroupId, out UIGroupData uiGroupData))
                {
                    throw new System.Exception("Can not find UIGroup id: " + drUIForm.UIGroupId);
                }

                string assetName = dataAssetsPath.GetGodotAssetName(drUIForm.AssetId);
                dicUIData[drUIForm.Id] = new UIData(drUIForm, assetName, uiGroupData);
            }
        }

        public UIData GetUIData(int id)
        {
            return dicUIData != null && dicUIData.TryGetValue(id, out UIData data) ? data : null;
        }

        public UIGroupData[] GetAllUIGroupData()
        {
            if (dicUIGroupData == null)
            {
                return System.Array.Empty<UIGroupData>();
            }

            UIGroupData[] results = new UIGroupData[dicUIGroupData.Count];
            dicUIGroupData.Values.CopyTo(results, 0);
            return results;
        }

        protected override void OnUnload()
        {
            dtUIForm = null;
            dtUIGroup = null;
            dicUIData = null;
            dicUIGroupData = null;
        }
    }
}
