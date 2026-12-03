//------------------------------------------------------------
// TowerDefense (Godot / Shefu). Generated data row for SoundPlayParam.
// Port of Unity DRSoundPlayParam.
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
    /// SoundPlayParam 数据表行。
    /// </summary>
    public class DRSoundPlayParam : DataRowBase
    {
        private int m_Id = 0;

        public override int Id
        {
            get { return m_Id; }
        }

        public float Time
        {
            get;
            private set;
        }

        public bool Mute
        {
            get;
            private set;
        }

        public bool Loop
        {
            get;
            private set;
        }

        public int Priority
        {
            get;
            private set;
        }

        public float Volume
        {
            get;
            private set;
        }

        public float FadeInSeconds
        {
            get;
            private set;
        }

        public float Pitch
        {
            get;
            private set;
        }

        public float PanStereo
        {
            get;
            private set;
        }

        public float SpatialBlend
        {
            get;
            private set;
        }

        public float MaxDistance
        {
            get;
            private set;
        }

        public float DopplerLevel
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
            Time = float.Parse(columnStrings[index++]);
            Mute = bool.Parse(columnStrings[index++]);
            Loop = bool.Parse(columnStrings[index++]);
            Priority = int.Parse(columnStrings[index++]);
            Volume = float.Parse(columnStrings[index++]);
            FadeInSeconds = float.Parse(columnStrings[index++]);
            Pitch = float.Parse(columnStrings[index++]);
            PanStereo = float.Parse(columnStrings[index++]);
            SpatialBlend = float.Parse(columnStrings[index++]);
            MaxDistance = float.Parse(columnStrings[index++]);
            DopplerLevel = float.Parse(columnStrings[index++]);

            return true;
        }

        public override bool ParseDataRow(byte[] dataRowBytes, int startIndex, int length, object userData)
        {
            using (MemoryStream memoryStream = new MemoryStream(dataRowBytes, startIndex, length, false))
            using (BinaryReader binaryReader = new BinaryReader(memoryStream, Encoding.UTF8))
            {
                m_Id = binaryReader.Read7BitEncodedInt32();
                    Time = binaryReader.ReadSingle();
                    Mute = binaryReader.ReadBoolean();
                    Loop = binaryReader.ReadBoolean();
                    Priority = binaryReader.ReadInt32();
                    Volume = binaryReader.ReadSingle();
                    FadeInSeconds = binaryReader.ReadSingle();
                    Pitch = binaryReader.ReadSingle();
                    PanStereo = binaryReader.ReadSingle();
                    SpatialBlend = binaryReader.ReadSingle();
                    MaxDistance = binaryReader.ReadSingle();
                    DopplerLevel = binaryReader.ReadSingle();
            }

            return true;
        }
    }
}
