//------------------------------------------------------------
// TowerDefense (Godot / Shefu). Generated data row for Wave.
// Port of Unity DRWave.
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
    /// Wave 数据表行。
    /// </summary>
    public class DRWave : DataRowBase
    {
        private int m_Id = 0;

        public override int Id
        {
            get { return m_Id; }
        }

        public float FinishWaitTIme
        {
            get;
            private set;
        }

        public int[] WaveElements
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
            FinishWaitTIme = float.Parse(columnStrings[index++]);
            {
                string arr = columnStrings[index++];
                if (string.IsNullOrEmpty(arr))
                {
                    WaveElements = System.Array.Empty<int>();
                }
                else
                {
                    string[] parts = arr.Split(',');
                    WaveElements = new int[parts.Length];
                    for (int i = 0; i < parts.Length; i++)
                    {
                        WaveElements[i] = int.Parse(parts[i].Trim());
                    }
                }
            }

            return true;
        }

        public override bool ParseDataRow(byte[] dataRowBytes, int startIndex, int length, object userData)
        {
            using (MemoryStream memoryStream = new MemoryStream(dataRowBytes, startIndex, length, false))
            using (BinaryReader binaryReader = new BinaryReader(memoryStream, Encoding.UTF8))
            {
                m_Id = binaryReader.Read7BitEncodedInt32();
                    FinishWaitTIme = binaryReader.ReadSingle();
                    {
                        int n = binaryReader.ReadInt32();
                        WaveElements = new int[n];
                        for (int i = 0; i < n; i++) { WaveElements[i] = binaryReader.ReadInt32(); }
                    }
            }

            return true;
        }
    }
}
