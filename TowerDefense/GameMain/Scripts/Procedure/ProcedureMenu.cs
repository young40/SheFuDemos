using Godot;
using Shefu;
using Shefu.Fsm;
using Shefu.Procedure;
using Shefu.Runtime;
using Flower.Data;

namespace Flower.Procedure
{
    /// <summary>
    /// 主菜单流程。
    /// </summary>
    public class ProcedureMenu : ProcedureBase
    {
        private IFsm<IProcedureManager> procedureOwner;
        private bool changeScene = false;

        protected internal override void OnEnter(IFsm<IProcedureManager> procedureOwner)
        {
            base.OnEnter(procedureOwner);

            this.procedureOwner = procedureOwner;
            this.changeScene = false;

            GameEntry.Event.Subscribe(ChangeSceneEventArgs.EventId, OnChangeScene);
            GameEntry.Event.Subscribe(LoadLevelEventArgs.EventId, OnLoadLevel);

            GameEntry.UI.OpenUIForm(EnumUIForm.UIMainMenuForm);
            GameEntry.Sound.PlayMusic(EnumSound.MenuBGM);

            GD.Print("[TowerDefense] ProcedureMenu.OnEnter — menu form opened");

            // 对标验证钩子：TD_GROUP_PROBE=1 时 dump 资源组状态并模拟点击关卡卡片触发分包下载。
            if (GroupDownloadProbe.Enabled)
            {
                DataLevel dataLevel = GameEntry.Data.GetData<DataLevel>();
                System.Collections.Generic.List<string> groupNames = new System.Collections.Generic.List<string>();
                if (dataLevel != null)
                {
                    foreach (LevelData level in dataLevel.GetAllLevelData())
                    {
                        if (level != null && !string.IsNullOrEmpty(level.ResourceGroupName))
                        {
                            groupNames.Add(level.ResourceGroupName);
                        }
                    }
                }
                GroupDownloadProbe.Run(groupNames.ToArray());
            }
        }

        protected internal override void OnUpdate(IFsm<IProcedureManager> procedureOwner, float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(procedureOwner, elapseSeconds, realElapseSeconds);

            if (changeScene)
            {
                ChangeState<ProcedureChangeScene>(procedureOwner);
            }
        }

        protected internal override void OnLeave(IFsm<IProcedureManager> procedureOwner, bool isShutdown)
        {
            base.OnLeave(procedureOwner, isShutdown);
            GameEntry.Sound.StopMusic();
            GameEntry.Event.Unsubscribe(ChangeSceneEventArgs.EventId, OnChangeScene);
            GameEntry.Event.Unsubscribe(LoadLevelEventArgs.EventId, OnLoadLevel);

            // Mirror StarForce: never leave menu forms open across scene transitions.
            UIComponent ui = GameEntry.UI;
            if (ui != null)
            {
                if (ui.HasUIForm(EnumUIForm.UIMainMenuForm))
                {
                    UIFormLogic mainMenu = ui.GetUIForm(EnumUIForm.UIMainMenuForm);
                    if (mainMenu != null)
                    {
                        ui.CloseUIForm(mainMenu);
                    }
                }

                if (ui.HasUIForm(EnumUIForm.UILevelSelectForm))
                {
                    UIFormLogic levelSelect = ui.GetUIForm(EnumUIForm.UILevelSelectForm);
                    if (levelSelect != null)
                    {
                        ui.CloseUIForm(levelSelect);
                    }
                }

                if (ui.HasUIForm(EnumUIForm.UIOptionsForm))
                {
                    UIFormLogic options = ui.GetUIForm(EnumUIForm.UIOptionsForm);
                    if (options != null)
                    {
                        ui.CloseUIForm(options);
                    }
                }
            }
        }

        private void OnChangeScene(object sender, Shefu.Event.GameEventArgs e)
        {
            ChangeSceneEventArgs ne = (ChangeSceneEventArgs)e;
            if (ne == null)
            {
                return;
            }

            changeScene = true;
            procedureOwner.SetData(Constant.ProcedureData.NextSceneId, new VarInt32() { Value = ne.SceneId });
        }

        private void OnLoadLevel(object sender, Shefu.Event.GameEventArgs e)
        {
            LoadLevelEventArgs ne = (LoadLevelEventArgs)e;
            if (ne?.LevelData?.SceneData == null)
            {
                Log.Error("Load level event param is null");
                return;
            }

            DataLevel dataLevel = GameEntry.Data.GetData<DataLevel>();
            if (dataLevel != null)
            {
                dataLevel.CurrentLevel = ne.LevelData;
                dataLevel.CurrentLevelId = ne.LevelData.Id;
                dataLevel.LevelState = EnumLevelState.Prepare;
            }

            changeScene = true;
            procedureOwner.SetData(Constant.ProcedureData.NextSceneId, new VarInt32() { Value = ne.LevelData.SceneData.Id });
        }
    }
}
