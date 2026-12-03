using Godot;
using Shefu;
using Shefu.Fsm;
using Shefu.Procedure;
using Shefu.Runtime;
using Flower.Data;

namespace Flower.Procedure
{
    /// <summary>
    /// 改变场景流程。等待新场景真正就绪后再切入 Menu/Level，避免大资源加载竞态。
    /// </summary>
    public class ProcedureChangeScene : ProcedureBase
    {
        private IFsm<IProcedureManager> procedureOwner;
        private string pendingScenePath;
        private int pendingSceneId;
        private float waitElapsed;
        private bool sceneSwapRequested;

        private const float SceneReadyTimeout = 8f;
        private const float SceneReadyPoll = 0.05f;

        protected internal override void OnEnter(IFsm<IProcedureManager> procedureOwner)
        {
            base.OnEnter(procedureOwner);
            this.procedureOwner = procedureOwner;
            waitElapsed = 0f;
            sceneSwapRequested = false;
            pendingScenePath = null;

            if (GameEntry.Base != null)
            {
                GameEntry.Base.GameSpeed = 1f;
            }

            // Close open UI so menu/HUD never covers the next scene.
            GameEntry.UI?.CloseAllLoadedUIForms();

            pendingSceneId = procedureOwner.GetData<VarInt32>(Constant.ProcedureData.NextSceneId).Value;
            SceneData sceneData = GameEntry.Data.GetData<DataScene>().GetSceneData(pendingSceneId);
            if (sceneData == null)
            {
                Log.Warning("Can not load scene '{0}' from data table.", pendingSceneId.ToString());
                ChangeToNextProcedure();
                return;
            }

            pendingScenePath = sceneData.AssetPath;
            if (!pendingScenePath.StartsWith("res://") && !pendingScenePath.StartsWith("user://"))
            {
                pendingScenePath = "res://" + pendingScenePath;
            }

            GD.Print(string.Format("[TowerDefense] ProcedureChangeScene — loading scene '{0}' (id={1})", pendingScenePath, pendingSceneId));

            // Defer tree mutations (sound/entity hide + ChangeSceneToFile).
            Callable.From(() =>
            {
                GameEntry.Sound?.StopAllLoadingSounds();
                GameEntry.Sound?.StopAllLoadedSounds();
                GameEntry.Entity?.HideAllLoadedEntities();

                SceneTree tree = (SceneTree)Engine.GetMainLoop();
                tree.ChangeSceneToFile(pendingScenePath);
                sceneSwapRequested = true;
            }).CallDeferred();
        }

        protected internal override void OnUpdate(IFsm<IProcedureManager> procedureOwner, float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(procedureOwner, elapseSeconds, realElapseSeconds);

            if (!sceneSwapRequested || string.IsNullOrEmpty(pendingScenePath))
            {
                return;
            }

            waitElapsed += realElapseSeconds;
            SceneTree tree = (SceneTree)Engine.GetMainLoop();
            Node current = tree?.CurrentScene;
            bool ready = current != null
                && pendingScenePath.EndsWith("/" + current.Name + ".tscn");

            // Also accept when CurrentScene script is GameMainRoot and name matches file.
            if (!ready && current != null)
            {
                string expectedName = System.IO.Path.GetFileNameWithoutExtension(pendingScenePath);
                ready = current.Name == expectedName;
            }

            if (ready)
            {
                ChangeToNextProcedure();
                return;
            }

            if (waitElapsed >= SceneReadyTimeout)
            {
                Log.Warning("Scene '{0}' not ready after {1}s; continue anyway. CurrentScene={2}",
                    pendingScenePath, waitElapsed.ToString("0.0"), current?.Name ?? "null");
                ChangeToNextProcedure();
            }
        }

        protected internal override void OnLeave(IFsm<IProcedureManager> procedureOwner, bool isShutdown)
        {
            base.OnLeave(procedureOwner, isShutdown);
            sceneSwapRequested = false;
            pendingScenePath = null;
        }

        private void ChangeToNextProcedure()
        {
            sceneSwapRequested = false;
            int menuSceneId = GameEntry.Config.GetInt(Constant.Config.SceneMenu, 2);
            if (pendingSceneId == menuSceneId)
            {
                ChangeState<ProcedureMenu>(procedureOwner);
            }
            else
            {
                ChangeState<ProcedureLevel>(procedureOwner);
            }
        }
    }
}
