using Godot;

namespace Flower
{
    /// <summary>
    /// 坦克（地面，高 HP）。
    /// </summary>
    public partial class EntityTank : EntityEnemy
    {
    /// <summary>
    /// 死亡特效偏移（Unity prefab DeadEffect.deadEffectOffset）。
    /// </summary>
    public override Vector3 DeathEffectOffset => new Vector3(0f, 1.5f, 0f);

    }
}
