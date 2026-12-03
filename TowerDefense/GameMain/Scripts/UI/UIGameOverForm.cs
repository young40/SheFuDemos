using Godot;
using Shefu;
using Flower.Data;

namespace Flower
{
    /// <summary>
    /// 游戏结束结算：对标 Unity UIGameOverForm。
    /// 白色半透遮罩 + 右上切角面板（标题 + 三星）+ 竖排按钮
    /// （NEXT LEVEL 蓝箭头 / MAIN MENU 橙左箭头 / RESTART 橙圆箭头）。
    /// 胜利才显示 NEXT LEVEL（无下一关时置灰）；userData 为 UIGameOverFormOpenParam。
    /// </summary>
    public partial class UIGameOverForm : UGuiFormEx
    {
        private const int MaxStarCount = 3;

        // Unity prefab 颜色（0.196 = #323232；遮罩 alpha 0.366）。
        private static readonly Color VeilWhite = new Color(1f, 1f, 1f, 0.366f);
        private static readonly Color TextDark = new Color(0.196f, 0.196f, 0.196f, 1f);
        private static readonly Color ArrowBlue = new Color(0.306f, 0.635f, 1f, 1f);
        private static readonly Color ArrowOrange = new Color(0.945f, 0.278f, 0f, 1f);
        private static readonly Color HoverBlue = new Color(0.639f, 0.812f, 1f, 1f);
        private static readonly Color HoverOrange = new Color(0.914f, 0.569f, 0.435f, 1f);
        private static readonly Color PressedOrange = new Color(0.922f, 0.275f, 0.02f, 1f);
        private static readonly Color DisabledTint = new Color(0.784f, 0.784f, 0.784f, 0.5f);

        // 1920×1080 基准图实测：面板宽 735、Top 高 295、按钮 735×115、间距 12。
        private const float PanelWidth = 735f;
        private const float TopPanelHeight = 295f;
        private const float ButtonHeight = 115f;
        private const float ButtonGap = 12f;
        private const float StarWidth = 124f;
        private const float StarHeight = 133f;
        private const float IconWidth = 37f;
        private const float IconHeight = 61f;

        private Label titleLabel;
        private HBoxContainer starBox;
        private Control nextLevelWrap;
        private Button nextLevelButton;
        private Button retryButton;
        private Button menuButton;
        private UIGameOverFormOpenParam openParam;
        private static Texture2D starFull;
        private static Texture2D starEmpty;

        public override void OnInit(object userData)
        {
            base.OnInit(userData);

            SetAnchorsPreset(LayoutPreset.FullRect);

            // Unity Background：全屏白色半透遮罩，挡住场景点击。
            ColorRect backdrop = GetOrAdd<ColorRect>(this, "Backdrop");
            backdrop.SetAnchorsPreset(LayoutPreset.FullRect);
            backdrop.Color = VeilWhite;
            backdrop.MouseFilter = MouseFilterEnum.Stop;
            MoveChild(backdrop, 0);

            // Container：内容整体居中（Unity Container 固定居屏幕中心）。
            VBoxContainer stack = GetOrAddVBox(this, "CenterStack");
            stack.SetAnchorsAndOffsetsPreset(LayoutPreset.Center);
            stack.AddThemeConstantOverride("separation", 5);
            stack.GrowHorizontal = GrowDirection.Both;
            stack.GrowVertical = GrowDirection.Both;
            stack.MouseFilter = MouseFilterEnum.Ignore;

            // Top：右上切角面板（贴图自带切角），内含标题与三星。
            NinePatchRect topPanel = new NinePatchRect();
            topPanel.Name = "TopPanel";
            topPanel.Texture = LoadUiTexture("box_white_topright");
            topPanel.PatchMarginRight = 55;
            topPanel.PatchMarginBottom = 55;
            topPanel.CustomMinimumSize = new Vector2(PanelWidth, TopPanelHeight);
            topPanel.MouseFilter = MouseFilterEnum.Ignore;
            stack.AddChild(topPanel);

            titleLabel = GetOrAddLabel(topPanel, "TitleLabel", string.Empty);
            // SetAnchorsAndOffsetsPreset（而非 SetAnchorsPreset）：
            // 后者不动 offsets，anchors 拉伸后 rect 宽度仍为 0，文本会从左缘溢出。
            titleLabel.SetAnchorsAndOffsetsPreset(LayoutPreset.TopWide);
            titleLabel.OffsetTop = 18f;
            titleLabel.OffsetBottom = 130f;
            titleLabel.HorizontalAlignment = HorizontalAlignment.Center;
            titleLabel.VerticalAlignment = VerticalAlignment.Center;
            titleLabel.AddThemeFontSizeOverride("font_size", 60);
            titleLabel.AddThemeColorOverride("font_color", TextDark);
            titleLabel.MouseFilter = MouseFilterEnum.Ignore;

            starBox = GetOrAddHBox(topPanel, "StarBox");
            starBox.SetAnchorsAndOffsetsPreset(LayoutPreset.TopWide);
            starBox.OffsetTop = 141f;
            starBox.OffsetBottom = 274f;
            starBox.Alignment = BoxContainer.AlignmentMode.Center;
            starBox.AddThemeConstantOverride("separation", 0);
            starBox.MouseFilter = MouseFilterEnum.Ignore;

            VBoxContainer buttons = GetOrAddVBox(stack, "Buttons");
            buttons.AddThemeConstantOverride("separation", (int)ButtonGap);
            buttons.MouseFilter = MouseFilterEnum.Ignore;

            // Unity：仅胜利显示 NEXT LEVEL，悬停蓝；MAIN MENU / RESTART 悬停橙。
            nextLevelButton = CreatePanelButton(buttons, "NextLevel",
                LocalizationExtension.GetString("NEXT LEVEL"),
                "icon_arrow_white", ArrowBlue, false, 27f, HoverBlue, ArrowBlue,
                OnNextLevelButtonClick);
            nextLevelWrap = nextLevelButton?.GetParent() as Control;

            menuButton = CreatePanelButton(buttons, "MainMenu",
                LocalizationExtension.GetString("MAIN MENU"),
                "icon_arrow_white", ArrowOrange, true, 27f, HoverOrange, PressedOrange,
                OnMenuButtonClick);

            retryButton = CreatePanelButton(buttons, "Restart",
                LocalizationExtension.GetString("RESTART"),
                "icon_restart", Colors.White, false, -37f, HoverOrange, PressedOrange,
                OnRetryButtonClick);

            ApplyRobotoFont(this);
        }

        /// <summary>
        /// Unity 风白条按钮：box_white_whole 底 + 左对齐深灰文字 + 指定位置图标 +
        /// 覆盖整个条形的透明按钮（hover/pressed 染色）。
        /// iconOffsetX 为图标中心相对按钮中心的横向偏移（基准图实测）。
        /// </summary>
        private Button CreatePanelButton(Node parent, string name, string text,
            string iconName, Color iconTint, bool flipIcon, float iconOffsetX,
            Color hoverTint, Color pressedTint, System.Action onClick)
        {
            Control wrap = new Control();
            wrap.Name = name + "Wrap";
            wrap.CustomMinimumSize = new Vector2(PanelWidth, ButtonHeight);
            wrap.MouseFilter = MouseFilterEnum.Ignore;
            parent.AddChild(wrap);

            TextureRect bg = new TextureRect();
            bg.Name = name + "Bg";
            bg.Texture = LoadUiTexture("box_white_whole");
            bg.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
            bg.StretchMode = TextureRect.StretchModeEnum.Scale;
            bg.SetAnchorsPreset(LayoutPreset.FullRect);
            bg.MouseFilter = MouseFilterEnum.Ignore;
            wrap.AddChild(bg);

            Label label = new Label();
            label.Name = name + "Label";
            label.Text = text;
            label.SetAnchorsPreset(LayoutPreset.FullRect);
            label.OffsetLeft = 84f;
            label.OffsetRight = -84f;
            label.HorizontalAlignment = HorizontalAlignment.Left;
            label.VerticalAlignment = VerticalAlignment.Center;
            label.AddThemeFontSizeOverride("font_size", 48);
            label.AddThemeColorOverride("font_color", TextDark);
            label.MouseFilter = MouseFilterEnum.Ignore;
            wrap.AddChild(label);

            Texture2D iconTexture = LoadUiTexture(iconName);
            if (iconTexture != null)
            {
                TextureRect icon = new TextureRect();
                icon.Name = name + "Icon";
                icon.Texture = iconTexture;
                icon.Modulate = iconTint;
                icon.FlipH = flipIcon;
                icon.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
                icon.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
                icon.AnchorLeft = 0.5f;
                icon.AnchorTop = 0.5f;
                icon.AnchorRight = 0.5f;
                icon.AnchorBottom = 0.5f;
                icon.OffsetLeft = iconOffsetX - IconWidth / 2f;
                icon.OffsetRight = iconOffsetX + IconWidth / 2f;
                icon.OffsetTop = -IconHeight / 2f;
                icon.OffsetBottom = IconHeight / 2f;
                icon.MouseFilter = MouseFilterEnum.Ignore;
                wrap.AddChild(icon);
            }

            Button button = new Button();
            button.Name = name + "Button";
            button.Text = string.Empty;
            button.Flat = true;
            button.MouseFilter = MouseFilterEnum.Stop;
            StyleBoxFlat empty = new StyleBoxFlat();
            empty.BgColor = new Color(0, 0, 0, 0);
            button.AddThemeStyleboxOverride("normal", empty);
            button.AddThemeStyleboxOverride("hover", empty);
            button.AddThemeStyleboxOverride("pressed", empty);
            button.AddThemeStyleboxOverride("focus", empty);
            button.SetAnchorsPreset(LayoutPreset.FullRect);
            wrap.AddChild(button);

            button.MouseEntered += () => OnRowTint(bg, hoverTint);
            button.MouseExited += () => OnRowTint(bg, Colors.White);
            button.ButtonDown += () => OnRowTint(bg, pressedTint);
            button.ButtonUp += () => OnRowTint(bg, hoverTint);
            button.Pressed += onClick;

            return button;
        }

        private static void OnRowTint(TextureRect bg, Color tint)
        {
            if (bg != null)
            {
                bg.Modulate = tint;
            }
        }

        private static Texture2D LoadUiTexture(string name)
        {
            string path = "res://GameMain/Textures/UI/" + name + ".png";
            return ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
        }

        private static void EnsureStarTextures()
        {
            if (starFull == null)
            {
                string p = "res://GameMain/Textures/UI/star_big.png";
                if (ResourceLoader.Exists(p))
                {
                    starFull = GD.Load<Texture2D>(p);
                }
            }

            if (starEmpty == null)
            {
                string p = "res://GameMain/Textures/UI/star_big_grey.png";
                if (ResourceLoader.Exists(p))
                {
                    starEmpty = GD.Load<Texture2D>(p);
                }
            }
        }

        private void RefreshStars(int count)
        {
            if (starBox == null)
            {
                return;
            }

            EnsureStarTextures();
            foreach (Node child in starBox.GetChildren())
            {
                if (child.Name.ToString().StartsWith("Star"))
                {
                    child.QueueFree();
                }
            }

            for (int i = 0; i < MaxStarCount; i++)
            {
                Texture2D tex = i < count ? starFull : starEmpty;
                if (tex == null)
                {
                    Label fallback = new Label();
                    fallback.Name = "Star" + i;
                    fallback.Text = i < count ? "★" : "☆";
                    starBox.AddChild(fallback);
                    continue;
                }

                TextureRect rect = new TextureRect();
                rect.Name = "Star" + i;
                rect.CustomMinimumSize = new Vector2(StarWidth, StarHeight);
                rect.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
                rect.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
                rect.MouseFilter = MouseFilterEnum.Ignore;
                rect.Texture = tex;
                starBox.AddChild(rect);
            }
        }

        public override void OnOpen(object userData)
        {
            base.OnOpen(userData);
            Visible = true;

            openParam = userData as UIGameOverFormOpenParam;
            if (openParam == null)
            {
                Log.Warning("UIGameOverForm: missing UIGameOverFormOpenParam");
            }

            RefreshView();
        }

        public override void OnClose(bool isShutdown, object userData)
        {
            if (openParam != null)
            {
                ReferencePool.Release(openParam);
                openParam = null;
            }

            Visible = false;
            base.OnClose(isShutdown, userData);
        }

        private void RefreshView()
        {
            bool win = openParam != null && openParam.EnumGameOverType == EnumGameOverType.Win;
            int starCount = openParam?.StarCount ?? 0;

            if (titleLabel != null)
            {
                string levelName = openParam?.LevelData?.NameId ?? "Level";
                titleLabel.Text = win
                    ? string.Format(LocalizationExtension.GetString("Level Complete"), levelName)
                    : string.Format(LocalizationExtension.GetString("Level Failed"), levelName);
            }

            RefreshStars(win ? Mathf.Clamp(starCount, 0, MaxStarCount) : 0);
            RefreshNextLevel(win);

            GameEntry.Sound?.PlaySound(win ? EnumSound.TDVictory : EnumSound.TDDefeat);
        }

        /// <summary>
        /// Unity parity：NEXT LEVEL 仅胜利显示；没有下一关时置灰不可点。
        /// </summary>
        private void RefreshNextLevel(bool win)
        {
            if (nextLevelWrap == null)
            {
                return;
            }

            nextLevelWrap.Visible = win;
            if (!win || nextLevelButton == null)
            {
                return;
            }

            DataLevel dataLevel = GameEntry.Data.GetData<DataLevel>();
            bool hasNext = GetNextLevel(dataLevel) != null;
            nextLevelButton.Disabled = !hasNext;
            if (nextLevelWrap.GetChild(0) is TextureRect bg)
            {
                bg.Modulate = hasNext ? Colors.White : DisabledTint;
            }
        }

        private static LevelData GetNextLevel(DataLevel dataLevel)
        {
            LevelData current = dataLevel?.CurrentLevel;
            if (dataLevel == null || current == null)
            {
                return null;
            }

            LevelData[] levels = dataLevel.GetAllLevelData();
            int index = System.Array.IndexOf(levels, current);
            if (index < 0 || index + 1 >= levels.Length)
            {
                return null;
            }

            return levels[index + 1];
        }

        private void OnNextLevelButtonClick()
        {
            if (nextLevelButton != null && nextLevelButton.Disabled)
            {
                return;
            }

            GameEntry.Sound?.PlaySound(EnumSound.ui_sound_forward);

            DataLevel dataLevel = GameEntry.Data.GetData<DataLevel>();
            LevelData next = GetNextLevel(dataLevel);
            if (next != null)
            {
                GameEntry.Event.FireNow(this, LoadLevelEventArgs.Create(next));
            }

            Close();
        }

        private void OnRetryButtonClick()
        {
            GameEntry.Sound?.PlaySound(EnumSound.ui_sound_forward);

            DataLevel dataLevel = GameEntry.Data.GetData<DataLevel>();
            LevelData levelData = openParam?.LevelData ?? dataLevel?.CurrentLevel;
            if (levelData != null)
            {
                if (dataLevel != null)
                {
                    dataLevel.LevelState = EnumLevelState.Prepare;
                }

                GameEntry.Event.FireNow(this, ReloadLevelEventArgs.Create(levelData));
            }

            Close();
        }

        private void OnMenuButtonClick()
        {
            GameEntry.Sound?.PlaySound(EnumSound.ui_sound_back);

            DataLevel dataLevel = GameEntry.Data.GetData<DataLevel>();
            if (dataLevel != null)
            {
                dataLevel.LevelState = EnumLevelState.None;
            }

            GameEntry.Event.FireNow(this, ChangeSceneEventArgs.Create(GetMenuSceneId()));
            Close();
        }
    }
}
