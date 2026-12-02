//------------------------------------------------------------
// Game Framework
// Copyright (c) 2013-2021 Jiang Yin. All rights reserved.
// Homepage: https://gameframework.cn/
//------------------------------------------------------------
// Ported to Shefu (StarForce -> Godot/.NET). L3 demo entity logic base.
// Upstream StarForce.Entity : UnityGameFramework.Runtime.EntityLogic. In Shefu the
// GF entity logic base is Shefu.Runtime.EntityLogic, so this derives from it and
// carries the EntityData payload (mirrors upstream EntityData field).

using Godot;
using Shefu;
using Shefu.Runtime;

namespace StarForce
{
    /// <summary>
    /// 实体（实体逻辑基类）。
    /// </summary>
    public abstract partial class Entity : EntityLogic
    {
        private EntityData m_EntityData = null;

        /// <summary>
        /// 获取实体数据。
        /// </summary>
        public EntityData EntityData
        {
            get { return m_EntityData; }
        }

        public override void OnInit(object userData)
        {
            base.OnInit(userData);
        }

        public override void OnShow(object userData)
        {
            base.OnShow(userData);

            m_EntityData = userData as EntityData;
            if (m_EntityData == null)
            {
                Log.Error("Entity data is invalid.");
                return;
            }

            GlobalPosition = m_EntityData.Position;
            Name = Utility.Text.Format("[Entity {0}]", Id);
            // Position/Rotation are carried on the data; a Node3D-based entity scene applies
            // them to its transform. The L2 Entity is a Godot Node, so we leave the transform
            // to the concrete entity script (wired when entity scenes are created).
        }
    }
}
