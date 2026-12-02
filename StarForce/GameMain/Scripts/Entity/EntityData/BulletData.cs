//------------------------------------------------------------
// Game Framework
// Copyright (c) 2013-2021 Jiang Yin. All rights reserved.
// Homepage: https://gameframework.cn/
//------------------------------------------------------------
// Ported to Shefu (StarForce -> Godot/.NET). L3 demo entity data.

using Godot;
using System;

namespace StarForce
{
    /// <summary>
    /// 子弹实体数据。
    /// </summary>
    public class BulletData : EntityData
    {
        private int m_OwnerId = 0;
        private CampType m_OwnerCamp = CampType.Unknown;
        private int m_Attack = 0;
        private float m_Speed = 0f;
        private Vector3 m_Target = Vector3.Zero;

        public BulletData(int entityId, int typeId, int ownerId, CampType ownerCamp, int attack, float speed)
            : base(entityId, typeId)
        {
            m_OwnerId = ownerId;
            m_OwnerCamp = ownerCamp;
            m_Attack = attack;
            m_Speed = speed;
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

        /// <summary>
        /// 攻击力。
        /// </summary>
        public int Attack
        {
            get { return m_Attack; }
        }

        /// <summary>
        /// 速度。
        /// </summary>
        public float Speed
        {
            get { return m_Speed; }
        }

        /// <summary>
        /// 子弹目标点（世界坐标）。
        /// </summary>
        public Vector3 Target
        {
            get { return m_Target; }
            set { m_Target = value; }
        }
    }
}
