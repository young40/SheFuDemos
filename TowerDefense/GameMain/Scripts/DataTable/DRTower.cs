//------------------------------------------------------------
// TowerDefense (Godot / Shefu). Generated data row for Tower.
// Port of Unity DRTower.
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
    /// Tower 数据表行。
    /// </summary>
    public class DRTower : DataRowBase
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

        public string Icon
        {
            get;
            private set;
        }

        public int PreviewEntityId
        {
            get;
            private set;
        }

        public int EntityId
        {
            get;
            private set;
        }

        public int ProjectileEntityId
        {
            get;
            private set;
        }

        public string ProjectileType
        {
            get;
            private set;
        }

        public bool IsMultiAttack
        {
            get;
            private set;
        }

        public float MaxHP
        {
            get;
            private set;
        }

        public int[] Dimensions
        {
            get;
            private set;
        }

        public string Type
        {
            get;
            private set;
        }

        public int[] Levels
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
            Icon = columnStrings[index++];
            PreviewEntityId = int.Parse(columnStrings[index++]);
            EntityId = int.Parse(columnStrings[index++]);
            ProjectileEntityId = int.Parse(columnStrings[index++]);
            ProjectileType = columnStrings[index++];
            IsMultiAttack = bool.Parse(columnStrings[index++]);
            MaxHP = float.Parse(columnStrings[index++]);
            {
                string arr = columnStrings[index++];
                if (string.IsNullOrEmpty(arr))
                {
                    Dimensions = System.Array.Empty<int>();
                }
                else
                {
                    string[] parts = arr.Split(',');
                    Dimensions = new int[parts.Length];
                    for (int i = 0; i < parts.Length; i++)
                    {
                        Dimensions[i] = int.Parse(parts[i].Trim());
                    }
                }
            }
            Type = columnStrings[index++];
            {
                string arr = columnStrings[index++];
                if (string.IsNullOrEmpty(arr))
                {
                    Levels = System.Array.Empty<int>();
                }
                else
                {
                    string[] parts = arr.Split(',');
                    Levels = new int[parts.Length];
                    for (int i = 0; i < parts.Length; i++)
                    {
                        Levels[i] = int.Parse(parts[i].Trim());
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
                    Icon = binaryReader.ReadString();
                    PreviewEntityId = binaryReader.ReadInt32();
                    EntityId = binaryReader.ReadInt32();
                    ProjectileEntityId = binaryReader.ReadInt32();
                    ProjectileType = binaryReader.ReadString();
                    IsMultiAttack = binaryReader.ReadBoolean();
                    MaxHP = binaryReader.ReadSingle();
                    {
                        int n = binaryReader.ReadInt32();
                        Dimensions = new int[n];
                        for (int i = 0; i < n; i++) { Dimensions[i] = binaryReader.ReadInt32(); }
                    }
                    Type = binaryReader.ReadString();
                    {
                        int n = binaryReader.ReadInt32();
                        Levels = new int[n];
                        for (int i = 0; i < n; i++) { Levels[i] = binaryReader.ReadInt32(); }
                    }
            }

            return true;
        }
    }
}
