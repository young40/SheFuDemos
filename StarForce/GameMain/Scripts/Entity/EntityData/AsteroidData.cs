//------------------------------------------------------------
// Game Framework
// Copyright (c) 2013-2021 Jiang Yin. All rights reserved.
// Homepage: https://gameframework.cn/
//------------------------------------------------------------
// Ported to Shefu (StarForce -> Godot/.NET). L3 demo entity data.
// Reads DRAsteroid row.

using Shefu.DataTable;
using Shefu.Runtime;
using System;

namespace StarForce
{
    /// <summary>
    /// 小行星实体数据。
    /// </summary>
    public class AsteroidData : TargetableObjectData
    {
        private int m_MaxHP = 0;
        private float m_Speed = 0f;
        private float m_AngularSpeed = 0f;
        private int m_DeadEffectId = 0;
        private int m_DeadSoundId = 0;

        public AsteroidData(int entityId, int typeId)
            : base(entityId, typeId, CampType.Neutral)
        {
            IDataTable<DRAsteroid> dtAsteroid = Shefu.Runtime.GameEntry.GetComponent<DataTableComponent>().GetDataTable<DRAsteroid>();
            DRAsteroid drAsteroid = dtAsteroid.GetDataRow(TypeId);
            if (drAsteroid == null)
            {
                return;
            }

            HP = m_MaxHP = drAsteroid.MaxHP;
            Attack = drAsteroid.Attack;
            m_Speed = drAsteroid.Speed;
            m_AngularSpeed = drAsteroid.AngularSpeed;
            m_DeadEffectId = drAsteroid.DeadEffectId;
            m_DeadSoundId = drAsteroid.DeadSoundId;
        }

        /// <summary>
        /// 最大生命。
        /// </summary>
        public override int MaxHP
        {
            get { return m_MaxHP; }
        }

        public float Speed
        {
            get { return m_Speed; }
        }

        public float AngularSpeed
        {
            get { return m_AngularSpeed; }
        }

        public int DeadEffectId
        {
            get { return m_DeadEffectId; }
        }

        public int DeadSoundId
        {
            get { return m_DeadSoundId; }
        }
    }
}
