//------------------------------------------------------------
// Game Framework
// Copyright (c) 2013-2021 Jiang Yin. All rights reserved.
// Homepage: https://gameframework.cn/
//------------------------------------------------------------
// Ported to Shefu (StarForce -> Godot/.NET). L3 demo entity data.
// Reads DRArmor row.

using Shefu.DataTable;
using Shefu.Runtime;
using System;

namespace StarForce
{
    /// <summary>
    /// 装甲实体数据。
    /// </summary>
    public class ArmorData : AccessoryObjectData
    {
        private int m_MaxHP = 0;
        private int m_Defense = 0;

        public ArmorData(int entityId, int typeId, int ownerId, CampType ownerCamp)
            : base(entityId, typeId, ownerId, ownerCamp)
        {
            IDataTable<DRArmor> dtArmor = Shefu.Runtime.GameEntry.GetComponent<DataTableComponent>().GetDataTable<DRArmor>();
            DRArmor drArmor = dtArmor.GetDataRow(TypeId);
            if (drArmor == null)
            {
                return;
            }

            m_MaxHP = drArmor.MaxHP;
            m_Defense = drArmor.Defense;
        }

        /// <summary>
        /// 最大生命。
        /// </summary>
        public int MaxHP
        {
            get { return m_MaxHP; }
        }

        /// <summary>
        /// 防御力。
        /// </summary>
        public int Defense
        {
            get { return m_Defense; }
        }
    }
}
