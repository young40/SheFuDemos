//------------------------------------------------------------
// Shefu L3 demo. Port of StarForce's ProcedureChangeScene.
// Reads the next scene id from the FSM data, looks it up in DRScene, then swaps
// the active Godot scene (ChangeSceneToFile) and plays its background music.
// L1 Scene/SceneManager is not ported yet (T16), so the GF SceneManager.LoadScene
// path is replaced by Godot-native ChangeSceneToFile — the autoloads (and thus the
// procedure FSM in GameEntry) persist across the swap.
//------------------------------------------------------------

using Godot;
using Shefu;
using Shefu.DataTable;
using Shefu.Fsm;
using Shefu.Procedure;
using Shefu.Runtime;

namespace StarForce.Procedure
{
    /// <summary>
    /// 改变场景流程：读取下一场景并加载，完成后播放背景音乐并切入主流程。
    /// </summary>
    public class ProcedureChangeScene : ProcedureBase
    {
        private int m_BackgroundMusicId;
        private bool m_ChangeToMenu;

        protected internal override void OnEnter(IFsm<IProcedureManager> procedureOwner)
        {
            base.OnEnter(procedureOwner);
            GD.Print("[Shefu Demo] ProcedureChangeScene.OnEnter");

            // 停止所有声音与实体（StarForce 在进入新场景前清理）。
            SoundComponent soundComponent = Shefu.Runtime.GameEntry.GetComponent<SoundComponent>();
            soundComponent?.StopAllLoadingSounds();
            soundComponent?.StopAllLoadedSounds();

            EntityComponent entityComponent = Shefu.Runtime.GameEntry.GetComponent<EntityComponent>();
            entityComponent?.HideAllLoadedEntities();

            // 还原游戏速度。
            BaseComponent baseComponent = Shefu.Runtime.GameEntry.GetComponent<BaseComponent>();
            if (baseComponent != null)
            {
                baseComponent.GameSpeed = 1f;
            }

            int sceneId = procedureOwner.GetData<VarInt32>("NextSceneId").Value;
            m_ChangeToMenu = sceneId == Shefu.Runtime.GameEntry.GetComponent<ConfigComponent>().GetInt("Scene.Menu");

            IDataTable<DRScene> dtScene = Shefu.Runtime.GameEntry.GetComponent<DataTableComponent>().GetDataTable<DRScene>();
            DRScene drScene = dtScene.GetDataRow(sceneId);
            if (drScene == null)
            {
                Log.Warning("Can not load scene '{0}' from data table.", sceneId.ToString());
                ChangeToNextProcedure(procedureOwner);
                return;
            }

            string scenePath = "res://" + AssetUtility.GetSceneAsset(drScene.AssetName);
            GD.Print(string.Format("[Shefu Demo] ProcedureChangeScene — loading scene '{0}' (id={1})", scenePath, sceneId));
            SceneTree tree = (SceneTree)Engine.GetMainLoop();
            tree.ChangeSceneToFile(scenePath);

            // 播放背景音乐。
            m_BackgroundMusicId = drScene.BackgroundMusicId;
            if (soundComponent != null && m_BackgroundMusicId > 0)
            {
                SoundExtension.PlayMusic(soundComponent, m_BackgroundMusicId);
            }

            // ChangeSceneToFile swaps the scene at the next idle; wait until it is in the
            // tree before entering the next procedure, otherwise the gameplay can not find
            // its scene nodes (e.g. ScrollableBackground) and the player never spawns.
            SceneTreeTimer waitTimer = tree.CreateTimer(0.1f);
            waitTimer.Timeout += () => ChangeToNextProcedure(procedureOwner);
        }

        // 菜单场景加载完成后应进入菜单流程，其余场景进入主流程。
        private void ChangeToNextProcedure(IFsm<IProcedureManager> procedureOwner)
        {
            if (m_ChangeToMenu)
            {
                ChangeState<ProcedureMenu>(procedureOwner);
            }
            else
            {
                ChangeState<ProcedureMain>(procedureOwner);
            }
        }

        protected internal override void OnLeave(IFsm<IProcedureManager> procedureOwner, bool isShutdown)
        {
            base.OnLeave(procedureOwner, isShutdown);
            GD.Print("[Shefu Demo] ProcedureChangeScene.OnLeave");
        }
    }
}
