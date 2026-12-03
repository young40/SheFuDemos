using Godot;
using Shefu;
using Shefu.Event;
using Flower.Data;

namespace Flower
{
    /// <summary>
    /// UI 遮罩：建造预览时全屏拦截点击；点击取消建造。
    /// </summary>
    public partial class UIMask : UGuiFormEx
    {
        private Button maskButton;

        public override void OnInit(object userData)
        {
            base.OnInit(userData);

            SetAnchorsPreset(LayoutPreset.FullRect);

            maskButton = GetOrAddButton(this, "MaskButton", "");
            maskButton.SetAnchorsPreset(LayoutPreset.FullRect);
            maskButton.Text = "";
            maskButton.Flat = true;
            maskButton.Pressed += OnMaskClick;
        }

        public override void OnOpen(object userData)
        {
            base.OnOpen(userData);
            Visible = true;
        }

        public override void OnClose(bool isShutdown, object userData)
        {
            Visible = false;
            base.OnClose(isShutdown, userData);
        }

        private void OnMaskClick()
        {
            GameEntry.Sound?.PlaySound(EnumSound.ui_sound_back);
            // LevelControl 订阅后隐藏预览实体并关闭本遮罩。
            GameEntry.Event.FireNow(this, HidePreviewTowerEventArgs.Create(null));
            Close();
        }
    }
}
