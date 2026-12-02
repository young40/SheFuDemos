//------------------------------------------------------------
// Game Framework
// Copyright (c) 2013-2021 Jiang Yin. All rights reserved.
// Homepage: https://gameframework.cn/
//------------------------------------------------------------
// Ported to Shefu (StarForce -> Godot/.NET). L3 entity logic.

using Godot;
using Shefu;
using Shefu.Runtime;

namespace StarForce
{
    /// <summary>
    /// 推进器类。
    /// </summary>
    public partial class Thruster : Entity
    {
        private ThrusterData m_ThrusterData = null;
        private EntityLogic m_ParentLogic = null;
        private Vector3 m_LocalOffset = new Vector3(0f, 0.3f, -0.75f) * Constant.EntityWorldScale;

        public override void OnShow(object userData)
        {
            base.OnShow(userData);

            m_ThrusterData = userData as ThrusterData;
            if (m_ThrusterData == null)
            {
                Log.Error("Thruster data is invalid.");
                return;
            }

            Shefu.Runtime.GameEntry.GetComponent<EntityComponent>().AttachEntity(this.Entity.Id, m_ThrusterData.OwnerId);
        }

        public override void OnAttachTo(EntityLogic parentEntityLogic, object userData)
        {
            base.OnAttachTo(parentEntityLogic, userData);

            Name = Utility.Text.Format("Thruster of {0}", parentEntityLogic.Name);
            m_ParentLogic = parentEntityLogic;
            FollowParent();
        }

        public override void OnUpdate(float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(elapseSeconds, realElapseSeconds);

            FollowParent();
        }

        private void FollowParent()
        {
            if (m_ParentLogic != null && m_ParentLogic.Entity != null)
            {
                Entity.GlobalPosition = m_ParentLogic.Entity.GlobalPosition + m_LocalOffset;
                Entity.GlobalRotation = m_ParentLogic.Entity.GlobalRotation;
            }
        }
    }
}
