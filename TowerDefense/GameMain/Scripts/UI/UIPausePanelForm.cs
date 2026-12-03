using Godot;
using Shefu;
using Flower.Data;

namespace Flower
{
    /// <summary>
    /// 暂停面板：对标 Unity UIPausePanelForm。
    /// 半透灰遮罩（Blocker #6262625D）+ 右上切角面板（关卡名/描述 + 右上 ✕ 关闭）
    /// + 主菜单（橙左箭头）/ 重新开始（白圆箭头）白条按钮。
    /// userData 无需参数；打开即暂停关卡状态。
    /// </summary>
    public partial class UIPausePanelForm : UGuiFormEx
    {
        // Unity prefab × 1.695（1920×1080 基准）。
        private const float PanelWidth = 578f;          // 341
        private const float TopHeight = 299f;           // 176.5
        private const float MenuButtonHeight = 147f;    // 86.7
        private const float RestartButtonHeight = 144f; // 85
        private const float ButtonFontSize = 48f;       // 30（结算面板同款校准）
        private const float ButtonTextLeft = 60f;       // 35

        private Label titleLabel;
        private Label descriptionLabel;

        public override void OnInit(object userData)
        {
            base.OnInit(userData);

            SetAnchorsPreset(LayoutPreset.FullRect);

            // Unity Blocker：全屏半透灰，阻挡场景点击（不关闭面板）。
            ColorRect blocker = GetOrAdd<ColorRect>(this, "Blocker");
            blocker.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            blocker.Color = UnityUiKit.BlockerGrey;
            blocker.MouseFilter = MouseFilterEnum.Stop;
            MoveChild(blocker, 0);

            VBoxContainer stack = GetOrAddVBox(this, "CenterStack");
            stack.SetAnchorsAndOffsetsPreset(LayoutPreset.Center);
            stack.AddThemeConstantOverride("separation", 6);
            stack.GrowHorizontal = GrowDirection.Both;
            stack.GrowVertical = GrowDirection.Both;
            stack.MouseFilter = MouseFilterEnum.Ignore;

            // Top：右上切角面板，关卡名 + 描述 + 右上 ✕ 关闭。
            NinePatchRect topPanel = UnityUiKit.CreateNotchedPanel(stack, "TopPanel",
                new Vector2(PanelWidth, TopHeight));
            topPanel.MouseFilter = MouseFilterEnum.Ignore;

            titleLabel = GetOrAddLabel(topPanel, "TitleLabel", string.Empty);
            titleLabel.SetAnchorsAndOffsetsPreset(LayoutPreset.TopWide);
            titleLabel.OffsetLeft = 59f;
            titleLabel.OffsetRight = -59f;
            titleLabel.OffsetTop = 44f;
            titleLabel.OffsetBottom = 95f;
            titleLabel.HorizontalAlignment = HorizontalAlignment.Left;
            titleLabel.VerticalAlignment = VerticalAlignment.Center;
            titleLabel.AddThemeFontSizeOverride("font_size", 36);
            titleLabel.AddThemeColorOverride("font_color", UnityUiKit.TextDark);
            titleLabel.MouseFilter = MouseFilterEnum.Ignore;

            descriptionLabel = GetOrAddLabel(topPanel, "DescriptionLabel", string.Empty);
            descriptionLabel.SetAnchorsAndOffsetsPreset(LayoutPreset.TopWide);
            descriptionLabel.OffsetLeft = 59f;
            descriptionLabel.OffsetRight = -120f;
            descriptionLabel.OffsetTop = 120f;
            descriptionLabel.OffsetBottom = 258f;
            descriptionLabel.HorizontalAlignment = HorizontalAlignment.Left;
            descriptionLabel.VerticalAlignment = VerticalAlignment.Top;
            descriptionLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            descriptionLabel.AddThemeFontSizeOverride("font_size", 34);
            descriptionLabel.AddThemeColorOverride("font_color", UnityUiKit.TextDark);
            descriptionLabel.MouseFilter = MouseFilterEnum.Ignore;

            // ✕ 关闭：右上角透明热区 + 白色图标（恢复游戏并关闭）。
            Button closeButton = new Button();
            closeButton.Name = "CloseButton";
            closeButton.Text = string.Empty;
            closeButton.Flat = true;
            closeButton.MouseFilter = MouseFilterEnum.Stop;
            StyleBoxFlat empty = new StyleBoxFlat();
            empty.BgColor = new Color(0, 0, 0, 0);
            closeButton.AddThemeStyleboxOverride("normal", empty);
            closeButton.AddThemeStyleboxOverride("hover", empty);
            closeButton.AddThemeStyleboxOverride("pressed", empty);
            closeButton.AddThemeStyleboxOverride("focus", empty);
            closeButton.AnchorLeft = 1f;
            closeButton.AnchorTop = 0f;
            closeButton.AnchorRight = 1f;
            closeButton.AnchorBottom = 0f;
            closeButton.OffsetLeft = -131f;
            closeButton.OffsetRight = -29f;
            closeButton.OffsetTop = 26f;
            closeButton.OffsetBottom = 127f;
            topPanel.AddChild(closeButton);

            TextureRect closeIcon = new TextureRect();
            closeIcon.Name = "CloseIcon";
            closeIcon.Texture = UnityUiKit.LoadUiTexture("icon_close");
            closeIcon.Modulate = Colors.White;
            closeIcon.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
            closeIcon.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
            closeIcon.AnchorLeft = 0.5f;
            closeIcon.AnchorTop = 0.5f;
            closeIcon.AnchorRight = 0.5f;
            closeIcon.AnchorBottom = 0.5f;
            closeIcon.OffsetLeft = -20f;
            closeIcon.OffsetRight = 20f;
            closeIcon.OffsetTop = -18f;
            closeIcon.OffsetBottom = 18f;
            closeIcon.MouseFilter = MouseFilterEnum.Ignore;
            closeButton.AddChild(closeIcon);
            closeButton.Pressed += OnCloseButtonClick;

            VBoxContainer buttons = GetOrAddVBox(stack, "Buttons");
            buttons.AddThemeConstantOverride("separation", 9);
            buttons.MouseFilter = MouseFilterEnum.Ignore;

            UnityUiKit.CreatePanelButton(buttons, "MainMenu",
                LocalizationExtension.GetString("MAIN MENU"),
                PanelWidth, MenuButtonHeight, ButtonFontSize, ButtonTextLeft,
                "icon_arrow_white", UnityUiKit.ArrowOrange, true, 97f, new Vector2(34, 55),
                UnityUiKit.HoverOrange, UnityUiKit.PressedOrange, OnQuitButtonClick);

            UnityUiKit.CreatePanelButton(buttons, "Restart",
                LocalizationExtension.GetString("RESTART"),
                PanelWidth, RestartButtonHeight, ButtonFontSize, ButtonTextLeft,
                "icon_restart", Colors.White, false, 97f, new Vector2(38, 59),
                UnityUiKit.HoverOrange, UnityUiKit.PressedOrange, OnRestartButtonClick);

            ApplyRobotoFont(this);
        }

        public override void OnOpen(object userData)
        {
            base.OnOpen(userData);
            Visible = true;

            DataLevel dataLevel = GameEntry.Data.GetData<DataLevel>();
            LevelData levelData = dataLevel?.CurrentLevel;
            if (titleLabel != null)
            {
                titleLabel.Text = levelData == null
                    ? string.Empty
                    : LocalizationExtension.GetString(levelData.NameId);
            }

            if (descriptionLabel != null)
            {
                descriptionLabel.Text = levelData == null
                    ? string.Empty
                    : LocalizationExtension.GetString(levelData.DescriptionId);
            }

            EnterPauseState();
        }

        public override void OnClose(bool isShutdown, object userData)
        {
            Visible = false;
            base.OnClose(isShutdown, userData);
        }

        private void EnterPauseState()
        {
            DataLevel dataLevel = GameEntry.Data.GetData<DataLevel>();
            if (dataLevel == null || dataLevel.CurrentLevel == null)
            {
                return;
            }

            if (dataLevel.LevelState == EnumLevelState.Pause)
            {
                return;
            }

            EnumLevelState lastState = dataLevel.LevelState;
            dataLevel.LevelState = EnumLevelState.Pause;
            GameEntry.Event.FireNow(this, LevelStateChangeEventArgs.Create(
                dataLevel.CurrentLevel, lastState, EnumLevelState.Pause));
        }

        /// <summary>恢复游戏状态并关闭面板（✕ 按钮 / Resume 语义）。</summary>
        private void ResumeAndClose()
        {
            GameEntry.Sound?.PlaySound(EnumSound.ui_sound_back);

            DataLevel dataLevel = GameEntry.Data.GetData<DataLevel>();
            if (dataLevel != null && dataLevel.CurrentLevel != null && dataLevel.LevelState == EnumLevelState.Pause)
            {
                dataLevel.LevelState = EnumLevelState.Normal;
                GameEntry.Event.FireNow(this, LevelStateChangeEventArgs.Create(
                    dataLevel.CurrentLevel, EnumLevelState.Pause, EnumLevelState.Normal));
            }

            Close();
        }

        private void OnCloseButtonClick()
        {
            ResumeAndClose();
        }

        private void OnRestartButtonClick()
        {
            GameEntry.Sound?.PlaySound(EnumSound.ui_sound_forward);

            DataLevel dataLevel = GameEntry.Data.GetData<DataLevel>();
            LevelData levelData = dataLevel?.CurrentLevel;
            if (levelData != null)
            {
                // 先恢复正常态，避免 Reload 后仍卡在 Pause。
                if (dataLevel.LevelState == EnumLevelState.Pause)
                {
                    dataLevel.LevelState = EnumLevelState.Normal;
                    GameEntry.Event.FireNow(this, LevelStateChangeEventArgs.Create(
                        levelData, EnumLevelState.Pause, EnumLevelState.Normal));
                }

                GameEntry.Event.FireNow(this, ReloadLevelEventArgs.Create(levelData));
            }

            Close();
        }

        private void OnQuitButtonClick()
        {
            GameEntry.Sound?.PlaySound(EnumSound.ui_sound_forward);

            DataLevel dataLevel = GameEntry.Data.GetData<DataLevel>();
            if (dataLevel != null && dataLevel.LevelState == EnumLevelState.Pause && dataLevel.CurrentLevel != null)
            {
                dataLevel.LevelState = EnumLevelState.None;
                GameEntry.Event.FireNow(this, LevelStateChangeEventArgs.Create(
                    dataLevel.CurrentLevel, EnumLevelState.Pause, EnumLevelState.None));
            }

            GameEntry.Event.FireNow(this, ChangeSceneEventArgs.Create(GetMenuSceneId()));
            Close();
        }
    }
}
