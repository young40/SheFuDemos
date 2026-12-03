using Godot;

namespace Flower
{
    /// <summary>
    /// 死亡特效配置。
    /// </summary>
    public class DeadEffect
    {
        [Export] public EnumEntity EntityId { get; set; } = EnumEntity.TowerDeathExplosion;
        [Export] public float Delay { get; set; } = 0f;

        public DeadEffect()
        {
        }

        public DeadEffect(EnumEntity entityId, float delay)
        {
            EntityId = entityId;
            Delay = delay;
        }
    }
}
