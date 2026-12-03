using Godot;
using Shefu.Runtime;

namespace Flower
{
    /// <summary>
    /// 实体基类：持有 EntityData（位置/朝向 userData），Show 时应用变换。
    /// Shefu 中 EntityLogic 即节点根，本类只补充 userData 持有。
    /// </summary>
    public abstract partial class Entity : EntityLogic
    {
        private EntityData entityData;

        /// <summary>
        /// 当前实体 userData。
        /// </summary>
        public EntityData EntityData => entityData;

        /// <summary>
        /// 实体逻辑自身（与 Unity Entity.Entity 对应，供外部取 Node3D）。
        /// </summary>
        public EntityLogic EntityNode => this;

        public override void OnShow(object userData)
        {
            base.OnShow(userData);

            entityData = userData as EntityData;
            if (entityData == null)
            {
                Log.Error("Entity data is invalid. EntityId='{0}'", Id);
                return;
            }

            GlobalPosition = entityData.Position;
            Quaternion = entityData.Rotation;
            Visible = true;
        }

        public override void OnHide(bool isShutdown, object userData)
        {
            if (IsInsideTree())
            {
                GlobalPosition = Vector3.Zero;
                GlobalRotation = Vector3.Zero;
                Visible = false;
            }

            entityData = null;
            base.OnHide(isShutdown, userData);
        }
    }
}
