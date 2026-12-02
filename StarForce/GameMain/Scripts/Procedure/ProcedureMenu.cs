//------------------------------------------------------------
// Shefu L3 demo. StarForce procedure chain: Launch -> Splash -> Menu ->
// ChangeScene -> Main. The Menu opens the menu UI form and waits for the player to
// press "start" (wired to a UI button event in StarForce). Without the menu form
// asset (lands with T31) this is timer-driven: it sets up the UI group via the L2
// UIComponent when present, then hands off to ChangeScene.
//------------------------------------------------------------

using System.Linq;
using Godot;
using Shefu;
using Shefu.Fsm;
using Shefu.Procedure;
using Shefu.Runtime;

namespace StarForce.Procedure
{
    /// <summary>
    /// 菜单流程：打开菜单界面，等待开始后被驱动到改变场景流程。
    /// </summary>
    public class ProcedureMenu : ProcedureBase
    {
        private bool m_StartGame = false;
        private int m_MenuFormSerialId = 0;

        protected internal override void OnEnter(IFsm<IProcedureManager> procedureOwner)
        {
            base.OnEnter(procedureOwner);
            m_StartGame = false;
            m_MenuFormSerialId = 0;
            int nextSceneId = Shefu.Runtime.GameEntry.GetComponent<ConfigComponent>().GetInt("Scene.Menu");
            GD.Print(string.Format("[Shefu Demo] ProcedureMenu.OnEnter — NextSceneId from config (Scene.Menu) = {0}", nextSceneId));

            // StarForce 在此打开 Menu UI 表单（UI_Menu），并在“开始”按钮回调里切到 ChangeScene。
            // 真实表单资源在 T31 落地；这里若 L2 UIComponent 已挂载则先建好 UI 组，表单打开留待资源就绪。
            UIComponent uiComponent = Shefu.Runtime.GameEntry.GetComponent<UIComponent>();
            if (uiComponent != null)
            {
                if (!uiComponent.HasUIGroup("Default"))
                {
                    uiComponent.AddUIGroup("Default", 0);
                }

                // 与上游一致：按界面编号打开 MenuForm，并把本流程作为 userData 交给表单。
                int? serialId = uiComponent.OpenUIForm(UIFormId.MenuForm, this);
                m_MenuFormSerialId = serialId ?? 0;
                GD.Print(string.Format("[Shefu Demo] ProcedureMenu.OnEnter — opened MenuForm UI form, serialId={0}", m_MenuFormSerialId));
            }
        }

        protected internal override void OnUpdate(IFsm<IProcedureManager> procedureOwner, float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(procedureOwner, elapseSeconds, realElapseSeconds);

            // Debug-only: --autostart skips the menu so screenshots can reach
            // the battle scene without a click.
            if (!m_StartGame && OS.GetCmdlineUserArgs().Contains("--autostart"))
            {
                m_StartGame = true;
            }

            if (!m_StartGame)
            {
                return;
            }

            // 玩家按下“开始”：进入主战斗场景（Scene.Main）。
            ConfigComponent configComponent = Shefu.Runtime.GameEntry.GetComponent<ConfigComponent>();
            int mainSceneId = configComponent != null ? configComponent.GetInt("Scene.Main") : 2;
            procedureOwner.SetData("NextSceneId", new VarInt32() { Value = mainSceneId });
            SoundComponent soundComponent = Shefu.Runtime.GameEntry.GetComponent<SoundComponent>();
            if (soundComponent != null)
            {
                SoundExtension.PlayUISound(soundComponent, 1);
            }

            ChangeState<ProcedureChangeScene>(procedureOwner);
        }

        /// <summary>
        /// 菜单界面的“开始”按钮回调：从菜单流程外部驱动进入战斗场景。
        /// </summary>
        public void StartGame()
        {
            m_StartGame = true;
        }

        protected internal override void OnLeave(IFsm<IProcedureManager> procedureOwner, bool isShutdown)
        {
            base.OnLeave(procedureOwner, isShutdown);

            UIComponent uiComponent = Shefu.Runtime.GameEntry.GetComponent<UIComponent>();
            if (uiComponent != null && m_MenuFormSerialId != 0 && uiComponent.HasUIForm(m_MenuFormSerialId))
            {
                uiComponent.CloseUIForm(m_MenuFormSerialId);
            }

            m_MenuFormSerialId = 0;
            GD.Print("[Shefu Demo] ProcedureMenu.OnLeave");
        }
    }
}
