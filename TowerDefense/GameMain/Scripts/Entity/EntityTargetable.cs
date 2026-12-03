using Godot;

namespace Flower
{
    /// <summary>
    /// 可被攻击的实体基类。
    /// </summary>
    public abstract partial class EntityTargetable : Entity
    {
        /// <summary>
        /// 是否可被锁定为目标。
        /// </summary>
        public abstract bool IsTargetable { get; }

        /// <summary>
        /// 目标世界坐标。
        /// </summary>
        public virtual Vector3 TargetPosition => GlobalPosition;

        /// <summary>
        /// 目标朝向。
        /// </summary>
        public virtual Quaternion TargetRotation => Quaternion.FromEuler(GlobalRotation);

        /// <summary>
        /// 血条跟随点（Unity 语义 = 宿主 prefab 的 HealthBar 子节点世界坐标）。
        /// 默认实体原点；敌人/塔在场景里放 HealthBar Marker3D 后由子类覆盖。
        /// </summary>
        public virtual Vector3 FollowPoint => GlobalPosition;
    }
}
