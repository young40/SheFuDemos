using System.Collections.Generic;
using Shefu.DataTable;

namespace Flower.Data
{
    public sealed class SoundGroupData
    {
        private DRSoundGroup dRSoundGroup;

        public int Id => dRSoundGroup.Id;
        public string Name => dRSoundGroup.Name;
        public int SoundAgentCount => dRSoundGroup.SoundAgentCount;
        public bool AvoidBeingReplacedBySamePriority => dRSoundGroup.AvoidBeingReplacedBySamePriority;
        public bool Mute => dRSoundGroup.Mute;
        public float Volume => dRSoundGroup.Volume;

        public SoundGroupData(DRSoundGroup dRSoundGroup)
        {
            this.dRSoundGroup = dRSoundGroup;
        }
    }

    public sealed class SoundPlayParamData
    {
        private DRSoundPlayParam dR;

        public int Id => dR.Id;
        public float Time => dR.Time;
        public bool Mute => dR.Mute;
        public bool Loop => dR.Loop;
        public int Priority => dR.Priority;
        public float Volume => dR.Volume;
        public float FadeInSeconds => dR.FadeInSeconds;
        public float Pitch => dR.Pitch;
        public float PanStereo => dR.PanStereo;
        public float SpatialBlend => dR.SpatialBlend;
        public float MaxDistance => dR.MaxDistance;
        public float DopplerLevel => dR.DopplerLevel;

        public SoundPlayParamData(DRSoundPlayParam dR)
        {
            this.dR = dR;
        }
    }

    public sealed class SoundData
    {
        private DRSound dRSound;
        private string godotAssetName;
        private SoundGroupData soundGroupData;
        private SoundPlayParamData playParamData;

        public int Id => dRSound.Id;
        public string Name => dRSound.Name;
        public string AssetPath => godotAssetName;
        public SoundGroupData SoundGroupData => soundGroupData;
        public SoundPlayParamData SoundPlayParamData => playParamData;

        public SoundData(DRSound dRSound, string godotAssetName, SoundGroupData soundGroupData, SoundPlayParamData playParamData)
        {
            this.dRSound = dRSound;
            this.godotAssetName = godotAssetName;
            this.soundGroupData = soundGroupData;
            this.playParamData = playParamData;
        }
    }

    public sealed class DataSound : DataBase
    {
        private IDataTable<DRSound> dtSound;
        private IDataTable<DRSoundGroup> dtSoundGroup;
        private IDataTable<DRSoundPlayParam> dtSoundPlayParam;
        private Dictionary<int, SoundData> dicSoundData;
        private Dictionary<int, SoundGroupData> dicSoundGroupData;

        protected override void OnPreload()
        {
            LoadDataTable("Sound");
            LoadDataTable("SoundGroup");
            LoadDataTable("SoundPlayParam");
        }

        protected override void OnLoad()
        {
            dtSound = GameEntry.DataTable.GetDataTable<DRSound>();
            dtSoundGroup = GameEntry.DataTable.GetDataTable<DRSoundGroup>();
            dtSoundPlayParam = GameEntry.DataTable.GetDataTable<DRSoundPlayParam>();
            if (dtSound == null || dtSoundGroup == null || dtSoundPlayParam == null)
            {
                throw new System.Exception("Can not get data table Sound/SoundGroup/SoundPlayParam");
            }

            dicSoundData = new Dictionary<int, SoundData>();
            dicSoundGroupData = new Dictionary<int, SoundGroupData>();

            DataAssetsPath dataAssetsPath = GameEntry.Data.GetData<DataAssetsPath>();

            foreach (DRSoundGroup drGroup in dtSoundGroup.GetAllDataRows())
            {
                dicSoundGroupData[drGroup.Id] = new SoundGroupData(drGroup);
            }

            foreach (DRSound drSound in dtSound.GetAllDataRows())
            {
                if (!dicSoundGroupData.TryGetValue(drSound.SoundGroupId, out SoundGroupData groupData))
                {
                    throw new System.Exception("Can not find SoundGroup id: " + drSound.SoundGroupId);
                }

                DRSoundPlayParam drParam = dtSoundPlayParam.GetDataRow(drSound.SoundPlayParamId);
                SoundPlayParamData paramData = drParam != null ? new SoundPlayParamData(drParam) : null;
                string assetName = dataAssetsPath.GetGodotAssetName(drSound.AssetId);
                dicSoundData[drSound.Id] = new SoundData(drSound, assetName, groupData, paramData);
            }
        }

        public SoundData GetSoundData(int id)
        {
            return dicSoundData != null && dicSoundData.TryGetValue(id, out SoundData data) ? data : null;
        }

        public SoundGroupData[] GetAllSoundGroupData()
        {
            if (dicSoundGroupData == null)
            {
                return System.Array.Empty<SoundGroupData>();
            }

            SoundGroupData[] results = new SoundGroupData[dicSoundGroupData.Count];
            dicSoundGroupData.Values.CopyTo(results, 0);
            return results;
        }

        protected override void OnUnload()
        {
            dtSound = null;
            dtSoundGroup = null;
            dtSoundPlayParam = null;
            dicSoundData = null;
            dicSoundGroupData = null;
        }
    }
}
