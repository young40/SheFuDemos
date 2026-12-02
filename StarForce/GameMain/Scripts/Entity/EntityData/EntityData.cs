//------------------------------------------------------------
// Game Framework
// Copyright (c) 2013-2021 Jiang Yin. All rights reserved.
// Homepage: https://gameframework.cn/
//------------------------------------------------------------
// Ported to Shefu (StarForce -> Godot/.NET). L3 demo entity data.
// MonoBehaviour-coupled data -> plain Godot/.NET data (Vector3/Quaternion from Godot).

using Godot;
using System;

namespace StarForce
{
    /// <summary>
    /// 实体数据。
    /// </summary>
    public abstract class EntityData
    {
        private int m_Id = 0;
        private int m_TypeId = 0;
        private Vector3 m_Position = Vector3.Zero;
        private Quaternion m_Rotation = Quaternion.Identity;

        public EntityData(int entityId, int typeId)
        {
            m_Id = entityId;
            m_TypeId = typeId;
        }

        /// <summary>
        /// 实体编号。
        /// </summary>
        public int Id
        {
            get { return m_Id; }
        }

        /// <summary>
        /// 实体类型编号。
        /// </summary>
        public int TypeId
        {
            get { return m_TypeId; }
        }

        /// <summary>
        /// 实体位置。
        /// </summary>
        public Vector3 Position
        {
            get { return m_Position; }
            set { m_Position = value; }
        }

        /// <summary>
        /// 实体朝向。
        /// </summary>
        public Quaternion Rotation
        {
            get { return m_Rotation; }
            set { m_Rotation = value; }
        }
    }
}
