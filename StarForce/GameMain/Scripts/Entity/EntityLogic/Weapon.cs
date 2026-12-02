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
    /// 武器类。
    /// </summary>
    public partial class Weapon : Entity
    {
        private WeaponData m_WeaponData = null;
        private float m_Elapsed = 0f;
        private float m_NextAttackTime = 0f;
        private EntityLogic m_ParentLogic = null;
        private readonly Vector3 m_MuzzleOffset = new Vector3(0f, 0f, 1.25f) * Constant.EntityWorldScale;

        public override void OnShow(object userData)
        {
            base.OnShow(userData);

            m_WeaponData = userData as WeaponData;
            if (m_WeaponData == null)
            {
                Log.Error("Weapon data is invalid.");
                return;
            }

            Shefu.Runtime.GameEntry.GetComponent<EntityComponent>().AttachEntity(this.Entity.Id, m_WeaponData.OwnerId);
        }

        public override void OnAttachTo(EntityLogic parentEntityLogic, object userData)
        {
            base.OnAttachTo(parentEntityLogic, userData);

            Name = Utility.Text.Format("Weapon of {0}", parentEntityLogic.Name);
            m_ParentLogic = parentEntityLogic;
            FollowParent();
        }

        public override void OnUpdate(float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(elapseSeconds, realElapseSeconds);
            m_Elapsed += elapseSeconds;
            FollowParent();
        }

        private void FollowParent()
        {
            if (m_ParentLogic != null && m_ParentLogic.Entity != null)
            {
                Entity.GlobalPosition = m_ParentLogic.Entity.GlobalPosition + m_MuzzleOffset;
                Entity.GlobalRotation = m_ParentLogic.Entity.GlobalRotation;
            }
        }

        public void TryAttack()
        {
            if (m_WeaponData == null || m_Elapsed < m_NextAttackTime)
            {
                return;
            }

            m_NextAttackTime = m_Elapsed + m_WeaponData.AttackInterval;
            EntityComponent entityComponent = Shefu.Runtime.GameEntry.GetComponent<EntityComponent>();
            Vector3 muzzle = Entity.GlobalPosition;
            entityComponent.ShowBullet(new BulletData(entityComponent.GenerateSerialId(), m_WeaponData.BulletId, m_WeaponData.OwnerId, m_WeaponData.OwnerCamp, m_WeaponData.Attack, m_WeaponData.BulletSpeed)
            {
                Position = muzzle,
            });
            Shefu.Runtime.GameEntry.GetComponent<SoundComponent>().PlaySound(m_WeaponData.BulletSoundId);
        }
    }
}
