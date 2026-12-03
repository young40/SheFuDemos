//------------------------------------------------------------
// TowerDefense (Godot / Shefu). Generated data row for WaveElement.
// Port of Unity DRWaveElement.
//------------------------------------------------------------

using Godot;
using Shefu;
using Shefu.Runtime;
using System;
using System.IO;
using System.Text;

namespace Flower
{
    /// <summary>
    /// WaveElement 数据表行。
    /// </summary>
    public class DRWaveElement : DataRowBase
    {
        private int m_Id = 0;

        public override int Id
        {
            get { return m_Id; }
        }

        public int EnemyId
        {
            get;
            private set;
        }

        public float SpawnTime
        {
            get;
            private set;
        }

        public override bool ParseDataRow(string dataRowString, object userData)
        {
            string[] columnStrings = dataRowString.Split(DataTableExtension.DataSplitSeparators);
            for (int i = 0; i < columnStrings.Length; i++)
            {
                columnStrings[i] = columnStrings[i].Trim(DataTableExtension.DataTrimSeparators);
            }

            int index = 0;
            index++; // remark
            m_Id = int.Parse(columnStrings[index++]);
            index++; // remark
            EnemyId = int.Parse(columnStrings[index++]);
            SpawnTime = float.Parse(columnStrings[index++]);

            return true;
        }

        public override bool ParseDataRow(byte[] dataRowBytes, int startIndex, int length, object userData)
        {
            using (MemoryStream memoryStream = new MemoryStream(dataRowBytes, startIndex, length, false))
            using (BinaryReader binaryReader = new BinaryReader(memoryStream, Encoding.UTF8))
            {
                m_Id = binaryReader.Read7BitEncodedInt32();
                    EnemyId = binaryReader.ReadInt32();
                    SpawnTime = binaryReader.ReadSingle();
            }

            return true;
        }
    }
}
