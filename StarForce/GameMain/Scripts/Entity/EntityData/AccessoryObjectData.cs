//------------------------------------------------------------
// Game Framework
// Copyright (c) 2013-2021 Jiang Yin. All rights reserved.
// Homepage: https://gameframework.cn/
//------------------------------------------------------------
// Ported to Shefu (StarForce -> Godot/.NET). L3 demo entity data.

using System;

namespace StarForce
{
    /// <summary>
    /// 配件实体数据（推进器、武器、装甲等挂载在载体上的实体）。
    /// </summary>
    public abstract class AccessoryObjectData : EntityData
    {
        private int m_OwnerId = 0;
        private CampType m_OwnerCamp = CampType.Unknown;

        public AccessoryObjectData(int entityId, int typeId, int ownerId, CampType ownerCamp)
            : base(entityId, typeId)
        {
            m_OwnerId = ownerId;
            m_OwnerCamp = ownerCamp;
        }

        /// <summary>
        /// 拥有者编号。
        /// </summary>
        public int OwnerId
        {
            get { return m_OwnerId; }
        }

        /// <summary>
        /// 拥有者阵营。
        /// </summary>
        public CampType OwnerCamp
        {
            get { return m_OwnerCamp; }
        }
    }
}
