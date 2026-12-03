using System;
using System.Collections.Generic;
using Godot;
using Shefu;
using Shefu.Entity;
using Shefu.Runtime;
using Flower.Data;

namespace Flower
{
    /// <summary>
    /// 关卡控制：建造/出售塔、刷怪、暂停、结算。
    /// </summary>
    public partial class LevelControl : IReference
    {
        private Level level;
        private LevelManager levelManager;
        private CameraInput cameraInput;
        private EntityLoader entityLoader;

        private int? uiMaskFormSerialId;
        private DataLevel dataLevel;
        private DataPlayer dataPlayer;
        private DataTower dataTower;
        private DataEnemy dataEnemy;

        private TowerData previewTowerData;
        private IEntity previewTowerEntity;
        private EntityTowerPreview previewTowerEntityLogic;
        private bool isBuilding;
        private bool pause;
        private bool leftPressedLastFrame;
        private bool rightPressedLastFrame;

        private Dictionary<int, TowerInfo> dicTowerInfo;
        private Dictionary<int, EntityEnemy> dicEntityEnemy;

        public LevelControl()
        {
            dicTowerInfo = new Dictionary<int, TowerInfo>();
            dicEntityEnemy = new Dictionary<int, EntityEnemy>();
        }

        public static LevelControl Create(LevelData levelData, LevelManager levelPathManager, CameraInput cameraInput)
        {
            LevelControl levelControl = ReferencePool.Acquire<LevelControl>();
            levelControl.level = Level.Create(levelData);
            levelControl.levelManager = levelPathManager;
            levelControl.cameraInput = cameraInput;
            return levelControl;
        }

        public void OnEnter()
        {
            entityLoader = EntityLoader.Create(this);
            dataLevel = GameEntry.Data.GetData<DataLevel>();
            dataPlayer = GameEntry.Data.GetData<DataPlayer>();
            dataTower = GameEntry.Data.GetData<DataTower>();
            dataEnemy = GameEntry.Data.GetData<DataEnemy>();

            dataPlayer.Reset(GameEntry.Config.GetInt(Constant.Config.PlayerHP, 10), level.InitEnergy);
            dataLevel.CurrentLevel = level.LevelData;
            dataLevel.LevelState = EnumLevelState.Prepare;

            GameEntry.Event.Subscribe(HidePreviewTowerEventArgs.EventId, OnHidePreviewTowerEvent);

            GameEntry.UI.OpenUIForm(EnumUIForm.UILevelMainInfoForm);
            GameEntry.UI.OpenUIForm(EnumUIForm.UITowerListForm);

            entityLoader.ShowEntity(EnumEntity.Player, null,
                EntityData.Create(level.PlayerPosition, level.PlayerQuaternion));
        }

        public void Update(float elapseSeconds, float realElapseSeconds)
        {
            if (level == null)
            {
                return;
            }

            if (dataLevel.LevelState != EnumLevelState.Prepare && dataLevel.LevelState != EnumLevelState.Normal)
            {
                return;
            }

            if (!level.Finish)
            {
                level.ProcessLevel(elapseSeconds, realElapseSeconds);
            }

            bool leftPressed = Input.IsMouseButtonPressed(MouseButton.Left);
            bool rightPressed = Input.IsMouseButtonPressed(MouseButton.Right);
            bool leftJustPressed = leftPressed && !leftPressedLastFrame;
            bool rightJustPressed = rightPressed && !rightPressedLastFrame;

            if (isBuilding)
            {
                if (leftJustPressed && previewTowerEntityLogic != null && previewTowerEntityLogic.CanPlace)
                {
                    previewTowerEntityLogic.TryBuildTower();
                }

                if (rightJustPressed)
                {
                    HidePreviewTower();
                }
            }
            else if (leftJustPressed)
            {
                TrySelectTowerUnderCursor();
            }

            leftPressedLastFrame = leftPressed;
            rightPressedLastFrame = rightPressed;
        }

        private void TrySelectTowerUnderCursor()
        {
            Viewport viewport = GameEntry.Instance?.GetViewport();
            Camera3D camera = viewport?.GetCamera3D();
            if (viewport == null || camera == null)
            {
                return;
            }

            Vector2 mousePos = viewport.GetMousePosition();
            PhysicsDirectSpaceState3D spaceState = camera.GetWorld3D().DirectSpaceState;
            PhysicsRayQueryParameters3D query = PhysicsRayQueryParameters3D.Create(
                camera.ProjectRayOrigin(mousePos),
                camera.ProjectRayOrigin(mousePos) + camera.ProjectRayNormal(mousePos) * 1000f,
                Constant.PhysicsLayer.Towers);

            Godot.Collections.Dictionary result = spaceState.IntersectRay(query);
            if (result.Count > 0 && result["collider"].AsGodotObject() is Node collider)
            {
                EntityTowerBase entityTowerBase = FindLogicInAncestors<EntityTowerBase>(collider);
                entityTowerBase?.ShowControlForm();
            }
        }

        private static T FindLogicInAncestors<T>(Node node) where T : Node
        {
            Node current = node;
            while (current != null)
            {
                if (current is T match)
                {
                    return match;
                }

                current = current.GetParent();
            }

            return null;
        }

        public void ShowPreviewTower(TowerData towerData)
        {
            if (towerData == null)
            {
                return;
            }

            previewTowerData = towerData;
            uiMaskFormSerialId = GameEntry.UI.OpenUIForm(EnumUIForm.UIMask);

            entityLoader.ShowEntity(towerData.PreviewEntityId, (entity) =>
            {
                previewTowerEntity = entity;
                previewTowerEntityLogic = entity as EntityTowerPreview;
                if (previewTowerEntityLogic == null)
                {
                    Log.Error("Entity '{0}' logic type invalid, need EntityTowerPreview", entity.Id);
                    return;
                }

                TowerLevelData towerLevelData = towerData.GetTowerLevelData(0);
                if (towerLevelData == null)
                {
                    Log.Error("Tower '{0}' Level '{1}' data is null.", towerData.Name, 0);
                    return;
                }

                EntityDataRadiusVisualiser entityDataRadiusVisualiser = EntityDataRadiusVisualiser.Create(towerLevelData.Range);
                entityLoader.ShowEntity(EnumEntity.RadiusVisualiser, (radiusEntity) =>
                {
                    GameEntry.Entity.AttachEntity(radiusEntity, previewTowerEntity);
                }, entityDataRadiusVisualiser);

                isBuilding = true;
            }, EntityDataTowerPreview.Create(towerData));
        }

        private void OnHidePreviewTowerEvent(object sender, Shefu.Event.GameEventArgs e)
        {
            // UIMask 点击 / 外部取消建造。
            if (isBuilding || previewTowerData != null)
            {
                HidePreviewTower();
            }
        }

        public void HidePreviewTower()
        {
            TowerData hidingTowerData = previewTowerData;

            if (uiMaskFormSerialId != null)
            {
                GameEntry.UI.CloseUIForm(uiMaskFormSerialId.Value);
            }

            if (previewTowerEntity != null)
            {
                entityLoader.HideEntity(previewTowerEntity);
            }

            // 先清状态再广播，避免事件回灌导致重入。
            uiMaskFormSerialId = null;
            previewTowerEntity = null;
            previewTowerData = null;
            isBuilding = false;

            GameEntry.Event.Fire(this, HidePreviewTowerEventArgs.Create(hidingTowerData));
        }

        public void CreateTower(TowerData towerData, IPlacementArea placementArea, IntVector2 placeGrid, Vector3 position, Quaternion rotation)
        {
            if (towerData == null)
            {
                return;
            }

            TowerLevelData towerLevelData = towerData.GetTowerLevelData(0);
            if (dataPlayer.Energy < towerLevelData.BuildEnergy)
            {
                return;
            }

            dataPlayer.Energy -= towerLevelData.BuildEnergy;
            GameEntry.Event.FireNow(this, PlayerEnergyChangeEventArgs.Create(
                dataPlayer.Energy + towerLevelData.BuildEnergy, dataPlayer.Energy));

            Tower tower = dataTower.CreateTower(towerData.Id);
            if (tower == null)
            {
                Log.Error("Create tower fail, Tower data id is '{0}'.", towerData.Id);
                return;
            }

            entityLoader.ShowEntity(towerData.EntityId, (entity) =>
            {
                EntityTowerBase entityTowerBase = entity as EntityTowerBase;
                dicTowerInfo[tower.SerialId] = TowerInfo.Create(tower, entityTowerBase, placementArea, placeGrid);
            }, EntityDataTower.Create(tower, position, rotation));

            HidePreviewTower();
        }

        public void HideTower(int towerSerialId)
        {
            if (!dicTowerInfo.TryGetValue(towerSerialId, out TowerInfo towerInfo))
            {
                return;
            }

            entityLoader.HideEntity(towerInfo.EntityTower);
            if (towerInfo.PlacementArea != null && towerInfo.Tower?.Dimensions != null && towerInfo.Tower.Dimensions.Length >= 2)
            {
                towerInfo.PlacementArea.Clear(towerInfo.PlaceGrid, new IntVector2(towerInfo.Tower.Dimensions[0], towerInfo.Tower.Dimensions[1]));
            }
            dataTower.DestroyTower(towerInfo.Tower);
            dicTowerInfo.Remove(towerSerialId);
            ReferencePool.Release(towerInfo);
        }

        private void HideAllTower()
        {
            List<int> towerSerialIds = new List<int>(dicTowerInfo.Keys);
            foreach (int serialId in towerSerialIds)
            {
                HideTower(serialId);
            }
        }

        public void SpawnEnemy(int enemyId)
        {
            EnemyData enemyData = dataEnemy.GetEnemyData(enemyId);
            if (enemyData == null)
            {
                Log.Error("Can not get enemy data by id '{0}'.", enemyId);
                return;
            }

            LevelPath path = levelManager.GetLevelPath();
            Node3D startNode = levelManager.GetStartPathNode();
            Vector3 startPos = startNode != null ? startNode.GlobalPosition - new Vector3(0, 0.2f, 0) : Vector3.Zero;

            entityLoader.ShowEntity(enemyData.EntityId, (entity) =>
            {
                if (entity is EntityEnemy entityEnemy)
                {
                    dicEntityEnemy[entity.Id] = entityEnemy;
                }
            }, EntityDataEnemy.Create(enemyData, path, startPos, Quaternion.Identity));
        }

        public void HideEnemyEntity(int serialId)
        {
            if (!dicEntityEnemy.ContainsKey(serialId))
            {
                Log.Error("Can't find enemy entity serial id '{0}'.", serialId);
                return;
            }

            entityLoader.HideEntity(serialId);
            dicEntityEnemy.Remove(serialId);

            if (level.Finish && dicEntityEnemy.Count <= 0)
            {
                dataLevel.GameSuccess();
            }
        }

        private void HideAllEnemyEntity()
        {
            foreach (EntityEnemy enemy in dicEntityEnemy.Values)
            {
                entityLoader.HideEntity(enemy);
            }

            dicEntityEnemy.Clear();
        }

        public void ShowEntity(int entityId, Type entityType, Action<IEntity> showSuccess, EntityData entityData)
        {
            entityLoader.ShowEntity(entityId, (entity) =>
            {
                if (pause && entity is IPause iPause)
                {
                    iPause.Pause();
                }

                showSuccess?.Invoke(entity);
            }, entityData);
        }

        public void HideEntity(int entityId)
        {
            entityLoader.HideEntity(entityId);
        }

        public void StartWave()
        {
            dataLevel.LevelState = EnumLevelState.Normal;
            level.StartWave();
        }

        public void Pause()
        {
            pause = true;
            dataLevel.LevelState = EnumLevelState.Pause;

            foreach (IEntity entity in entityLoader.GetAllEntities())
            {
                if (entity is IPause iPause)
                {
                    iPause.Pause();
                }
            }

            cameraInput?.Pause();
        }

        public void Resume()
        {
            pause = false;
            dataLevel.LevelState = EnumLevelState.Normal;

            foreach (IEntity entity in entityLoader.GetAllEntities())
            {
                if (entity is IPause iPause)
                {
                    iPause.Resume();
                }
            }

            cameraInput?.Resume();
        }

        public void Restart()
        {
            if (pause)
            {
                Resume();
            }

            HideAllTower();
            HideAllEnemyEntity();
        }

        public void Gameover(EnumGameOverType enumGameOverType, int starCount)
        {
            HidePreviewTower();
            Pause();
            GameEntry.UI.OpenUIForm(EnumUIForm.UIGameOverForm, UIGameOverFormOpenParam.Create(level.LevelData, enumGameOverType, starCount));
        }

        public void Quick()
        {
            GameEntry.Event.Unsubscribe(HidePreviewTowerEventArgs.EventId, OnHidePreviewTowerEvent);

            if (pause)
            {
                Resume();
            }

            HideAllTower();
            entityLoader?.HideAllEntity();
        }

        public void Clear()
        {
            level = null;
            levelManager = null;
            cameraInput = null;

            if (entityLoader != null)
            {
                ReferencePool.Release(entityLoader);
            }

            entityLoader = null;
            uiMaskFormSerialId = null;
            dataPlayer = null;
            dataTower = null;
            dataEnemy = null;
            dataLevel = null;
            previewTowerData = null;
            previewTowerEntity = null;
            previewTowerEntityLogic = null;
            isBuilding = false;
            pause = false;
            dicTowerInfo.Clear();
            dicEntityEnemy.Clear();
        }
    }
}
