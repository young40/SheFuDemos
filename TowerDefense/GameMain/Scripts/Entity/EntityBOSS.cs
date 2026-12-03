using Godot;

namespace Flower
{
    /// <summary>
    /// 首领（地面）。
    /// </summary>
    public partial class EntityBOSS : EntityEnemy
    {
    /// <summary>
    /// 死亡特效偏移（Unity prefab DeadEffect.deadEffectOffset）。
    /// </summary>
    public override Vector3 DeathEffectOffset => new Vector3(0f, 1.5f, 0f);

    }
}
