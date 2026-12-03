using Godot;

namespace Flower
{
    /// <summary>
    /// 放置网格中的单个格子：可视化占用状态，也可作为独立放置点。
    /// 通常作为 TowerPlacementGrid 的子节点生成，或用于 SingleTowerPlacementArea。
    /// </summary>
    public partial class PlacementTile : Node3D, IPlacementArea
    {
        [Export] public Vector3 TileSize { get; set; } = new Vector3(2f, 0.1f, 2f);
        [Export] public Color FreeColor { get; set; } = new Color(0.3f, 0.8f, 0.4f, 0.35f);
        [Export] public Color BlockedColor { get; set; } = new Color(0.9f, 0.3f, 0.3f, 0.35f);

        private MeshInstance3D meshInstance;
        private bool occupied;
        private TowerPlacementGrid ownerGrid;
        private IntVector2 gridCoord;

        public bool IsOccupied => occupied;
        public IntVector2 GridCoord => gridCoord;

        public override void _Ready()
        {
            meshInstance = GetNodeOrNull<MeshInstance3D>("Mesh");
            if (meshInstance == null)
            {
                meshInstance = new MeshInstance3D();
                meshInstance.Name = "Mesh";
                BoxMesh box = new BoxMesh();
                box.Size = TileSize;
                meshInstance.Mesh = box;
                AddChild(meshInstance);
            }

            ApplyColor();
        }

        /// <summary>
        /// 由网格注册。
        /// </summary>
        public void Bind(TowerPlacementGrid grid, IntVector2 coord)
        {
            ownerGrid = grid;
            gridCoord = coord;
        }

        public TowerFitStatus GetTowerFitStatus(IntVector2 position, IntVector2 size)
        {
            if (ownerGrid != null)
            {
                return ownerGrid.GetTowerFitStatus(position, size);
            }

            return occupied ? TowerFitStatus.Overlaps : TowerFitStatus.Fits;
        }

        public void Occupy(IntVector2 position, IntVector2 size)
        {
            if (ownerGrid != null)
            {
                ownerGrid.Occupy(position, size);
            }

            occupied = true;
            ApplyColor();
        }

        public void Clear(IntVector2 position, IntVector2 size)
        {
            if (ownerGrid != null)
            {
                ownerGrid.Clear(position, size);
            }

            occupied = false;
            ApplyColor();
        }

        public Vector3 GridToWorldPosition(IntVector2 gridPosition, IntVector2 size)
        {
            if (ownerGrid != null)
            {
                return ownerGrid.GridToWorldPosition(gridPosition, size);
            }

            return GlobalPosition;
        }

        public IntVector2 WorldToGridPosition(Vector3 worldPosition)
        {
            if (ownerGrid != null)
            {
                return ownerGrid.WorldToGridPosition(worldPosition);
            }

            return gridCoord;
        }

        private void ApplyColor()
        {
            if (meshInstance == null)
            {
                return;
            }

            StandardMaterial3D material = new StandardMaterial3D();
            material.Transparency = BaseMaterial3D.TransparencyEnum.Alpha;
            material.AlbedoColor = occupied ? BlockedColor : FreeColor;
            meshInstance.MaterialOverride = material;
        }
    }
}
