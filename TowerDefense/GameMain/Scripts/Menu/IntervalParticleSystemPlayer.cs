using Godot;
using System.Collections.Generic;

namespace Flower
{
    /// <summary>
    /// 周期性重启（重新爆发）节点下所有 <see cref="GPUParticles3D"/>。
    /// 对应 Unity 菜单 EneryPylon_PFX 上的 IntervalParticleSystemPlayer
    /// （interval=4s，PlayOnAwake=true）。
    ///
    /// 战斗塔特效复用同一脚本：IntervalSeconds=0 且 PlayOnReady=false 时
    /// 不自动播放，由外部逻辑（EntityEnergyPylon 产出能量时）调用
    /// <see cref="Trigger"/> 爆发一次，等价 Unity 的 effect.Play(true)。
    ///
    /// 闪电粒子加入 "pivot_quad" 节点组后，本脚本会在运行时构建中心上移
    /// 0.37 的 1x1 billboard quad 作为 draw pass，等价 Unity
    /// ParticleSystemRenderer 的 m_Pivot (0, 0.37, 0)。
    /// （ArrayMesh 序列化为文本后在 4.7 以旧 surface 格式加载会失败，故改为
    /// 运行时经 AddSurfaceFromArrays 构建，不经文本反序列化。）
    /// </summary>
    public partial class IntervalParticleSystemPlayer : Node
    {
        private const string PivotQuadGroup = "pivot_quad";

        [Export]
        public float IntervalSeconds { get; set; } = 3f;

        [Export]
        public bool PlayOnReady { get; set; } = true;

        private readonly List<GpuParticles3D> particles = new();
        private float timer;

        public override void _Ready()
        {
            CollectInto(this);
            timer = 0f;
            if (PlayOnReady)
            {
                Trigger();
            }
        }

        public override void _Process(double delta)
        {
            if (IntervalSeconds <= 0f)
            {
                return;
            }

            timer += (float)delta;
            if (timer >= IntervalSeconds)
            {
                timer -= IntervalSeconds;
                Trigger();
            }
        }

        /// <summary>
        /// 立即重新爆发一次全部子粒子（含子节点），等价 ParticleSystem.Play(true)。
        /// </summary>
        public void Trigger()
        {
            foreach (var particle in particles)
            {
                if (!GodotObject.IsInstanceValid(particle))
                {
                    continue;
                }

                particle.Emitting = true;
                particle.Restart();
            }
        }

        private void CollectInto(Node node)
        {
            foreach (Node child in node.GetChildren())
            {
                if (child is GpuParticles3D particle)
                {
                    particles.Add(particle);
                    if (particle.IsInGroup(PivotQuadGroup))
                    {
                        particle.DrawPass1 = BuildPivotQuad();
                    }
                }

                CollectInto(child);
            }
        }

        /// <summary>
        /// 1x1 billboard quad，中心上移 0.37（顶点 y ∈ [-0.13, 0.87]）。
        /// 粒子缩放会同步放大该偏移，与 Unity m_Pivot 语义一致。
        /// 取引擎内置 QuadMesh 的标准顶点数组（含 tangent/正确 format），
        /// 仅上移顶点 y 后重建，保证与引擎原生 PrimitiveMesh 渲染路径一致。
        /// </summary>
        private static ArrayMesh BuildPivotQuad()
        {
            const float pivotY = 0.37f;

            var source = new QuadMesh { Size = new Vector2(1f, 1f) };
            var arrays = source.GetMeshArrays();

            var vertices = (Vector3[])arrays[(int)Mesh.ArrayType.Vertex];
            for (int i = 0; i < vertices.Length; i++)
            {
                vertices[i] = new Vector3(vertices[i].X, vertices[i].Y + pivotY, vertices[i].Z);
            }
            arrays[(int)Mesh.ArrayType.Vertex] = vertices;

            var mesh = new ArrayMesh();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
            return mesh;
        }
    }
}
