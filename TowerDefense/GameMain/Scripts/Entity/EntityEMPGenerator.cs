using Godot;
using Shefu.Runtime;
using System.Collections.Generic;
using Flower.Data;

namespace Flower
{
    /// <summary>
    /// 电磁脉冲发生器：周期减速范围内敌人，可对空。
    /// </summary>
    public partial class EntityEMPGenerator : EntityTowerBase
    {
        [Export] public float SlowRate { get; set; } = 0.4f;
        [Export] public float SlowDuration { get; set; } = 2f;

        private float pulseTimer;
        private readonly List<EntityTargetable> buffer = new List<EntityTargetable>();

        public override void OnShow(object userData)
        {
            base.OnShow(userData);
            CanAttackAir = true;
            pulseTimer = 0f;
            Attacker?.StopFire();
        }

        protected override AttackerData CreateAttackerData(Tower tower)
        {
            AttackerData data = AttackerData.FromTower(tower);
            data.FireRate = 0f;
            return data;
        }

        protected override ILauncher CreateLauncher()
        {
            return new CommonLauncher();
        }

        public override void OnUpdate(float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(elapseSeconds, realElapseSeconds);

            if (IsPaused || Tower == null || IsDeath)
            {
                return;
            }

            // 以塔的 FireRate 作为脉冲频率（FireRate 为每秒次数）
            float interval = Tower.FireRate > 0f ? 1f / Tower.FireRate : 2f;
            pulseTimer += elapseSeconds;
            if (pulseTimer < interval)
            {
                return;
            }

            pulseTimer = 0f;
            GameEntry.Sound?.PlaySound(EnumSound.TDEMPIdle, this);
            Pulse();
        }

        private void Pulse()
        {
            float range = Tower.Range;
            if (range <= 0f)
            {
                return;
            }

            buffer.Clear();
            Godot.Collections.Array<Godot.Collections.Dictionary> hits = EntityLogicEx.OverlapSphere(
                this, GlobalPosition, range, Constant.PhysicsLayer.Enemies);

            foreach (Godot.Collections.Dictionary hit in hits)
            {
                if (hit.Count == 0 || hit["collider"].AsGodotObject() is not Node collider)
                {
                    continue;
                }

                EntityEnemy enemy = EntityLogicEx.FindInAncestors<EntityEnemy>(collider);
                if (enemy == null || enemy.IsDeath)
                {
                    continue;
                }

                float rate = Tower.SpeedDownRate > 0f ? Tower.SpeedDownRate : SlowRate;
                enemy.ApplySlow(rate, SlowDuration);
            }

            // 视觉：半径指示器一闪
            GameEntry.Event.FireNow(this, ShowEntityInLevelEventArgs.Create(
                (int)EnumEntity.RadiusVisualiser,
                typeof(EntityRadiusVisualizer),
                (entity) =>
                {
                    if (entity is EntityRadiusVisualizer visualizer)
                    {
                        visualizer.Flash(range, 0.35f);
                    }
                },
                EntityDataRadiusVisualiser.Create(range)));
        }
    }
}
