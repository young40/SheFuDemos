using Godot;
using Shefu.Runtime;

namespace Flower
{
    /// <summary>
    /// 血条实体（Unity HPBar.prefab 对齐版）：
    /// 绿条锚右端（scale.x = HP），红条锚左端（scale.x = 1 - HP，半透明），
    /// 面向相机（billboard），跟随宿主 HealthBar 挂点，满血隐藏。
    /// </summary>
    public partial class EntityHPBar : Entity
    {
        [Export] public bool Billboard { get; set; } = true;

        private Node bound;
        private Node3D greenAnchor;
        private Node3D redAnchor;

        public Node Bound => bound;

        public override void OnShow(object userData)
        {
            base.OnShow(userData);
            ResolveVisual();
            UpdateBar(1f);
        }

        public override void OnHide(bool isShutdown, object userData)
        {
            bound = null;
            base.OnHide(isShutdown, userData);
            UpdateBar(1f);
        }

        private void ResolveVisual()
        {
            greenAnchor = GetNodeOrNull<Node3D>("Root/GreenAnchor")
                          ?? FindChild("GreenAnchor", true, false) as Node3D;
            redAnchor = GetNodeOrNull<Node3D>("Root/RedAnchor")
                        ?? FindChild("RedAnchor", true, false) as Node3D;
        }

        /// <summary>
        /// 绑定到可攻击实体。
        /// </summary>
        public void Bind(EntityTargetable target)
        {
            bound = target;
            if (target != null)
            {
                GlobalPosition = target.TargetPosition;
                UpdateBar(target is EntityEnemy enemy ? enemy.HPRatio : 1f);
            }
        }

        /// <summary>
        /// 每帧由宿主调用：worldPosition = 宿主 HealthBar 挂点世界坐标。
        /// </summary>
        public void Follow(Vector3 worldPosition, float ratio)
        {
            if (Billboard)
            {
                Camera3D camera = GetViewport()?.GetCamera3D();
                if (camera != null)
                {
                    GlobalTransform = new Transform3D(
                        camera.GlobalTransform.Basis,
                        worldPosition);
                }
                else
                {
                    GlobalPosition = worldPosition;
                }
            }
            else
            {
                GlobalPosition = worldPosition;
            }

            UpdateBar(ratio);
        }

        /// <summary>
        /// Unity EntityHPBar.UpdateHealth：绿条 scale.x = HP，红条 scale.x = 1 - HP，
        /// 仅在受伤（HP &lt; 1）时显示。
        /// </summary>
        public void UpdateBar(float ratio)
        {
            ratio = Mathf.Clamp(ratio, 0f, 1f);

            if (greenAnchor != null)
            {
                greenAnchor.Scale = new Vector3(Mathf.Max(0.0001f, ratio), 1f, 1f);
            }

            if (redAnchor != null)
            {
                redAnchor.Scale = new Vector3(Mathf.Max(0.0001f, 1f - ratio), 1f, 1f);
            }

            Visible = ratio < 0.9999f;
        }

        public override void OnUpdate(float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(elapseSeconds, realElapseSeconds);

            // 自动跟随绑定目标
            if (bound != null && GodotObject.IsInstanceValid(bound))
            {
                if (bound is EntityTargetable targetable)
                {
                    float ratio = targetable is EntityEnemy enemy ? enemy.HPRatio
                        : targetable is EntityTowerBase tower ? (tower.MaxHP > 0 ? tower.CurrentHP / tower.MaxHP : 0f)
                        : 1f;
                    Follow(targetable.FollowPoint, ratio);

                    if (!targetable.IsTargetable)
                    {
                        GameEntry.Event.FireNow(this, HideEntityInLevelEventArgs.Create(Id));
                    }
                }
            }
        }
    }
}
