using System.Collections.Generic;
using Shefu.DataTable;

namespace Flower.Data
{
    public sealed class WaveElementData
    {
        private DRWaveElement dR;

        public int Id => dR.Id;
        public int EnemyId => dR.EnemyId;
        public float SpawnTime => dR.SpawnTime;

        public WaveElementData(DRWaveElement dR)
        {
            this.dR = dR;
        }
    }

    public sealed class WaveData
    {
        private DRWave dR;
        private WaveElementData[] elements;

        public int Id => dR.Id;
        public float FinishWaitTime => dR.FinishWaitTIme;
        public WaveElementData[] WaveElements => elements;

        public WaveData(DRWave dR, WaveElementData[] elements)
        {
            this.dR = dR;
            this.elements = elements;
        }
    }

    public sealed class DataWave : DataBase
    {
        private IDataTable<DRWave> dtWave;
        private IDataTable<DRWaveElement> dtElement;
        private Dictionary<int, WaveData> dicWaveData;
        private Dictionary<int, WaveElementData> dicElementData;

        protected override void OnPreload()
        {
            LoadDataTable("Wave");
            LoadDataTable("WaveElement");
        }

        protected override void OnLoad()
        {
            dtWave = GameEntry.DataTable.GetDataTable<DRWave>();
            dtElement = GameEntry.DataTable.GetDataTable<DRWaveElement>();
            if (dtWave == null || dtElement == null)
            {
                throw new System.Exception("Can not get data table Wave/WaveElement");
            }

            dicElementData = new Dictionary<int, WaveElementData>();
            foreach (DRWaveElement row in dtElement.GetAllDataRows())
            {
                dicElementData[row.Id] = new WaveElementData(row);
            }

            dicWaveData = new Dictionary<int, WaveData>();
            foreach (DRWave drWave in dtWave.GetAllDataRows())
            {
                // WaveElements is stored as int[start,end] range inclusive
                int[] range = drWave.WaveElements ?? System.Array.Empty<int>();
                List<WaveElementData> elements = new List<WaveElementData>();
                if (range.Length >= 2)
                {
                    for (int id = range[0]; id <= range[1]; id++)
                    {
                        if (dicElementData.TryGetValue(id, out WaveElementData el))
                        {
                            elements.Add(el);
                        }
                    }
                }
                else if (range.Length == 1 && dicElementData.TryGetValue(range[0], out WaveElementData single))
                {
                    elements.Add(single);
                }

                dicWaveData[drWave.Id] = new WaveData(drWave, elements.ToArray());
            }
        }

        public WaveData GetWaveData(int id)
        {
            return dicWaveData != null && dicWaveData.TryGetValue(id, out WaveData data) ? data : null;
        }

        protected override void OnUnload()
        {
            dtWave = null;
            dtElement = null;
            dicWaveData = null;
            dicElementData = null;
        }
    }
}
