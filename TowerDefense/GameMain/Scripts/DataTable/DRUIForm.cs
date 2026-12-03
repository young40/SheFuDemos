//------------------------------------------------------------
// TowerDefense (Godot / Shefu). Generated data row for UIForm.
// Port of Unity DRUIForm.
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
    /// UIForm 数据表行。
    /// </summary>
    public class DRUIForm : DataRowBase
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

        public int UIGroupId
        {
            get;
            private set;
        }

        public int AssetId
        {
            get;
            private set;
        }

        public bool AllowMultiInstance
        {
            get;
            private set;
        }

        public bool PauseCoveredUIForm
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
            UIGroupId = int.Parse(columnStrings[index++]);
            AssetId = int.Parse(columnStrings[index++]);
            AllowMultiInstance = bool.Parse(columnStrings[index++]);
            PauseCoveredUIForm = bool.Parse(columnStrings[index++]);

            return true;
        }

        public override bool ParseDataRow(byte[] dataRowBytes, int startIndex, int length, object userData)
        {
            using (MemoryStream memoryStream = new MemoryStream(dataRowBytes, startIndex, length, false))
            using (BinaryReader binaryReader = new BinaryReader(memoryStream, Encoding.UTF8))
            {
                m_Id = binaryReader.Read7BitEncodedInt32();
                    Name = binaryReader.ReadString();
                    UIGroupId = binaryReader.ReadInt32();
                    AssetId = binaryReader.ReadInt32();
                    AllowMultiInstance = binaryReader.ReadBoolean();
                    PauseCoveredUIForm = binaryReader.ReadBoolean();
            }

            return true;
        }
    }
}
