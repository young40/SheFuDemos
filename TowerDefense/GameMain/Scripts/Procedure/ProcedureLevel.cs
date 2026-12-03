using System.Collections.Generic;
using Godot;
using Shefu;
using Shefu.Event;
using Shefu.Fsm;
using Shefu.Procedure;
using Shefu.Runtime;
using Flower.Data;

namespace Flower.Procedure
{
    /// <summary>
    /// 关卡流程：驱动 LevelControl 主循环。
    /// </summary>
    public class ProcedureLevel : ProcedureBase
    {
        private IFsm<IProcedureManager> procedureOwner;
        private bool changeScene = false;
        private LevelControl levelControl;
        private float levelManagerWaitTimer;
        private bool levelControlReady;

        private const float LevelManagerTimeout = 3f;

        protected internal override void OnEnter(IFsm<IProcedureManager> procedureOwner)
        {
            base.OnEnter(procedureOwner);

            DataLevel dataLevel = GameEntry.Data.GetData<DataLevel>();
            if (dataLevel.CurrentLevel == null)
            {
                // Fallback: pick level 1 if we entered without a prior LoadLevel event.
                dataLevel.CurrentLevel = dataLevel.GetLevelData(1) ?? dataLevel.GetAllLevelData()[0];
                dataLevel.CurrentLevelId = dataLevel.CurrentLevel.Id;
            }

            this.procedureOwner = procedureOwner;
            this.changeScene = false;
            this.levelManagerWaitTimer = 0f;
            this.levelControlReady = false;

            GameEntry.Event.Subscribe(ChangeSceneEventArgs.EventId, OnChangeScene);
            GameEntry.Event.Subscribe(LoadLevelEventArgs.EventId, OnLoadLevel);
            GameEntry.Event.Subscribe(LevelStateChangeEventArgs.EventId, OnLevelStateChange);
            GameEntry.Event.Subscribe(ReloadLevelEventArgs.EventId, OnReloadLevel);
            GameEntry.Event.Subscribe(GameoverEventArgs.EventId, OnGameOver);
            GameEntry.Event.Subscribe(ShowPreviewTowerEventArgs.EventId, OnShowPreviewTower);
            GameEntry.Event.Subscribe(BuildTowerEventArgs.EventId, OnBuildTower);
            GameEntry.Event.Subscribe(HideTowerInLevelEventArgs.EventId, OnSellTower);
            GameEntry.Event.Subscribe(StartWaveEventArgs.EventId, OnStartWave);
            GameEntry.Event.Subscribe(SpawnEnemyEventArgs.EventId, OnSpawnEnemy);
            GameEntry.Event.Subscribe(HideEnemyEventArgs.EventId, OnHideEnemyEntity);
            GameEntry.Event.Subscribe(ShowEntityInLevelEventArgs.EventId, OnShowEntityInLevel);
            GameEntry.Event.Subscribe(HideEntityInLevelEventArgs.EventId, OnHideEntityInLevel);

            GD.Print("[TowerDefense] ProcedureLevel.OnEnter — waiting for LevelManager");
        }

        private bool TryInitLevelControl()
        {
            LevelManager levelPathManager = FindNode<LevelManager>("LevelManager");
            if (levelPathManager == null)
            {
                return false;
            }

            CameraInput cameraInput = FindNode<CameraInput>("GameCamera");
            if (cameraInput == null)
            {
                Log.Warning("Can not find CameraInput instance in scene (optional)");
            }

            DataLevel dataLevel = GameEntry.Data.GetData<DataLevel>();
            levelControl = LevelControl.Create(dataLevel.CurrentLevel, levelPathManager, cameraInput);
            levelControlReady = true;

            GameEntry.Sound.PlayMusic(EnumSound.GameBGM);
            levelControl.OnEnter();
            GD.Print("[TowerDefense] ProcedureLevel — level control ready");
            return true;
        }

        protected internal override void OnUpdate(IFsm<IProcedureManager> procedureOwner, float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(procedureOwner, elapseSeconds, realElapseSeconds);

            if (changeScene)
            {
                ChangeState<ProcedureChangeScene>(procedureOwner);
                return;
            }

            if (!levelControlReady)
            {
                levelManagerWaitTimer += realElapseSeconds;
                if (TryInitLevelControl())
                {
                    return;
                }

                if (levelManagerWaitTimer >= LevelManagerTimeout)
                {
                    Log.Error("LevelManager not found in scene after {0}s; CurrentScene={1}",
                        levelManagerWaitTimer.ToString("0.0"),
                        ((SceneTree)Engine.GetMainLoop())?.CurrentScene?.Name ?? "null");
                    levelControlReady = true; // stop retry spam
                }

                return;
            }

            levelControl?.Update(elapseSeconds, realElapseSeconds);
        }

        protected internal override void OnLeave(IFsm<IProcedureManager> procedureOwner, bool isShutdown)
        {
            base.OnLeave(procedureOwner, isShutdown);

            GameEntry.Event.Unsubscribe(ChangeSceneEventArgs.EventId, OnChangeScene);
            GameEntry.Event.Unsubscribe(LoadLevelEventArgs.EventId, OnLoadLevel);
            GameEntry.Event.Unsubscribe(LevelStateChangeEventArgs.EventId, OnLevelStateChange);
            GameEntry.Event.Unsubscribe(ReloadLevelEventArgs.EventId, OnReloadLevel);
            GameEntry.Event.Unsubscribe(GameoverEventArgs.EventId, OnGameOver);
            GameEntry.Event.Unsubscribe(ShowPreviewTowerEventArgs.EventId, OnShowPreviewTower);
            GameEntry.Event.Unsubscribe(BuildTowerEventArgs.EventId, OnBuildTower);
            GameEntry.Event.Unsubscribe(HideTowerInLevelEventArgs.EventId, OnSellTower);
            GameEntry.Event.Unsubscribe(StartWaveEventArgs.EventId, OnStartWave);
            GameEntry.Event.Unsubscribe(SpawnEnemyEventArgs.EventId, OnSpawnEnemy);
            GameEntry.Event.Unsubscribe(HideEnemyEventArgs.EventId, OnHideEnemyEntity);
            GameEntry.Event.Unsubscribe(ShowEntityInLevelEventArgs.EventId, OnShowEntityInLevel);
            GameEntry.Event.Unsubscribe(HideEntityInLevelEventArgs.EventId, OnHideEntityInLevel);

            CloseLevelUi();

            levelControl?.Quick();
            GameEntry.Sound.StopMusic();
            if (levelControl != null)
            {
                ReferencePool.Release(levelControl);
            }

            levelControl = null;
            levelControlReady = false;
        }

        private static void CloseLevelUi()
        {
            UIComponent ui = GameEntry.UI;
            if (ui == null)
            {
                return;
            }

            EnumUIForm[] forms =
            {
                EnumUIForm.UILevelMainInfoForm,
                EnumUIForm.UITowerListForm,
                EnumUIForm.UITowerControllerForm,
                EnumUIForm.UIPausePanelForm,
                EnumUIForm.UIGameOverForm,
                EnumUIForm.UIMask,
            };

            foreach (EnumUIForm formId in forms)
            {
                if (!ui.HasUIForm(formId))
                {
                    continue;
                }

                UIFormLogic formLogic = ui.GetUIForm(formId);
                if (formLogic != null)
                {
                    ui.CloseUIForm(formLogic);
                }
            }
        }

        private static T FindNode<T>(string name) where T : Godot.Node
        {
            SceneTree tree = (SceneTree)Engine.GetMainLoop();
            if (tree?.CurrentScene == null)
            {
                return null;
            }

            return tree.CurrentScene.FindChild(name, true, false) as T;
        }

        private void OnStartWave(object sender, GameEventArgs e)
        {
            if (e is StartWaveEventArgs)
            {
                levelControl?.StartWave();
            }
        }

        private void OnChangeScene(object sender, GameEventArgs e)
        {
            if (e is not ChangeSceneEventArgs ne)
            {
                return;
            }

            changeScene = true;
            procedureOwner.SetData(Constant.ProcedureData.NextSceneId, new VarInt32() { Value = ne.SceneId });
        }

        private void OnLoadLevel(object sender, GameEventArgs e)
        {
            if (e is not LoadLevelEventArgs ne || ne.LevelData?.SceneData == null)
            {
                Log.Error("Load level event param is invalid");
                return;
            }

            changeScene = true;
            procedureOwner.SetData(Constant.ProcedureData.NextSceneId, new VarInt32() { Value = ne.LevelData.SceneData.Id });
        }

        private void OnLevelStateChange(object sender, GameEventArgs e)
        {
            if (e is not LevelStateChangeEventArgs ne || levelControl == null)
            {
                return;
            }

            if (ne.CurrentState == EnumLevelState.Pause)
            {
                levelControl.Pause();
            }
            else if (ne.LastState == EnumLevelState.Pause)
            {
                levelControl.Resume();
            }
        }

        private void OnGameOver(object sender, GameEventArgs e)
        {
            if (e is GameoverEventArgs ne)
            {
                levelControl?.Gameover(ne.EnumGameOverType, ne.StarCount);
            }
        }

        private void OnReloadLevel(object sender, GameEventArgs e)
        {
            if (e is ReloadLevelEventArgs ne && ne.LevelData != null)
            {
                levelControl?.Restart();
            }
        }

        private void OnShowPreviewTower(object sender, GameEventArgs e)
        {
            if (e is ShowPreviewTowerEventArgs ne)
            {
                levelControl?.ShowPreviewTower(ne.TowerData);
            }
        }

        private void OnBuildTower(object sender, GameEventArgs e)
        {
            if (e is BuildTowerEventArgs ne)
            {
                levelControl?.CreateTower(ne.TowerData, ne.PlacementArea, ne.PlaceGrid, ne.Position, ne.Rotation);
            }
        }

        private void OnSellTower(object sender, GameEventArgs e)
        {
            if (e is HideTowerInLevelEventArgs ne)
            {
                levelControl?.HideTower(ne.TowerSerialId);
            }
        }

        private void OnSpawnEnemy(object sender, GameEventArgs e)
        {
            if (e is SpawnEnemyEventArgs ne)
            {
                levelControl?.SpawnEnemy(ne.EnemyId);
            }
        }

        private void OnHideEnemyEntity(object sender, GameEventArgs e)
        {
            if (e is HideEnemyEventArgs ne)
            {
                levelControl?.HideEnemyEntity(ne.EntityId);
            }
        }

        private void OnShowEntityInLevel(object sender, GameEventArgs e)
        {
            if (e is ShowEntityInLevelEventArgs ne)
            {
                levelControl?.ShowEntity(ne.EntityId, ne.Type, ne.ShowSuccess, ne.EntityData);
            }
        }

        private void OnHideEntityInLevel(object sender, GameEventArgs e)
        {
            if (e is HideEntityInLevelEventArgs ne)
            {
                levelControl?.HideEntity(ne.EntityId);
            }
        }
    }
}
