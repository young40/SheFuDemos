//------------------------------------------------------------
// TowerDefense (Godot / Shefu). Generated data row for Level.
// Port of Unity DRLevel.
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
    /// Level 数据表行。
    /// </summary>
    public class DRLevel : DataRowBase
    {
        private int m_Id = 0;

        public override int Id
        {
            get { return m_Id; }
        }

        public string NameId
        {
            get;
            private set;
        }

        public string DescriptionId
        {
            get;
            private set;
        }

        public int SceneId
        {
            get;
            private set;
        }

        public string ResourceGroupName
        {
            get;
            private set;
        }

        public int InitEnergy
        {
            get;
            private set;
        }

        public Godot.Vector3 PlayerPosition
        {
            get;
            private set;
        }

        public Godot.Vector3 PlayerQuaternion
        {
            get;
            private set;
        }

        public int[] WaveIds
        {
            get;
            private set;
        }

        public int[] AllowTowers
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
            NameId = columnStrings[index++];
            DescriptionId = columnStrings[index++];
            SceneId = int.Parse(columnStrings[index++]);
            ResourceGroupName = columnStrings[index++];
            InitEnergy = int.Parse(columnStrings[index++]);
            {
                string[] v = columnStrings[index++].Split(',');
                PlayerPosition = new Godot.Vector3(float.Parse(v[0]), float.Parse(v[1]), float.Parse(v[2]));
            }
            {
                string[] v = columnStrings[index++].Split(',');
                PlayerQuaternion = new Godot.Vector3(float.Parse(v[0]), float.Parse(v[1]), float.Parse(v[2]));
            }
            {
                string arr = columnStrings[index++];
                if (string.IsNullOrEmpty(arr))
                {
                    WaveIds = System.Array.Empty<int>();
                }
                else
                {
                    string[] parts = arr.Split(',');
                    WaveIds = new int[parts.Length];
                    for (int i = 0; i < parts.Length; i++)
                    {
                        WaveIds[i] = int.Parse(parts[i].Trim());
                    }
                }
            }
            {
                string arr = columnStrings[index++];
                if (string.IsNullOrEmpty(arr))
                {
                    AllowTowers = System.Array.Empty<int>();
                }
                else
                {
                    string[] parts = arr.Split(',');
                    AllowTowers = new int[parts.Length];
                    for (int i = 0; i < parts.Length; i++)
                    {
                        AllowTowers[i] = int.Parse(parts[i].Trim());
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
                    NameId = binaryReader.ReadString();
                    DescriptionId = binaryReader.ReadString();
                    SceneId = binaryReader.ReadInt32();
                    ResourceGroupName = binaryReader.ReadString();
                    InitEnergy = binaryReader.ReadInt32();
                    PlayerPosition = new Godot.Vector3(binaryReader.ReadSingle(), binaryReader.ReadSingle(), binaryReader.ReadSingle());
                    PlayerQuaternion = new Godot.Vector3(binaryReader.ReadSingle(), binaryReader.ReadSingle(), binaryReader.ReadSingle());
                    {
                        int n = binaryReader.ReadInt32();
                        WaveIds = new int[n];
                        for (int i = 0; i < n; i++) { WaveIds[i] = binaryReader.ReadInt32(); }
                    }
                    {
                        int n = binaryReader.ReadInt32();
                        AllowTowers = new int[n];
                        for (int i = 0; i < n; i++) { AllowTowers[i] = binaryReader.ReadInt32(); }
                    }
            }

            return true;
        }
    }
}
