//------------------------------------------------------------
// TowerDefense (Godot / Shefu). Generated data row for TowerLevel.
// Port of Unity DRTowerLevel.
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
    /// TowerLevel 数据表行。
    /// </summary>
    public class DRTowerLevel : DataRowBase
    {
        private int m_Id = 0;

        public override int Id
        {
            get { return m_Id; }
        }

        public string DesId
        {
            get;
            private set;
        }

        public string UpgradeDesId
        {
            get;
            private set;
        }

        public int EntityId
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

        public float SpeedDownRate
        {
            get;
            private set;
        }

        public float EnergyRaise
        {
            get;
            private set;
        }

        public float EnergyRaiseRate
        {
            get;
            private set;
        }

        public int BuildEnergy
        {
            get;
            private set;
        }

        public int SellEnergy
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
            DesId = columnStrings[index++];
            UpgradeDesId = columnStrings[index++];
            EntityId = int.Parse(columnStrings[index++]);
            ProjectileData = int.Parse(columnStrings[index++]);
            FireRate = float.Parse(columnStrings[index++]);
            Range = float.Parse(columnStrings[index++]);
            SpeedDownRate = float.Parse(columnStrings[index++]);
            EnergyRaise = float.Parse(columnStrings[index++]);
            EnergyRaiseRate = float.Parse(columnStrings[index++]);
            BuildEnergy = int.Parse(columnStrings[index++]);
            SellEnergy = int.Parse(columnStrings[index++]);

            return true;
        }

        public override bool ParseDataRow(byte[] dataRowBytes, int startIndex, int length, object userData)
        {
            using (MemoryStream memoryStream = new MemoryStream(dataRowBytes, startIndex, length, false))
            using (BinaryReader binaryReader = new BinaryReader(memoryStream, Encoding.UTF8))
            {
                m_Id = binaryReader.Read7BitEncodedInt32();
                    DesId = binaryReader.ReadString();
                    UpgradeDesId = binaryReader.ReadString();
                    EntityId = binaryReader.ReadInt32();
                    ProjectileData = binaryReader.ReadInt32();
                    FireRate = binaryReader.ReadSingle();
                    Range = binaryReader.ReadSingle();
                    SpeedDownRate = binaryReader.ReadSingle();
                    EnergyRaise = binaryReader.ReadSingle();
                    EnergyRaiseRate = binaryReader.ReadSingle();
                    BuildEnergy = binaryReader.ReadInt32();
                    SellEnergy = binaryReader.ReadInt32();
            }

            return true;
        }
    }
}
