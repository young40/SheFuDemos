using Godot;
using System.Collections.Generic;

namespace Flower
{
    /// <summary>
    /// 单格放置区：一格一塔。作为 StaticBody3D 以便射线检测命中 Placement 层。
    /// 类名必须与文件名一致，关卡场景按 PlacementArea.cs 挂载。
    /// </summary>
    public partial class PlacementArea : StaticBody3D, IPlacementArea
    {
        [Export] public int GridWidth { get; set; } = 8;
        [Export] public int GridHeight { get; set; } = 6;
        [Export] public float CellSize { get; set; } = 2f;
        [Export] public bool AutoBuildCollision { get; set; } = true;
        [Export] public bool ShowGridVisual { get; set; } = true;
        [Export] public string TileTexturePath { get; set; } = "";
        [Export] public bool UnshadedTile { get; set; } = false;

        private readonly HashSet<long> occupied = new HashSet<long>();
        private bool built;

        private static long Key(int x, int y) => ((long)x << 32) ^ (uint)y;

        public override void _Ready()
        {
            CollisionLayer = Constant.PhysicsLayer.Placement;
            CollisionMask = 0;

            if (AutoBuildCollision && !built)
            {
                BuildCollisionAndVisual();
            }
        }

        public void BuildCollisionAndVisual()
        {
            built = true;

            // Remove auto-generated children from a previous build
            foreach (Node child in GetChildren())
            {
                if (child.Name.ToString().StartsWith("Auto"))
                {
                    child.QueueFree();
                }
            }

            float width = GridWidth * CellSize;
            float depth = GridHeight * CellSize;

            CollisionShape3D shape = new CollisionShape3D();
            shape.Name = "AutoCollision";
            BoxShape3D box = new BoxShape3D();
            box.Size = new Vector3(width, 0.2f, depth);
            shape.Shape = box;
            shape.Position = new Vector3(0f, 0.1f, 0f);
            AddChild(shape);

            if (ShowGridVisual)
            {
                bool singleCell = GridWidth == 1 && GridHeight == 1;
                Texture2D tileTex = null;
                string tilePath = string.IsNullOrEmpty(TileTexturePath)
                    ? "res://GameMain/Textures/UI/PlacementTile.png"
                    : TileTexturePath;
                if (ResourceLoader.Exists(tilePath))
                {
                    tileTex = GD.Load<Texture2D>(tilePath);
                }

                MeshInstance3D mesh = new MeshInstance3D();
                mesh.Name = "AutoMesh";
                PlaneMesh planeMesh = new PlaneMesh();
                planeMesh.Size = new Vector2(width, depth);
                mesh.Mesh = planeMesh;
                StandardMaterial3D mat = new StandardMaterial3D();
                mat.Transparency = BaseMaterial3D.TransparencyEnum.Alpha;
                mat.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
                if (UnshadedTile)
                {
                    mat.ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded;
                }
                if (tileTex != null)
                {
                    mat.AlbedoTexture = tileTex;
                    mat.Uv1Triplanar = true;
                    mat.Uv1Scale = new Vector3(GridWidth, GridHeight, 1f);
                    // Unity parity: dark platform with bright green cell edges.
                    mat.AlbedoColor = new Color(0.10f, 0.14f, 0.12f, 0.60f);
                }
                else
                {
                    mat.AlbedoColor = new Color(0.12f, 0.18f, 0.14f, 0.55f);
                }

                mesh.MaterialOverride = mat;
                mesh.Position = new Vector3(0f, 0.03f, 0f);
                AddChild(mesh);

                if (singleCell)
                {
                    // Single hex tile texture is the whole visual (Unity parity).
                    return;
                }

                // Bright green unshaded cell edges, matching the Unity grid.
                StandardMaterial3D lineMat = new StandardMaterial3D();
                lineMat.ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded;
                lineMat.AlbedoColor = new Color(0.25f, 0.80f, 0.42f, 0.80f);

                // Grid lines via thin boxes
                for (int x = 0; x <= GridWidth; x++)
                {
                    MeshInstance3D line = new MeshInstance3D();
                    line.Name = "AutoLineX" + x;
                    BoxMesh lineMesh = new BoxMesh();
                    lineMesh.Size = new Vector3(0.035f, 0.02f, depth);
                    line.Mesh = lineMesh;
                    line.MaterialOverride = lineMat;
                    line.Position = new Vector3(-width * 0.5f + x * CellSize, 0.06f, 0f);
                    AddChild(line);
                }

                for (int z = 0; z <= GridHeight; z++)
                {
                    MeshInstance3D line = new MeshInstance3D();
                    line.Name = "AutoLineZ" + z;
                    BoxMesh lineMesh = new BoxMesh();
                    lineMesh.Size = new Vector3(width, 0.02f, 0.035f);
                    line.Mesh = lineMesh;
                    line.MaterialOverride = lineMat;
                    line.Position = new Vector3(0f, 0.06f, -depth * 0.5f + z * CellSize);
                    AddChild(line);
                }
            }
        }

        public TowerFitStatus GetTowerFitStatus(IntVector2 position, IntVector2 size)
        {
            for (int x = 0; x < size.x; x++)
            {
                for (int y = 0; y < size.y; y++)
                {
                    int gx = position.x + x;
                    int gy = position.y + y;
                    if (gx < 0 || gy < 0 || gx >= GridWidth || gy >= GridHeight)
                    {
                        return TowerFitStatus.OutOfBounds;
                    }

                    if (occupied.Contains(Key(gx, gy)))
                    {
                        return TowerFitStatus.Overlaps;
                    }
                }
            }

            return TowerFitStatus.Fits;
        }

        public void Occupy(IntVector2 position, IntVector2 size)
        {
            for (int x = 0; x < size.x; x++)
            {
                for (int y = 0; y < size.y; y++)
                {
                    occupied.Add(Key(position.x + x, position.y + y));
                }
            }
        }

        public void Clear(IntVector2 position, IntVector2 size)
        {
            for (int x = 0; x < size.x; x++)
            {
                for (int y = 0; y < size.y; y++)
                {
                    occupied.Remove(Key(position.x + x, position.y + y));
                }
            }
        }

        public Vector3 GridToWorldPosition(IntVector2 gridPosition, IntVector2 size)
        {
            float ox = (GridWidth - size.x) * 0.5f;
            float oz = (GridHeight - size.y) * 0.5f;
            return GlobalPosition + new Vector3(
                (gridPosition.x - ox) * CellSize + size.x * CellSize * 0.5f,
                0.5f,
                (gridPosition.y - oz) * CellSize + size.y * CellSize * 0.5f);
        }

        public IntVector2 WorldToGridPosition(Vector3 worldPosition)
        {
            Vector3 local = worldPosition - GlobalPosition;
            float halfW = GridWidth * CellSize * 0.5f;
            float halfD = GridHeight * CellSize * 0.5f;
            int x = Mathf.FloorToInt((local.X + halfW) / CellSize);
            int y = Mathf.FloorToInt((local.Z + halfD) / CellSize);
            x = Mathf.Clamp(x, 0, Mathf.Max(0, GridWidth - 1));
            y = Mathf.Clamp(y, 0, Mathf.Max(0, GridHeight - 1));
            return new IntVector2(x, y);
        }
    }

    /// <summary>
    /// 炮塔放置网格：聚合多个 SingleTowerPlacementArea。
    /// </summary>
    public partial class TowerPlacementGrid : Node3D, IPlacementArea
    {
        private PlacementArea[] areas;

        public override void _Ready()
        {
            RefreshAreas();
        }

        public void RefreshAreas()
        {
            var list = new List<PlacementArea>();
            CollectAreas(this, list);
            areas = list.ToArray();
        }

        private static void CollectAreas(Node node, List<PlacementArea> list)
        {
            foreach (Node child in node.GetChildren())
            {
                if (child is PlacementArea area)
                {
                    list.Add(area);
                }

                CollectAreas(child, list);
            }
        }

        public TowerFitStatus GetTowerFitStatus(IntVector2 position, IntVector2 size)
        {
            if (areas == null || areas.Length == 0)
            {
                return TowerFitStatus.OutOfBounds;
            }

            foreach (PlacementArea area in areas)
            {
                if (area.GetTowerFitStatus(position, size) == TowerFitStatus.Fits)
                {
                    return TowerFitStatus.Fits;
                }
            }

            return TowerFitStatus.OutOfBounds;
        }

        public void Occupy(IntVector2 position, IntVector2 size)
        {
            if (areas == null)
            {
                return;
            }

            foreach (PlacementArea area in areas)
            {
                if (area.GetTowerFitStatus(position, size) == TowerFitStatus.Fits)
                {
                    area.Occupy(position, size);
                    return;
                }
            }
        }

        public void Clear(IntVector2 position, IntVector2 size)
        {
            if (areas == null)
            {
                return;
            }

            foreach (PlacementArea area in areas)
            {
                area.Clear(position, size);
            }
        }

        public Vector3 GridToWorldPosition(IntVector2 gridPosition, IntVector2 size)
        {
            if (areas != null && areas.Length > 0)
            {
                return areas[0].GridToWorldPosition(gridPosition, size);
            }

            return GlobalPosition;
        }

        public IntVector2 WorldToGridPosition(Vector3 worldPosition)
        {
            if (areas != null)
            {
                foreach (PlacementArea area in areas)
                {
                    Vector3 local = worldPosition - area.GlobalPosition;
                    float halfW = area.GridWidth * area.CellSize * 0.5f;
                    float halfD = area.GridHeight * area.CellSize * 0.5f;
                    if (Mathf.Abs(local.X) <= halfW && Mathf.Abs(local.Z) <= halfD)
                    {
                        return area.WorldToGridPosition(worldPosition);
                    }
                }
            }

            return IntVector2.zero;
        }
    }
}
