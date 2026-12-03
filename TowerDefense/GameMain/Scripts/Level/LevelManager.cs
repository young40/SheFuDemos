using Godot;

namespace Flower
{
    /// <summary>
    /// 关卡路径管理：按权重随机取一条路径。
    /// </summary>
    public partial class LevelManager : Node3D
    {
        [Export]
        public NodePath[] LevelPathPaths { get; set; } = System.Array.Empty<NodePath>();

        [Export]
        public float[] Weights { get; set; } = System.Array.Empty<float>();

        private LevelPath[] levelPaths;
        private float totalWeight;

        public override void _Ready()
        {
            var paths = new System.Collections.Generic.List<LevelPath>();
            foreach (Node child in GetChildren())
            {
                if (child is LevelPath levelPath)
                {
                    paths.Add(levelPath);
                }
            }

            levelPaths = paths.ToArray();

            if (Weights == null || Weights.Length != levelPaths.Length)
            {
                Weights = new float[levelPaths.Length];
                for (int i = 0; i < Weights.Length; i++)
                {
                    Weights[i] = 1f;
                }
            }

            totalWeight = 0f;
            for (int i = 0; i < Weights.Length; i++)
            {
                totalWeight += Weights[i];
            }
        }

        public LevelPath GetLevelPath()
        {
            if (levelPaths == null || levelPaths.Length == 0 || totalWeight <= 0f)
            {
                return null;
            }

            float random = (float)GD.RandRange(0.0, totalWeight);
            float sum = 0f;
            for (int i = 0; i < levelPaths.Length; i++)
            {
                sum += Weights[i];
                if (sum > random)
                {
                    return levelPaths[i];
                }
            }

            return levelPaths[levelPaths.Length - 1];
        }

        public Node3D GetStartPathNode()
        {
            LevelPath levelPath = GetLevelPath();
            if (levelPath == null || levelPath.PathNodes == null || levelPath.PathNodes.Length == 0)
            {
                return null;
            }

            return levelPath.PathNodes[0];
        }
    }
}
