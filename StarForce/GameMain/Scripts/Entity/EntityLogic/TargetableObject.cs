//------------------------------------------------------------
// Game Framework
// Copyright (c) 2013-2021 Jiang Yin. All rights reserved.
// Homepage: https://gameframework.cn/
//------------------------------------------------------------
// Ported to Shefu (StarForce -> Godot/.NET). L3 demo targetable entity logic.
// MonoBehaviour/Collider -> Node + AIUtility.PerformCollision(ImpactData, ImpactData)
// (the Shefu AIUtility settles damage from ImpactData, not from live entities).

using System.Linq;
using Godot;
using Shefu;
using Shefu.Runtime;

namespace StarForce
{
    /// <summary>
    /// 可作为目标的实体类。
    /// </summary>
    public abstract partial class TargetableObject : Entity
    {
        /// <summary>
        /// 调试用：命令行带 --invincible 时玩家不掉血，便于截图对标。
        /// </summary>
        public static bool DebugInvincible
        {
            get { return OS.GetCmdlineUserArgs().Contains("--invincible"); }
        }

        private TargetableObjectData m_TargetableObjectData = null;
        private bool m_Dead = false;

        public bool IsDead
        {
            get { return m_TargetableObjectData.HP <= 0; }
        }

        public abstract ImpactData GetImpactData();

        /// <summary>
        /// 对当前实体施加伤害。
        /// </summary>
        public void ApplyDamage(Entity attacker, int damageHP)
        {
            // Debug-only: the parade harness passes --invincible so the player
            // survives long enough to be screenshotted mid-fight.
            if (DebugInvincible && this is MyAircraft)
            {
                return;
            }

            float fromHPRatio = m_TargetableObjectData.HPRatio;
            m_TargetableObjectData.HP -= damageHP;
            float toHPRatio = m_TargetableObjectData.HPRatio;
            if (fromHPRatio > toHPRatio)
            {
                HPBarComponent hpBar = Shefu.Runtime.GameEntry.GetComponent<HPBarComponent>();
                if (hpBar != null)
                {
                    hpBar.ShowHPBar(this, fromHPRatio, toHPRatio);
                }
            }

            if (m_TargetableObjectData.HP <= 0 && !m_Dead)
            {
                m_Dead = true;
                OnDead(attacker);
            }
        }

        public override void OnInit(object userData)
        {
            base.OnInit(userData);
        }

        public override void OnShow(object userData)
        {
            base.OnShow(userData);

            m_TargetableObjectData = userData as TargetableObjectData;
            if (m_TargetableObjectData == null)
            {
                Log.Error("Targetable object data is invalid.");
                return;
            }

            // Entities are pooled and reused, so the dead flag has to be cleared
            // here. Leaving it set makes a recycled entity immortal in the sense
            // that it can never die again: OnDead is skipped, it never leaves the
            // scene, and it keeps colliding with a stale HP.
            m_Dead = false;

            SetCollisionActive(true);
        }

        /// <summary>
        /// 隐藏时停用碰撞与渲染。对象池复用的实体在 Hide 之后仍留在场景树中，
        /// 不主动关闭的话它的 Area3D 会继续触发碰撞，被反复打到负血。
        /// </summary>
        public override void OnHide(bool isShutdown, object userData)
        {
            base.OnHide(isShutdown, userData);

            SetCollisionActive(false);
        }

        private void SetCollisionActive(bool active)
        {
            Entity.Visible = active;

            Area3D collision = GetNodeOrNull<Area3D>("Collision");
            if (collision != null)
            {
                // Hide runs inside an Area3D signal callback, and Godot refuses to flip
                // monitoring while a physics callback is in flight.
                collision.SetDeferred(Area3D.PropertyName.Monitoring, active);
                collision.SetDeferred(Area3D.PropertyName.Monitorable, active);
            }
        }

        // M6 runtime wiring: the entity scene root carries an Area3D ("Collision") that
        // detects overlaps. Godot fires AreaEntered/BodyEntered on the area; we resolve
        // the other entity's TargetableObject and settle the collision via OnCollision.
        public override void _Ready()
        {
            base._Ready();

            Area3D collision = GetNodeOrNull<Area3D>("Collision");
            if (collision != null)
            {
                collision.AreaEntered += OnCollisionAreaEntered;
                collision.BodyEntered += OnCollisionBodyEntered;
            }
        }

        private void OnCollisionAreaEntered(Area3D otherArea)
        {
            Node otherRoot = otherArea.GetParent();
            Entity other = otherRoot as Entity;
            if (other == null && otherRoot != null)
            {
                other = otherRoot.GetParent() as Entity;
            }

            if (other != null)
            {
                OnCollision(other);
            }
        }

        private void OnCollisionBodyEntered(Node3D body)
        {
            Entity other = body as Entity;
            if (other == null)
            {
                other = body.GetParent() as Entity;
            }

            if (other != null)
            {
                OnCollision(other);
            }
        }

        /// <summary>
        /// 处理一次碰撞：等价于上游 OnTriggerEnter（Unity Collider -> Godot Area3D 信号）。
        /// 由 Id 较大的一方真正结算，避免双方重复处理。
        /// </summary>
        public void OnCollision(Entity other)
        {
            if (other == null)
            {
                return;
            }

            TargetableObject otherTargetable = other as TargetableObject;
            if (otherTargetable != null && otherTargetable.Id >= Id)
            {
                // 碰撞结算只由 Id 较大的一方触发，避免双向重复
                return;
            }

            GD.Print(string.Format("[Shefu Demo] Collision: entity {0} ({1}) vs entity {2} ({3}).", Id, EntityAssetName, other.Id, other.EntityAssetName));

            AIUtility.PerformCollision(this, other);
        }

        /// <summary>
        /// 取实体节点树下第一个 MeshInstance3D。
        /// </summary>
        protected static MeshInstance3D FindMeshInstance(Node node)
        {
            if (node is MeshInstance3D meshInstance)
            {
                return meshInstance;
            }

            foreach (Node child in node.GetChildren())
            {
                MeshInstance3D found = FindMeshInstance(child);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }

        protected virtual void OnDead(Entity attacker)
        {
            EntityComponent entityComponent = Shefu.Runtime.GameEntry.GetComponent<EntityComponent>();

            // Two entities can die in the same collision: AIUtility settles damage
            // in both directions, and hiding one can hide the other first through a
            // chained collision. HideEntity throws when the id is already gone, so
            // only hide what is still alive.
            if (entityComponent.HasEntity(Entity.Id))
            {
                entityComponent.HideEntity(Entity);
            }
        }
    }
}
