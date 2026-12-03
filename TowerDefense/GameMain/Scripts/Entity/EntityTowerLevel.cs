using Godot;

namespace Flower
{
    /// <summary>
    /// 炮塔等级视觉实体：附加到炮塔根节点，跟随变换。
    /// </summary>
    public partial class EntityTowerLevel : Entity
    {
        private EntityTowerBase owner;

        public new EntityTowerBase Owner => owner;

        public void AttachToTower(EntityTowerBase tower)
        {
            owner = tower;
            if (tower != null)
            {
                GlobalPosition = tower.GlobalPosition;
                GlobalRotation = tower.GlobalRotation;
            }
        }

        public override void OnUpdate(float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(elapseSeconds, realElapseSeconds);

            if (owner != null && GodotObject.IsInstanceValid(owner))
            {
                GlobalPosition = owner.GlobalPosition;
                GlobalRotation = owner.GlobalRotation;
            }
        }

        public override void OnHide(bool isShutdown, object userData)
        {
            owner = null;
            base.OnHide(isShutdown, userData);
        }
    }
}
