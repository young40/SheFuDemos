namespace Flower
{
    /// <summary>
    /// 发射器接口：负责生成弹道/射线。
    /// </summary>
    public interface ILauncher
    {
        /// <summary>
        /// 发射一次。
        /// </summary>
        /// <param name="attacker">所属攻击者。</param>
        /// <param name="target">当前目标。</param>
        void Launch(Attacker attacker, EntityTargetable target);
    }
}
