//------------------------------------------------------------
// Shefu L3 demo. Port of StarForce's MenuForm logic.
// Opens from ProcedureMenu; exposes Start / Setting / About / Quit entry points.
// Mirrors upstream: Start drives ProcedureMenu.StartGame(), Setting/About open their
// UI forms on top of the menu, and Quit asks for confirmation through DialogForm
// before shutting the game down (ShutdownType.Quit).
//------------------------------------------------------------

using Godot;
using Shefu;
using Shefu.Runtime;
using StarForce.Procedure;
using System;

namespace StarForce.UI
{
    /// <summary>
    /// 主菜单界面逻辑。
    /// </summary>
    [GlobalClass]
    public partial class UIFormMainMenuLogic : UIFormLogic
    {
        private Button m_StartButton;
        private Button m_SettingButton;
        private Button m_AboutButton;
        private Button m_QuitButton;

        private ProcedureMenu m_ProcedureMenu = null;

        public override void OnInit(object userData)
        {
            base.OnInit(userData);

            m_StartButton = GetParent()?.GetNodeOrNull<Button>("StartButton");
            m_SettingButton = GetParent()?.GetNodeOrNull<Button>("SettingButton");
            m_AboutButton = GetParent()?.GetNodeOrNull<Button>("AboutButton");
            m_QuitButton = GetParent()?.GetNodeOrNull<Button>("QuitButton");

            Connect(m_StartButton, OnStart);
            Connect(m_SettingButton, OnSetting);
            Connect(m_AboutButton, OnAbout);
            Connect(m_QuitButton, OnQuit);
        }

        public override void OnOpen(object userData)
        {
            base.OnOpen(userData);

            m_ProcedureMenu = userData as ProcedureMenu;
            if (m_ProcedureMenu == null)
            {
                Log.Warning("ProcedureMenu is invalid when open MenuForm.");
            }

            RefreshLocalization();
            GD.Print(string.Format("[Shefu Demo] UIFormMainMenu.OnOpen (serialId={0})", SerialId));
        }

        public override void OnClose(bool isShutdown, object userData)
        {
            m_ProcedureMenu = null;
            base.OnClose(isShutdown, userData);
        }

        /// <summary>
        /// “开始”按钮：驱动菜单流程进入主战斗场景。
        /// </summary>
        public void OnStart()
        {
            GD.Print("[Shefu Demo] UIFormMainMenuLogic.OnStart");
            UIExtension.PlayClickSound();
            m_ProcedureMenu?.StartGame();
        }

        /// <summary>
        /// “设置”按钮：打开设置界面。
        /// </summary>
        public void OnSetting()
        {
            GD.Print("[Shefu Demo] UIFormMainMenuLogic.OnSetting");
            UIExtension.PlayClickSound();

            UIComponent uiComponent = Shefu.Runtime.GameEntry.GetComponent<UIComponent>();
            uiComponent?.OpenUIForm(UIFormId.SettingForm);
        }

        /// <summary>
        /// “关于”按钮：打开关于界面。
        /// </summary>
        public void OnAbout()
        {
            GD.Print("[Shefu Demo] UIFormMainMenuLogic.OnAbout");
            UIExtension.PlayClickSound();

            UIComponent uiComponent = Shefu.Runtime.GameEntry.GetComponent<UIComponent>();
            uiComponent?.OpenUIForm(UIFormId.AboutForm);
        }

        /// <summary>
        /// “退出”按钮：弹出确认对话框，确认后退出游戏。
        /// </summary>
        public void OnQuit()
        {
            GD.Print("[Shefu Demo] UIFormMainMenuLogic.OnQuit");
            UIExtension.PlayClickSound();

            UIComponent uiComponent = Shefu.Runtime.GameEntry.GetComponent<UIComponent>();
            if (uiComponent == null)
            {
                return;
            }

            uiComponent.OpenDialog(new DialogParams()
            {
                Mode = 2,
                Title = LocalizationText.Get("AskQuitGame.Title", "Quit Game"),
                Message = LocalizationText.Get("AskQuitGame.Message", "Are you sure you want to quit the game?"),
                ConfirmText = LocalizationText.Get("Dialog.ConfirmButton", "Confirm"),
                CancelText = LocalizationText.Get("Dialog.CancelButton", "Cancel"),
                OnClickConfirm = delegate (object userData) { Shefu.Runtime.GameEntry.Shutdown(ShutdownType.Quit); },
            });
        }

        private void RefreshLocalization()
        {
            SetButtonText(m_StartButton, "Menu.StartButton", "START");
            SetButtonText(m_SettingButton, "Menu.SettingButton", "SETTINGS");
            SetButtonText(m_AboutButton, "Menu.AboutButton", "ABOUT");
            SetButtonText(m_QuitButton, "Menu.QuitButton", "Quit");
        }

        private static void SetButtonText(Button button, string key, string fallback)
        {
            if (button != null)
            {
                button.Text = LocalizationText.Get(key, fallback);
            }
        }

        private static void Connect(Button button, Action handler)
        {
            if (button == null)
            {
                return;
            }

            if (!button.IsConnected(Button.SignalName.Pressed, Callable.From(handler)))
            {
                button.Pressed += handler;
            }
        }
    }
}
