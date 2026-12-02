//------------------------------------------------------------
// Game Framework
// Copyright (c) 2013-2021 Jiang Yin. All rights reserved.
// Homepage: https://gameframework.cn/
//------------------------------------------------------------
// Ported to Shefu (StarForce -> Godot/.NET). L3 demo definition.

namespace StarForce
{
    /// <summary>
    /// 碰撞（战斗）数据。
    /// </summary>
    public struct ImpactData
    {
        private readonly CampType m_Camp;
        private readonly int m_HP;
        private readonly int m_Attack;
        private readonly int m_Defense;

        /// <summary>
        /// 初始化碰撞数据。
        /// </summary>
        /// <param name="camp">阵营。</param>
        /// <param name="hp">生命。</param>
        /// <param name="attack">攻击力。</param>
        /// <param name="defense">防御力。</param>
        public ImpactData(CampType camp, int hp, int attack, int defense)
        {
            m_Camp = camp;
            m_HP = hp;
            m_Attack = attack;
            m_Defense = defense;
        }

        /// <summary>
        /// 获取阵营。
        /// </summary>
        public CampType Camp
        {
            get { return m_Camp; }
        }

        /// <summary>
        /// 获取生命。
        /// </summary>
        public int HP
        {
            get { return m_HP; }
        }

        /// <summary>
        /// 获取攻击力。
        /// </summary>
        public int Attack
        {
            get { return m_Attack; }
        }

        /// <summary>
        /// 获取防御力。
        /// </summary>
        public int Defense
        {
            get { return m_Defense; }
        }
    }
}
