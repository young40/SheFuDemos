//------------------------------------------------------------
// Game Framework
// Copyright (c) 2013-2021 Jiang Yin. All rights reserved.
// Homepage: https://gameframework.cn/
//------------------------------------------------------------
// Ported to Shefu (StarForce -> Godot/.NET). L3 demo entity data.
// Reads DRThruster row.

using Shefu.DataTable;
using Shefu.Runtime;
using System;

namespace StarForce
{
    /// <summary>
    /// 推进器实体数据。
    /// </summary>
    public class ThrusterData : AccessoryObjectData
    {
        private float m_Speed = 0f;

        public ThrusterData(int entityId, int typeId, int ownerId, CampType ownerCamp)
            : base(entityId, typeId, ownerId, ownerCamp)
        {
            IDataTable<DRThruster> dtThruster = Shefu.Runtime.GameEntry.GetComponent<DataTableComponent>().GetDataTable<DRThruster>();
            DRThruster drThruster = dtThruster.GetDataRow(TypeId);
            if (drThruster == null)
            {
                return;
            }

            m_Speed = drThruster.Speed;
        }

        /// <summary>
        /// 速度。
        /// </summary>
        public float Speed
        {
            get { return m_Speed; }
        }
    }
}
