using System.Collections.Generic;
using Godot;
using Shefu.DataTable;

namespace Flower.Data
{
    // LevelData 类型定义见 LevelData.cs（此处勿重复声明）。

    public sealed class DataLevel : DataBase
    {
        private IDataTable<DRLevel> dtLevel;
        private Dictionary<int, LevelData> dicLevelData;
        private LevelData[] levelDatas;

        public EnumLevelState LevelState { get; set; } = EnumLevelState.None;
        public LevelData CurrentLevel { get; set; }
        public int CurrentLevelId { get; set; }
        public int LastLevelId { get; set; }

        protected override void OnPreload()
        {
            LoadDataTable("Level");
        }

        protected override void OnLoad()
        {
            dtLevel = GameEntry.DataTable.GetDataTable<DRLevel>();
            if (dtLevel == null)
            {
                throw new System.Exception("Can not get data table Level");
            }

            dicLevelData = new Dictionary<int, LevelData>();
            DataScene dataScene = GameEntry.Data.GetData<DataScene>();
            DataWave dataWave = GameEntry.Data.GetData<DataWave>();

            DRLevel[] rows = dtLevel.GetAllDataRows();
            levelDatas = new LevelData[rows.Length];
            for (int i = 0; i < rows.Length; i++)
            {
                SceneData sceneData = dataScene.GetSceneData(rows[i].SceneId);

                int[] waveIds = rows[i].WaveIds ?? System.Array.Empty<int>();
                WaveData[] waveDatas = new WaveData[waveIds.Length];
                for (int w = 0; w < waveIds.Length; w++)
                {
                    waveDatas[w] = dataWave.GetWaveData(waveIds[w]);
                }

                LevelData levelData = new LevelData(rows[i], waveDatas, sceneData);
                dicLevelData[rows[i].Id] = levelData;
                levelDatas[i] = levelData;
            }
        }

        public LevelData GetLevelData(int id)
        {
            return dicLevelData != null && dicLevelData.TryGetValue(id, out LevelData data) ? data : null;
        }

        public LevelData[] GetAllLevelData()
        {
            return levelDatas ?? System.Array.Empty<LevelData>();
        }

        public int GetLevelStarRecord(int levelId)
        {
            return GameEntry.Setting.GetInt(string.Format(Constant.Setting.LevelStarRecord, levelId), 0);
        }

        public void SetLevelStarRecord(int levelId, int star)
        {
            int old = GetLevelStarRecord(levelId);
            if (star > old)
            {
                GameEntry.Setting.SetInt(string.Format(Constant.Setting.LevelStarRecord, levelId), star);
                GameEntry.Setting.Save();
            }
        }

        public void GameSuccess()
        {
            if (CurrentLevel == null)
            {
                return;
            }

            DataPlayer player = GameEntry.Data.GetData<DataPlayer>();
            int star = 0;
            int star1 = GameEntry.Config.GetInt(Constant.Config.LevelStar1, 3);
            int star2 = GameEntry.Config.GetInt(Constant.Config.LevelStar2, 8);
            int star3 = GameEntry.Config.GetInt(Constant.Config.LevelStar3, 10);

            float hpRatio = player.MaxHP > 0 ? (float)player.HP / player.MaxHP : 0f;
            int starScore = (int)(hpRatio * 10f);
            if (starScore >= star3) star = 3;
            else if (starScore >= star2) star = 2;
            else if (starScore >= star1) star = 1;

            SetLevelStarRecord(CurrentLevel.Id, star);
            LevelState = EnumLevelState.Win;
            GameEntry.Event.FireNow(this, GameoverEventArgs.Create(EnumGameOverType.Win, star));
        }

        public void GameFail()
        {
            LevelState = EnumLevelState.Lose;
            GameEntry.Event.FireNow(this, GameoverEventArgs.Create(EnumGameOverType.Fail, 0));
        }

        protected override void OnUnload()
        {
            dtLevel = null;
            dicLevelData = null;
            levelDatas = null;
            CurrentLevel = null;
        }
    }
}
