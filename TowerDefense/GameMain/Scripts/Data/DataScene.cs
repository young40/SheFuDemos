using System.Collections.Generic;
using Shefu.DataTable;

namespace Flower.Data
{
    public sealed class SceneData
    {
        private DRScene dRScene;
        private string godotAssetName;

        public int Id => dRScene.Id;
        public string AssetPath => godotAssetName;
        public string Procedure => dRScene.Procedure;

        public SceneData(DRScene dRScene, string godotAssetName)
        {
            this.dRScene = dRScene;
            this.godotAssetName = godotAssetName;
        }
    }

    public sealed class DataScene : DataBase
    {
        private IDataTable<DRScene> dtScene;
        private Dictionary<int, SceneData> dicSceneData;

        protected override void OnPreload()
        {
            LoadDataTable("Scene");
        }

        protected override void OnLoad()
        {
            dtScene = GameEntry.DataTable.GetDataTable<DRScene>();
            if (dtScene == null)
            {
                throw new System.Exception("Can not get data table Scene");
            }

            dicSceneData = new Dictionary<int, SceneData>();
            DataAssetsPath dataAssetsPath = GameEntry.Data.GetData<DataAssetsPath>();

            foreach (DRScene drScene in dtScene.GetAllDataRows())
            {
                string assetName = dataAssetsPath.GetGodotAssetName(drScene.AssetId);
                dicSceneData[drScene.Id] = new SceneData(drScene, assetName);
            }
        }

        public SceneData GetSceneData(int id)
        {
            return dicSceneData != null && dicSceneData.TryGetValue(id, out SceneData data) ? data : null;
        }

        protected override void OnUnload()
        {
            dtScene = null;
            dicSceneData = null;
        }
    }
}
