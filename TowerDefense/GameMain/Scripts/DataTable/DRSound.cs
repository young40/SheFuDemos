//------------------------------------------------------------
// TowerDefense (Godot / Shefu). Generated data row for Sound.
// Port of Unity DRSound.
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
    /// Sound 数据表行。
    /// </summary>
    public class DRSound : DataRowBase
    {
        private int m_Id = 0;

        public override int Id
        {
            get { return m_Id; }
        }

        public string Name
        {
            get;
            private set;
        }

        public int AssetId
        {
            get;
            private set;
        }

        public int SoundGroupId
        {
            get;
            private set;
        }

        public int SoundPlayParamId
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
            Name = columnStrings[index++];
            AssetId = int.Parse(columnStrings[index++]);
            SoundGroupId = int.Parse(columnStrings[index++]);
            SoundPlayParamId = int.Parse(columnStrings[index++]);

            return true;
        }

        public override bool ParseDataRow(byte[] dataRowBytes, int startIndex, int length, object userData)
        {
            using (MemoryStream memoryStream = new MemoryStream(dataRowBytes, startIndex, length, false))
            using (BinaryReader binaryReader = new BinaryReader(memoryStream, Encoding.UTF8))
            {
                m_Id = binaryReader.Read7BitEncodedInt32();
                    Name = binaryReader.ReadString();
                    AssetId = binaryReader.ReadInt32();
                    SoundGroupId = binaryReader.ReadInt32();
                    SoundPlayParamId = binaryReader.ReadInt32();
            }

            return true;
        }
    }
}
