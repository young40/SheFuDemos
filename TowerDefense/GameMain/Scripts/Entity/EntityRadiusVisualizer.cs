using Godot;

namespace Flower
{
    /// <summary>
    /// 半径指示器：显示攻击范围圆。
    /// 场景可含 CSGCylinder3D / MeshInstance3D（圆盘）。
    /// </summary>
    public partial class EntityRadiusVisualizer : Entity
    {
        [Export] public float DefaultRadius { get; set; } = 5f;
        [Export] public Color FlashColor { get; set; } = new Color(0.3f, 0.9f, 1f, 0.35f);

        private float radius;
        private float flashTimer;
        private bool flashing;
        private Node3D visualRoot;
        private Vector3 baseScale;

        public float Radius => radius;

        public override void OnShow(object userData)
        {
            base.OnShow(userData);

            radius = DefaultRadius;
            if (userData is EntityDataRadiusVisualiser data)
            {
                radius = data.Radius;
            }

            visualRoot = GetNodeOrNull<Node3D>("Visual") ?? (Node3D)this;
            baseScale = visualRoot == this ? Vector3.One : visualRoot.Scale;
            flashing = false;
            flashTimer = 0f;

            ApplyRadius(radius);
        }

        public override void OnUpdate(float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(elapseSeconds, realElapseSeconds);

            if (!flashing)
            {
                return;
            }

            flashTimer -= realElapseSeconds;
            if (flashTimer <= 0f)
            {
                flashing = false;
                GameEntry.Event.FireNow(this, HideEntityInLevelEventArgs.Create(Id));
            }
        }

        /// <summary>
        /// 设置半径。
        /// </summary>
        public void SetRadius(float newRadius)
        {
            radius = newRadius;
            ApplyRadius(radius);
        }

        /// <summary>
        /// 闪烁显示后自动隐藏。
        /// </summary>
        public void Flash(float newRadius, float duration)
        {
            SetRadius(newRadius);
            flashing = true;
            flashTimer = duration;
        }

        private void ApplyRadius(float r)
        {
            if (visualRoot == null)
            {
                return;
            }

            // 假设视觉节点单位半径为 1
            visualRoot.Scale = new Vector3(
                baseScale.X * r,
                baseScale.Y,
                baseScale.Z * r);

            if (visualRoot is MeshInstance3D mesh)
            {
                StandardMaterial3D material = new StandardMaterial3D();
                material.Transparency = BaseMaterial3D.TransparencyEnum.Alpha;
                material.AlbedoColor = FlashColor;
                material.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
                mesh.MaterialOverride = material;
            }
        }
    }
}
