//------------------------------------------------------------
// Game Framework
// Copyright (c) 2013-2021 Jiang Yin. All rights reserved.
// Homepage: https://gameframework.cn/
//------------------------------------------------------------
// Ported to Shefu (StarForce -> Godot/.NET). L3 entity logic.
// Spawns child Thruster/Weapon/Armor entities from AircraftData and collects the
// attached Weapon/Thruster logic instances. Collision resolution (OnTriggerEnter) is
// deferred to Area3D signal wiring in the entity scenes.

using Godot;
using Shefu;
using Shefu.Runtime;
using System.Collections.Generic;

namespace StarForce
{
    /// <summary>
    /// 飞机类（玩家与敌方战机的基类）。
    /// </summary>
    public abstract partial class Aircraft : TargetableObject
    {
        protected AircraftData m_AircraftData = null;
        protected List<Weapon> m_Weapons = new List<Weapon>();
        protected List<Thruster> m_Thrusters = new List<Thruster>();

        public override void OnShow(object userData)
        {
            base.OnShow(userData);

            m_AircraftData = userData as AircraftData;
            if (m_AircraftData == null)
            {
                Log.Error("Aircraft data is invalid.");
                return;
            }

            EntityComponent entityComponent = Shefu.Runtime.GameEntry.GetComponent<EntityComponent>();
            entityComponent.ShowThruster(m_AircraftData.GetThrusterData());
            foreach (WeaponData weaponData in m_AircraftData.GetAllWeaponDatas())
            {
                entityComponent.ShowWeapon(weaponData);
            }

            foreach (ArmorData armorData in m_AircraftData.GetAllArmorDatas())
            {
                entityComponent.ShowArmor(armorData);
            }
        }

        public override void OnAttached(EntityLogic childEntityLogic, object userData)
        {
            base.OnAttached(childEntityLogic, userData);

            if (childEntityLogic is Weapon weapon)
            {
                m_Weapons.Add(weapon);
            }
            else if (childEntityLogic is Thruster thruster)
            {
                m_Thrusters.Add(thruster);
            }
        }

        public void TryAttack()
        {
            foreach (Weapon weapon in m_Weapons)
            {
                weapon.TryAttack();
            }
        }

        protected override void OnDead(Entity attacker)
        {
            base.OnDead(attacker);

            EntityComponent entityComponent = Shefu.Runtime.GameEntry.GetComponent<EntityComponent>();
            entityComponent.ShowEffect(new EffectData(entityComponent.GenerateSerialId(), m_AircraftData.DeadEffectId)
            {
                Position = Entity.Position,
            });
            Shefu.Runtime.GameEntry.GetComponent<SoundComponent>().PlaySound(m_AircraftData.DeadSoundId);
        }

        public override ImpactData GetImpactData()
        {
            return new ImpactData(m_AircraftData.Camp, m_AircraftData.HP, m_AircraftData.Attack, m_AircraftData.Defense);
        }
    }
}
