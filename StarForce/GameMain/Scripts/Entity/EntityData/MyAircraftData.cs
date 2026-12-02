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
    /// 玩家飞机实体数据。
    /// </summary>
    public class MyAircraftData : AircraftData
    {
        private string m_Name = null;

        public MyAircraftData(int entityId, int typeId)
            : base(entityId, typeId, CampType.Player)
        {
        }

        /// <summary>
        /// 角色名称。
        /// </summary>
        public string Name
        {
            get { return m_Name; }
            set { m_Name = value; }
        }
    }
}
