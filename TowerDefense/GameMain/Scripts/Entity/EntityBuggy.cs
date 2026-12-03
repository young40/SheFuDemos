using Godot;

namespace Flower
{
    /// <summary>
    /// 虫子（地面）。
    /// </summary>
    public partial class EntityBuggy : EntityEnemy
    {
    /// <summary>
    /// 死亡特效偏移（Unity prefab DeadEffect.deadEffectOffset）。
    /// </summary>
    public override Vector3 DeathEffectOffset => new Vector3(0f, 0.5f, 0f);

    }
}
