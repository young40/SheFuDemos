//------------------------------------------------------------
// Game Framework
// Copyright (c) 2013-2021 Jiang Yin. All rights reserved.
// Homepage: https://gameframework.cn/
//------------------------------------------------------------
// Ported to Shefu (StarForce -> Godot/.NET). L3 entity logic.
// Attach point string (Unity "Armor Point") is dropped; Shefu attaches by entity id.

using Godot;
using Shefu;
using Shefu.Runtime;

namespace StarForce
{
    /// <summary>
    /// 装甲类。
    /// </summary>
    public partial class Armor : Entity
    {
        private ArmorData m_ArmorData = null;

        public override void OnShow(object userData)
        {
            base.OnShow(userData);

            m_ArmorData = userData as ArmorData;
            if (m_ArmorData == null)
            {
                Log.Error("Armor data is invalid.");
                return;
            }

            Shefu.Runtime.GameEntry.GetComponent<EntityComponent>().AttachEntity(this.Entity.Id, m_ArmorData.OwnerId);
        }

        public override void OnAttachTo(EntityLogic parentEntityLogic, object userData)
        {
            base.OnAttachTo(parentEntityLogic, userData);

            Name = Utility.Text.Format("Armor of {0}", parentEntityLogic.Name);
            Entity.Position = Vector3.Zero;
        }
    }
}
