using Godot;

namespace Flower
{
    /// <summary>
    /// 关卡路径：有序路径点。
    /// </summary>
    public partial class LevelPath : Node3D
    {
        [Export]
        public NodePath[] PathNodePaths { get; set; } = System.Array.Empty<NodePath>();

        private Node3D[] pathNodes;

        public Node3D[] PathNodes
        {
            get
            {
                if (pathNodes == null)
                {
                    ResolveNodes();
                }

                return pathNodes;
            }
        }

        public override void _Ready()
        {
            ResolveNodes();
        }

        private void ResolveNodes()
        {
            if (PathNodePaths == null || PathNodePaths.Length == 0)
            {
                // Fallback: use Marker3D children in order
                var markers = new System.Collections.Generic.List<Node3D>();
                foreach (Node child in GetChildren())
                {
                    if (child is Node3D node3D)
                    {
                        markers.Add(node3D);
                    }
                }

                pathNodes = markers.ToArray();
                return;
            }

            pathNodes = new Node3D[PathNodePaths.Length];
            for (int i = 0; i < PathNodePaths.Length; i++)
            {
                pathNodes[i] = GetNodeOrNull<Node3D>(PathNodePaths[i]);
            }
        }
    }
}
