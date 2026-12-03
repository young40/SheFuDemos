using Godot;

namespace Flower
{
    /// <summary>
    /// 路径终点红色六边形标记（Unity End prefab 对标，K2）。
    /// 双圈六边形描边（外粗内细）平贴路面，亮红发光。顶点朝 -Z（俯视屏幕上方）。
    /// </summary>
    public partial class EndHexMarker : Node3D
    {
        [Export] public Color RingColor { get; set; } = new Color(1f, 0.27f, 0.27f, 0.95f);
        [Export] public float OuterRadius { get; set; } = 1.35f;
        [Export] public float RingWidth { get; set; } = 0.16f;
        [Export] public float InnerRadiusRatio { get; set; } = 1f;
        [Export] public float InnerRingWidth { get; set; } = 0.05f;
        [Export] public float EmissionBoost { get; set; } = 1.4f;

        public override void _Ready()
        {
            ImmediateMesh mesh = new ImmediateMesh();
            DrawHexRing(mesh, OuterRadius, RingWidth);
            DrawHexRing(mesh, OuterRadius * InnerRadiusRatio, InnerRingWidth);

            MeshInstance3D meshInstance = new MeshInstance3D();
            meshInstance.Name = "AutoHexMesh";
            meshInstance.Mesh = mesh;

            StandardMaterial3D material = new StandardMaterial3D();
            material.ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded;
            material.Transparency = BaseMaterial3D.TransparencyEnum.Alpha;
            material.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
            material.AlbedoColor = RingColor;
            material.EmissionEnabled = true;
            material.Emission = RingColor;
            material.EmissionEnergyMultiplier = EmissionBoost;
            meshInstance.MaterialOverride = material;

            AddChild(meshInstance);
        }

        /// <summary>六边形直边环带：外轮廓 radius 与内轮廓 radius-width 之间的 6 个四边形。</summary>
        private void DrawHexRing(ImmediateMesh mesh, float radius, float width)
        {
            if (mesh == null || radius <= width)
            {
                return;
            }

            float inner = radius - width;
            mesh.SurfaceBegin(Mesh.PrimitiveType.Triangles);
            for (int i = 0; i < 6; i++)
            {
                float a0 = Mathf.DegToRad(90f + i * 60f);
                float a1 = Mathf.DegToRad(90f + (i + 1) * 60f);
                Vector2 d0 = new Vector2(Mathf.Cos(a0), Mathf.Sin(a0));
                Vector2 d1 = new Vector2(Mathf.Cos(a1), Mathf.Sin(a1));

                // XZ 平面，Y=0；顶点朝 -Z（角度 90° 时 sin=1 → Z=-radius）。
                Vector3 o0 = new Vector3(d0.X * radius, 0f, -d0.Y * radius);
                Vector3 o1 = new Vector3(d1.X * radius, 0f, -d1.Y * radius);
                Vector3 i0 = new Vector3(d0.X * inner, 0f, -d0.Y * inner);
                Vector3 i1 = new Vector3(d1.X * inner, 0f, -d1.Y * inner);

                mesh.SurfaceAddVertex(o0);
                mesh.SurfaceAddVertex(o1);
                mesh.SurfaceAddVertex(i1);
                mesh.SurfaceAddVertex(o0);
                mesh.SurfaceAddVertex(i1);
                mesh.SurfaceAddVertex(i0);
            }

            mesh.SurfaceEnd();
        }
    }
}
