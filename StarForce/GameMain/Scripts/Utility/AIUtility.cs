//------------------------------------------------------------
// Game Framework
// Copyright (c) 2013-2021 Jiang Yin. All rights reserved.
// Homepage: https://gameframework.cn/
//------------------------------------------------------------
// Ported to Shefu (StarForce -> Godot/.NET). L3 demo helper.

using Godot;
using Shefu.Runtime;

namespace StarForce
{
    /// <summary>
    /// 人工智能工具集（阵营关系 + 碰撞伤害结算）。
    /// 纯计算，无引擎依赖，可直接搬自上游 StarForce。
    /// </summary>
    public static class AIUtility
    {
        /// <summary>
        /// 获取两个阵营之间的关系。
        /// </summary>
        /// <param name="selfCamp">自身阵营。</param>
        /// <param name="targetCamp">目标阵营。</param>
        /// <returns>关系类型。</returns>
        public static RelationType GetRelation(CampType selfCamp, CampType targetCamp)
        {
            switch (selfCamp)
            {
                case CampType.Player:
                    switch (targetCamp)
                    {
                        case CampType.Player:
                            return RelationType.Friendly;
                        case CampType.Enemy:
                            return RelationType.Hostile;
                        default:
                            return RelationType.Neutral;
                    }

                case CampType.Enemy:
                    switch (targetCamp)
                    {
                        case CampType.Player:
                            return RelationType.Hostile;
                        case CampType.Enemy:
                            return RelationType.Friendly;
                        default:
                            return RelationType.Neutral;
                    }

                case CampType.Neutral:
                    return RelationType.Neutral;

                default:
                    return RelationType.Unknown;
            }
        }

        /// <summary>
        /// 结算一次碰撞造成的伤害。
        /// </summary>
        /// <remarks>
        /// 公式：伤害 = 攻击方攻击力² / (攻击方攻击力 + 受害方防御力)。
        /// 结果向下取整为整型血量损失。
        /// </remarks>
        /// <param name="attacker">攻击方的碰撞数据。</param>
        /// <param name="victim">受害方的碰撞数据。</param>
        /// <returns>对受害方造成的血量损失（非负）。</returns>
        public static int PerformCollision(ImpactData attacker, ImpactData victim)
        {
            if (attacker.Attack <= 0)
            {
                return 0;
            }

            if (victim.Defense < 0)
            {
                GD.PrintErr("[Shefu Demo] AIUtility.PerformCollision: victim defense is negative ({0}).", victim.Defense);
                return attacker.Attack;
            }

            float damage = (float)(attacker.Attack * attacker.Attack) / (attacker.Attack + victim.Defense);
            return (int)damage;
        }

        /// <summary>
        /// 结算一次实体间碰撞（忠实移植自上游 StarForce）。
        /// 调用方需保证自身为 "id 较大" 的一方以触发真正结算；本方法处理：
        ///  - 两个 TargetableObject：相互施加伤害（好友阵营则不结算）；
        ///  - 一方为 Bullet：子弹对目标造成伤害后自身隐藏。
        /// </summary>
        /// <param name="entity">本实体（TargetableObject）。</param>
        /// <param name="other">碰撞到的另一方实体。</param>
        public static void PerformCollision(TargetableObject entity, Entity other)
        {
            if (entity == null || other == null)
            {
                return;
            }

            EntityComponent entityComponent = Shefu.Runtime.GameEntry.GetComponent<EntityComponent>();

            TargetableObject target = other as TargetableObject;
            if (target != null)
            {
                ImpactData entityImpactData = entity.GetImpactData();
                ImpactData targetImpactData = target.GetImpactData();
                RelationType relation = GetRelation(entityImpactData.Camp, targetImpactData.Camp);
                if (relation == RelationType.Friendly)
                {
                    return;
                }

                // 两个中立单位（小行星撞小行星）不结算。上游只在 Friendly 时跳过，
                // 靠横屏 35.5 宽的视野让陨石足够分散；竖屏视野只有 11.25 宽，陨石密度高得多，
                // 一撞就是 200 伤害（HP 只有 100~300），会刚生成就互相撞没。
                if (relation == RelationType.Neutral
                    && entityImpactData.Camp == CampType.Neutral
                    && targetImpactData.Camp == CampType.Neutral)
                {
                    return;
                }

                int entityDamageHP = CalcDamageHP(targetImpactData.Attack, entityImpactData.Defense);
                int targetDamageHP = CalcDamageHP(entityImpactData.Attack, targetImpactData.Defense);

                int delta = Mathf.Min(entityImpactData.HP - entityDamageHP, targetImpactData.HP - targetDamageHP);
                if (delta > 0)
                {
                    entityDamageHP += delta;
                    targetDamageHP += delta;
                }

                entity.ApplyDamage(target, entityDamageHP);
                target.ApplyDamage(entity, targetDamageHP);
                return;
            }

            Bullet bullet = other as Bullet;
            if (bullet != null)
            {
                ImpactData entityImpactData = entity.GetImpactData();
                ImpactData bulletImpactData = bullet.GetImpactData();
                if (GetRelation(entityImpactData.Camp, bulletImpactData.Camp) == RelationType.Friendly)
                {
                    return;
                }

                int entityDamageHP = CalcDamageHP(bulletImpactData.Attack, entityImpactData.Defense);
                entity.ApplyDamage(bullet, entityDamageHP);

                // The bullet may already be gone: the target can die from this hit
                // and take the bullet with it, and a boundary exit can recycle it in
                // the same frame. HideEntity throws on an unknown id.
                if (entityComponent != null && entityComponent.HasEntity(bullet.Id))
                {
                    entityComponent.HideEntity(bullet);
                }

                return;
            }
        }

        private static int CalcDamageHP(int attack, int defense)
        {
            if (attack <= 0)
            {
                return 0;
            }

            if (defense < 0)
            {
                defense = 0;
            }

            return attack * attack / (attack + defense);
        }
    }
}
