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
    /// 可作为目标（可受击）的实体数据。
    /// </summary>
    public abstract class TargetableObjectData : EntityData
    {
        private CampType m_Camp = CampType.Unknown;
        private int m_HP = 0;
        private int m_Attack = 0;

        public TargetableObjectData(int entityId, int typeId, CampType camp)
            : base(entityId, typeId)
        {
            m_Camp = camp;
            m_HP = 0;
        }

        /// <summary>
        /// 角色阵营。
        /// </summary>
        public CampType Camp
        {
            get { return m_Camp; }
        }

        /// <summary>
        /// 攻击力。
        /// </summary>
        public int Attack
        {
            get { return m_Attack; }
            protected set { m_Attack = value; }
        }

        /// <summary>
        /// 当前生命。
        /// </summary>
        public int HP
        {
            get { return m_HP; }
            set { m_HP = value; }
        }

        /// <summary>
        /// 最大生命。
        /// </summary>
        public abstract int MaxHP
        {
            get;
        }

        /// <summary>
        /// 生命百分比。
        /// </summary>
        public float HPRatio
        {
            get { return MaxHP > 0 ? (float)HP / MaxHP : 0f; }
        }
    }
}
