using Godot;
using Shefu.Runtime;
using Flower.Data;

namespace Flower
{
    /// <summary>
    /// 炮塔放置预览：跟随鼠标、检测可放置、尝试建造。
    /// 场景可选子节点 Mesh/Material 用于可放置状态着色。
    /// </summary>
    public partial class EntityTowerPreview : Entity
    {
        [Export] public float RaycastDistance { get; set; } = 200f;
        [Export] public Color ValidColor { get; set; } = new Color(0.2f, 1f, 0.4f, 0.6f);
        [Export] public Color InvalidColor { get; set; } = new Color(1f, 0.2f, 0.2f, 0.5f);

        private TowerData towerData;
        private IPlacementArea placementArea;
        private IntVector2 placeGrid;
        private bool canPlace;
        private MeshInstance3D previewMesh;
        private Material originalMaterial;

        public TowerData TowerData => towerData;
        public IPlacementArea PlacementArea => placementArea;
        public IntVector2 PlaceGrid => placeGrid;
        public bool CanPlace => canPlace;

        public override void OnShow(object userData)
        {
            base.OnShow(userData);

            if (userData is not EntityDataTowerPreview previewData || previewData.TowerData == null)
            {
                Log.Error("EntityTowerPreview userData invalid. EntityId='{0}'", Id);
                return;
            }

            towerData = previewData.TowerData;
            placementArea = null;
            placeGrid = IntVector2.zero;
            canPlace = false;

            previewMesh = EntityLogicEx.FindChildOfType<MeshInstance3D>(this);
            if (previewMesh != null)
            {
                originalMaterial = previewMesh.MaterialOverride;
            }
        }

        public override void OnUpdate(float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(elapseSeconds, realElapseSeconds);

            UpdatePlacementUnderCursor();
        }

        public override void OnHide(bool isShutdown, object userData)
        {
            towerData = null;
            placementArea = null;
            canPlace = false;

            if (previewMesh != null && originalMaterial != null)
            {
                previewMesh.MaterialOverride = originalMaterial;
            }

            base.OnHide(isShutdown, userData);
        }

        private void UpdatePlacementUnderCursor()
        {
            Viewport viewport = GetViewport();
            Camera3D camera = viewport?.GetCamera3D();
            if (viewport == null || camera == null || towerData == null)
            {
                canPlace = false;
                return;
            }

            Vector2 mousePos = viewport.GetMousePosition();
            PhysicsDirectSpaceState3D spaceState = camera.GetWorld3D()?.DirectSpaceState;
            if (spaceState == null)
            {
                canPlace = false;
                return;
            }

            Vector3 origin = camera.ProjectRayOrigin(mousePos);
            Vector3 target = origin + camera.ProjectRayNormal(mousePos) * RaycastDistance;
            PhysicsRayQueryParameters3D query = PhysicsRayQueryParameters3D.Create(
                origin, target, Constant.PhysicsLayer.Placement);

            Godot.Collections.Dictionary result = spaceState.IntersectRay(query);
            if (result.Count == 0)
            {
                canPlace = false;
                ApplyPreviewColor(false);
                return;
            }

            Vector3 hitPos = (Vector3)result["position"];
            Node collider = result["collider"].AsGodotObject() as Node;

            // 解析放置区域
            placementArea = EntityLogicEx.FindInAncestors<IPlacementArea>(collider)
                            ?? (collider as IPlacementArea);

            if (placementArea == null)
            {
                // 尝试从碰撞体同级/父级找 PlacementArea 节点
                Node parent = collider?.GetParent();
                while (parent != null && placementArea == null)
                {
                    placementArea = parent as IPlacementArea;
                    parent = parent.GetParent();
                }
            }

            if (placementArea == null)
            {
                canPlace = false;
                GlobalPosition = hitPos;
                ApplyPreviewColor(false);
                return;
            }

            IntVector2 size = ToIntVector2(towerData.Dimensions);
            placeGrid = placementArea.WorldToGridPosition(hitPos);
            TowerFitStatus status = placementArea.GetTowerFitStatus(placeGrid, size);
            canPlace = status == TowerFitStatus.Fits;

            Vector3 snapped = placementArea.GridToWorldPosition(placeGrid, size);
            GlobalPosition = snapped;
            ApplyPreviewColor(canPlace);
        }

        private static IntVector2 ToIntVector2(int[] dimensions)
        {
            if (dimensions == null || dimensions.Length < 2)
            {
                return IntVector2.one;
            }

            return new IntVector2(dimensions[0], dimensions[1]);
        }

        private void ApplyPreviewColor(bool valid)
        {
            if (previewMesh == null)
            {
                return;
            }

            StandardMaterial3D material = new StandardMaterial3D();
            material.Transparency = BaseMaterial3D.TransparencyEnum.Alpha;
            material.AlbedoColor = valid ? ValidColor : InvalidColor;
            material.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
            previewMesh.MaterialOverride = material;
        }

        /// <summary>
        /// 尝试建造。成功后预览会被 LevelControl 隐藏。
        /// </summary>
        public void TryBuildTower()
        {
            if (!canPlace || towerData == null || placementArea == null)
            {
                return;
            }

            // 能量不足时直接拒绝，避免占用格子
            TowerLevelData levelData = towerData.GetTowerLevelData(0);
            DataPlayer dataPlayer = GameEntry.Data.GetData<DataPlayer>();
            if (levelData != null && dataPlayer != null && dataPlayer.Energy < levelData.BuildEnergy)
            {
                Log.Warning("Not enough energy to build tower '{0}'.", towerData.Name);
                return;
            }

            IntVector2 size = ToIntVector2(towerData.Dimensions);
            TowerFitStatus status = placementArea.GetTowerFitStatus(placeGrid, size);
            if (status != TowerFitStatus.Fits)
            {
                canPlace = false;
                ApplyPreviewColor(false);
                return;
            }

            placementArea.Occupy(placeGrid, size);

            GameEntry.Event.FireNow(this, BuildTowerEventArgs.Create(
                towerData,
                placementArea,
                placeGrid,
                GlobalPosition,
                Quaternion.FromEuler(GlobalRotation)));
        }
    }
}
