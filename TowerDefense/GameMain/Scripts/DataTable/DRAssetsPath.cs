//------------------------------------------------------------
// TowerDefense (Godot / Shefu). Generated data row for AssetsPath.
// Port of Unity DRAssetsPath.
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
    /// AssetsPath 数据表行。
    /// </summary>
    public class DRAssetsPath : DataRowBase
    {
        private int m_Id = 0;

        public override int Id
        {
            get { return m_Id; }
        }

        public string AssetPath
        {
            get;
            private set;
        }

        public string ResourceGroupIndexs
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
            AssetPath = columnStrings[index++];
            ResourceGroupIndexs = columnStrings[index++];

            return true;
        }

        public override bool ParseDataRow(byte[] dataRowBytes, int startIndex, int length, object userData)
        {
            using (MemoryStream memoryStream = new MemoryStream(dataRowBytes, startIndex, length, false))
            using (BinaryReader binaryReader = new BinaryReader(memoryStream, Encoding.UTF8))
            {
                m_Id = binaryReader.Read7BitEncodedInt32();
                    AssetPath = binaryReader.ReadString();
                    ResourceGroupIndexs = binaryReader.ReadString();
            }

            return true;
        }
    }
}
