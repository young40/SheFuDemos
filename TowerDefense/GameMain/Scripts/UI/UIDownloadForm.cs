using Godot;

namespace Flower
{
    /// <summary>
    /// 下载速度界面：热更新链路（Shefu D2）落地前的占位实现。
    /// </summary>
    public partial class UIDownloadForm : UGuiFormEx
    {
        private Label progressLabel;
        private Label speedLabel;

        public override void OnInit(object userData)
        {
            base.OnInit(userData);

            SetAnchorsPreset(LayoutPreset.FullRect);

            VBoxContainer root = GetOrAddVBox(this, "Root");
            root.SetAnchorsPreset(LayoutPreset.Center);
            root.Position = new Vector2(-120, -40);
            root.CustomMinimumSize = new Vector2(240, 0);

            GetOrAddLabel(root, "Title", "Updating Resources");
            progressLabel = GetOrAddLabel(root, "ProgressLabel", "0%");
            speedLabel = GetOrAddLabel(root, "SpeedLabel", "");
        }

        public override void OnOpen(object userData)
        {
            base.OnOpen(userData);
            Visible = true;
            SetProgress(0f, 0f);
        }

        public override void OnClose(bool isShutdown, object userData)
        {
            Visible = false;
            base.OnClose(isShutdown, userData);
        }

        /// <summary>
        /// 由下载/热更新流程调用（当前为 stub）。
        /// </summary>
        public void SetProgress(float progress, float speed)
        {
            if (progressLabel != null)
            {
                progressLabel.Text = string.Format("{0}%", (int)(progress * 100f));
            }

            if (speedLabel != null)
            {
                speedLabel.Text = speed > 0f ? string.Format("{0:F1} KB/s", speed) : "";
            }
        }
    }
}
