//------------------------------------------------------------
// Game Framework
// Copyright (c) 2013-2021 Jiang Yin. All rights reserved.
// Homepage: https://gameframework.cn/
//------------------------------------------------------------
// Ported to Shefu (StarForce -> Godot/.NET). G4 dialog form logic.
// 3 modes (1/2/3 buttons). Button callbacks invoke the DialogParams delegates.
// Default button labels fall back to Chinese constants when the caller omits them
// (localization hook-up is a later step, R23; kept non-blocking).

using Godot;
using Shefu.Runtime;
using System;

namespace StarForce.UI
{
    /// <summary>
    /// 对话框界面逻辑。
    /// </summary>
    [GlobalClass]
    public partial class DialogFormLogic : UIFormLogic
    {
        private const string DefaultConfirmText = "Confirm";
        private const string DefaultCancelText = "Cancel";
        private const string DefaultOtherText = "Other";

        private Label m_TitleText;
        private Label m_MessageText;
        private Button m_ConfirmButton;
        private Button m_CancelButton;
        private Button m_OtherButton;
        private bool m_Wired = false;

        private int m_DialogMode = 1;
        private bool m_PauseGame = false;
        private object m_UserData = null;
        private Action<object> m_OnClickConfirm = null;
        private Action<object> m_OnClickCancel = null;
        private Action<object> m_OnClickOther = null;

        public int DialogMode
        {
            get { return m_DialogMode; }
        }

        public bool PauseGame
        {
            get { return m_PauseGame; }
        }

        public object UserData
        {
            get { return m_UserData; }
        }

        public override void OnInit(object userData)
        {
            base.OnInit(userData);

            m_TitleText = GetNodeOrNull<Label>("TitleText");
            m_MessageText = GetNodeOrNull<Label>("MessageText");
            m_ConfirmButton = GetNodeOrNull<Button>("ConfirmButton");
            m_CancelButton = GetNodeOrNull<Button>("CancelButton");
            m_OtherButton = GetNodeOrNull<Button>("OtherButton");

            if (!m_Wired)
            {
                m_Wired = true;
                if (m_ConfirmButton != null)
                {
                    m_ConfirmButton.Pressed += OnConfirmButtonClick;
                }

                if (m_CancelButton != null)
                {
                    m_CancelButton.Pressed += OnCancelButtonClick;
                }

                if (m_OtherButton != null)
                {
                    m_OtherButton.Pressed += OnOtherButtonClick;
                }
            }
        }

        public void OnConfirmButtonClick()
        {
            UIExtension.PlayClickSound();
            Close();

            if (m_OnClickConfirm != null)
            {
                m_OnClickConfirm(m_UserData);
            }
        }

        public void OnCancelButtonClick()
        {
            UIExtension.PlayClickSound();
            Close();

            if (m_OnClickCancel != null)
            {
                m_OnClickCancel(m_UserData);
            }
        }

        public void OnOtherButtonClick()
        {
            UIExtension.PlayClickSound();
            Close();

            if (m_OnClickOther != null)
            {
                m_OnClickOther(m_UserData);
            }
        }

        public override void OnOpen(object userData)
        {
            base.OnOpen(userData);

            DialogParams dialogParams = userData as DialogParams;
            if (dialogParams == null)
            {
                Log.Warning("DialogParams is invalid.");
                return;
            }

            m_DialogMode = dialogParams.Mode;
            RefreshDialogMode();

            if (m_TitleText != null)
            {
                m_TitleText.Text = dialogParams.Title ?? string.Empty;
            }

            if (m_MessageText != null)
            {
                m_MessageText.Text = dialogParams.Message ?? string.Empty;
            }

            m_PauseGame = dialogParams.PauseGame;
            m_UserData = dialogParams.UserData;

            RefreshConfirmText(dialogParams.ConfirmText);
            m_OnClickConfirm = dialogParams.OnClickConfirm;

            RefreshCancelText(dialogParams.CancelText);
            m_OnClickCancel = dialogParams.OnClickCancel;

            RefreshOtherText(dialogParams.OtherText);
            m_OnClickOther = dialogParams.OnClickOther;
        }

        public override void OnClose(bool isShutdown, object userData)
        {
            m_DialogMode = 1;
            if (m_TitleText != null)
            {
                m_TitleText.Text = string.Empty;
            }

            if (m_MessageText != null)
            {
                m_MessageText.Text = string.Empty;
            }

            m_PauseGame = false;
            m_UserData = null;

            RefreshConfirmText(string.Empty);
            m_OnClickConfirm = null;

            RefreshCancelText(string.Empty);
            m_OnClickCancel = null;

            RefreshOtherText(string.Empty);
            m_OnClickOther = null;

            base.OnClose(isShutdown, userData);
        }

        private void RefreshDialogMode()
        {
            // Mode 1: confirm only; Mode 2: confirm + cancel; Mode 3: all three.
            if (m_CancelButton != null)
            {
                m_CancelButton.Visible = m_DialogMode >= 2;
            }

            if (m_OtherButton != null)
            {
                m_OtherButton.Visible = m_DialogMode >= 3;
            }
        }

        private void RefreshConfirmText(string confirmText)
        {
            if (string.IsNullOrEmpty(confirmText))
            {
                confirmText = LocalizationText.Get("Dialog.ConfirmButton", DefaultConfirmText);
            }

            if (m_ConfirmButton != null)
            {
                m_ConfirmButton.Text = confirmText;
            }
        }

        private void RefreshCancelText(string cancelText)
        {
            if (string.IsNullOrEmpty(cancelText))
            {
                cancelText = LocalizationText.Get("Dialog.CancelButton", DefaultCancelText);
            }

            if (m_CancelButton != null)
            {
                m_CancelButton.Text = cancelText;
            }
        }

        private void RefreshOtherText(string otherText)
        {
            if (string.IsNullOrEmpty(otherText))
            {
                otherText = LocalizationText.Get("Dialog.OtherButton", DefaultOtherText);
            }

            if (m_OtherButton != null)
            {
                m_OtherButton.Text = otherText;
            }
        }
    }
}
