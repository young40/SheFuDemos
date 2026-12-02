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
    /// 特效实体数据。
    /// </summary>
    public class EffectData : EntityData
    {
        private float m_KeepTime = 0f;

        public EffectData(int entityId, int typeId)
            : base(entityId, typeId)
        {
            m_KeepTime = 3f;
        }

        /// <summary>
        /// 持续时间。
        /// </summary>
        public float KeepTime
        {
            get { return m_KeepTime; }
        }
    }
}
