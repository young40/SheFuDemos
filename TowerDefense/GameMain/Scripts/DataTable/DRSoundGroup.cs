//------------------------------------------------------------
// TowerDefense (Godot / Shefu). Generated data row for SoundGroup.
// Port of Unity DRSoundGroup.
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
    /// SoundGroup 数据表行。
    /// </summary>
    public class DRSoundGroup : DataRowBase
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

        public int SoundAgentCount
        {
            get;
            private set;
        }

        public bool AvoidBeingReplacedBySamePriority
        {
            get;
            private set;
        }

        public bool Mute
        {
            get;
            private set;
        }

        public float Volume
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
            SoundAgentCount = int.Parse(columnStrings[index++]);
            AvoidBeingReplacedBySamePriority = bool.Parse(columnStrings[index++]);
            Mute = bool.Parse(columnStrings[index++]);
            Volume = float.Parse(columnStrings[index++]);

            return true;
        }

        public override bool ParseDataRow(byte[] dataRowBytes, int startIndex, int length, object userData)
        {
            using (MemoryStream memoryStream = new MemoryStream(dataRowBytes, startIndex, length, false))
            using (BinaryReader binaryReader = new BinaryReader(memoryStream, Encoding.UTF8))
            {
                m_Id = binaryReader.Read7BitEncodedInt32();
                    Name = binaryReader.ReadString();
                    SoundAgentCount = binaryReader.ReadInt32();
                    AvoidBeingReplacedBySamePriority = binaryReader.ReadBoolean();
                    Mute = binaryReader.ReadBoolean();
                    Volume = binaryReader.ReadSingle();
            }

            return true;
        }
    }
}
