//------------------------------------------------------------
// Game Framework
// Copyright (c) 2013-2021 Jiang Yin. All rights reserved.
// Homepage: https://gameframework.cn/
//------------------------------------------------------------
// Ported to Shefu (StarForce -> Godot/.NET). L3 entity logic.
// MonoBehaviour -> Godot Node3D. OnTriggerEnter -> Area3D signal (deferred to scenes).

using Godot;
using Shefu.Runtime;

namespace StarForce
{
    /// <summary>
    /// 子弹类。
    /// </summary>
    public partial class Bullet : Entity
    {
        private BulletData m_BulletData = null;

        public override void OnShow(object userData)
        {
            base.OnShow(userData);

            m_BulletData = userData as BulletData;
            if (m_BulletData == null)
            {
                Log.Error("Bullet data is invalid.");
                return;
            }
        }

        public override void OnUpdate(float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(elapseSeconds, realElapseSeconds);

            if (m_BulletData == null)
            {
                return;
            }

            // Bullets in StarForce travel straight forward (+Z in the play plane).
            Entity.GlobalPosition += new Vector3(0f, 0f, m_BulletData.Speed * elapseSeconds);
        }

        public ImpactData GetImpactData()
        {
            return new ImpactData(m_BulletData.OwnerCamp, 0, m_BulletData.Attack, 0);
        }
    }
}
