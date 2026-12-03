//------------------------------------------------------------
// TowerDefense (Godot / Shefu). Generated data row for Enemy.
// Port of Unity DREnemy.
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
    /// Enemy 数据表行。
    /// </summary>
    public class DREnemy : DataRowBase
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

        public int EntityId
        {
            get;
            private set;
        }

        public string Type
        {
            get;
            private set;
        }

        public float MaxHP
        {
            get;
            private set;
        }

        public int Damage
        {
            get;
            private set;
        }

        public float TowerDamage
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

        public int ProjectileData
        {
            get;
            private set;
        }

        public float FireRate
        {
            get;
            private set;
        }

        public float Range
        {
            get;
            private set;
        }

        public bool IsMultiAttack
        {
            get;
            private set;
        }

        public float Speed
        {
            get;
            private set;
        }

        public float AddEnergy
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
            EntityId = int.Parse(columnStrings[index++]);
            Type = columnStrings[index++];
            MaxHP = float.Parse(columnStrings[index++]);
            Damage = int.Parse(columnStrings[index++]);
            TowerDamage = float.Parse(columnStrings[index++]);
            ProjectileEntityId = int.Parse(columnStrings[index++]);
            ProjectileType = columnStrings[index++];
            ProjectileData = int.Parse(columnStrings[index++]);
            FireRate = float.Parse(columnStrings[index++]);
            Range = float.Parse(columnStrings[index++]);
            IsMultiAttack = bool.Parse(columnStrings[index++]);
            Speed = float.Parse(columnStrings[index++]);
            AddEnergy = float.Parse(columnStrings[index++]);

            return true;
        }

        public override bool ParseDataRow(byte[] dataRowBytes, int startIndex, int length, object userData)
        {
            using (MemoryStream memoryStream = new MemoryStream(dataRowBytes, startIndex, length, false))
            using (BinaryReader binaryReader = new BinaryReader(memoryStream, Encoding.UTF8))
            {
                m_Id = binaryReader.Read7BitEncodedInt32();
                    NameId = binaryReader.ReadString();
                    EntityId = binaryReader.ReadInt32();
                    Type = binaryReader.ReadString();
                    MaxHP = binaryReader.ReadSingle();
                    Damage = binaryReader.ReadInt32();
                    TowerDamage = binaryReader.ReadSingle();
                    ProjectileEntityId = binaryReader.ReadInt32();
                    ProjectileType = binaryReader.ReadString();
                    ProjectileData = binaryReader.ReadInt32();
                    FireRate = binaryReader.ReadSingle();
                    Range = binaryReader.ReadSingle();
                    IsMultiAttack = binaryReader.ReadBoolean();
                    Speed = binaryReader.ReadSingle();
                    AddEnergy = binaryReader.ReadSingle();
            }

            return true;
        }
    }
}
