using Godot;
using Shefu;

namespace Flower
{
    /// <summary>
    /// 资源更新界面：热更链路失败提示与重试入口。
    /// Retry/Continue 均发出 HotUpdateRetryEventArgs，由当前失败步骤的流程重新发起；
    /// 界面本身不做任何流程决策。
    /// </summary>
    public partial class UIUpdateResourceForm : UGuiFormEx
    {
        private Label messageLabel;
        private Button retryButton;
        private Button continueButton;

        public override void OnInit(object userData)
        {
            base.OnInit(userData);

            SetAnchorsPreset(LayoutPreset.FullRect);

            VBoxContainer root = GetOrAddVBox(this, "Root");
            root.SetAnchorsPreset(LayoutPreset.Center);
            root.Position = new Vector2(-140, -70);
            root.CustomMinimumSize = new Vector2(280, 0);
            root.AddThemeConstantOverride("separation", 12);

            GetOrAddLabel(root, "Title", "Resource Update");
            messageLabel = GetOrAddLabel(root, "MessageLabel", "Checking update...");
            messageLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;

            HBoxContainer buttons = GetOrAddHBox(root, "Buttons");
            retryButton = GetOrAddButton(buttons, "RetryButton", "Retry");
            continueButton = GetOrAddButton(buttons, "ContinueButton", "Continue");

            retryButton.Pressed += OnRetryButtonClick;
            continueButton.Pressed += OnRetryButtonClick;
        }

        public override void OnOpen(object userData)
        {
            base.OnOpen(userData);
            Visible = true;

            if (userData is string message && messageLabel != null)
            {
                messageLabel.Text = message;
            }
        }

        public override void OnClose(bool isShutdown, object userData)
        {
            Visible = false;
            base.OnClose(isShutdown, userData);
        }

        /// <summary>
        /// 更新提示文案（界面已打开时复用实例）。
        /// </summary>
        public void SetMessage(string message)
        {
            if (messageLabel != null && !string.IsNullOrEmpty(message))
            {
                messageLabel.Text = message;
            }
        }

        private void OnRetryButtonClick()
        {
            GameEntry.Event.Fire(this, HotUpdateRetryEventArgs.Create());
        }
    }
}
