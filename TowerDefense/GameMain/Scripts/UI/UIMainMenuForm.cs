using Godot;
using Shefu.Localization;
using Flower.Data;

namespace Flower
{
    /// <summary>
    /// 主菜单：对标 Unity「塔防 / 选择关卡 / 设置 / 退出」。
    /// 无大底板；标题浮在场景上，按钮为宽条白卡。
    /// </summary>
    public partial class UIMainMenuForm : UGuiFormEx
    {
        private Button startButton;
        private Button optionsButton;
        private Button quitButton;
        private Label titleLabel;

        private static readonly Color ButtonBg = new Color(0.93f, 0.94f, 0.96f, 0.96f);
        private static readonly Color ButtonHover = new Color(0.82f, 0.86f, 0.90f, 0.98f);
        private static readonly Color TextDark = new Color(0.196f, 0.196f, 0.196f, 1f);
        private static readonly Color TitleBlack = new Color(0f, 0f, 0f, 1f);
        private static readonly Color Accent = new Color(0.31f, 0.639f, 1f, 1f);
        private static readonly Color Danger = new Color(0.85f, 0.22f, 0.16f, 1f);

        public override void OnInit(object userData)
        {
            base.OnInit(userData);
            SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

            // Unity parity: no overlay — the 3D scene shows through clean.
            // (Unity UIMainMenuForm has no full-screen dimming image.)

            // Unity parity: the floating title sits high, horizontally centered.
            titleLabel = GetOrAddLabel(this, "Title", LocalizationExtension.GetString("TOWER DEFENSE"));
            titleLabel.SetAnchorsAndOffsetsPreset(LayoutPreset.TopWide);
            titleLabel.OffsetTop = 200f;
            titleLabel.OffsetBottom = 310f;
            titleLabel.OffsetLeft = 0f;
            titleLabel.OffsetRight = 0f;
            titleLabel.HorizontalAlignment = HorizontalAlignment.Center;
            titleLabel.VerticalAlignment = VerticalAlignment.Center;
            titleLabel.AddThemeFontSizeOverride("font_size", 80);
            titleLabel.AddThemeColorOverride("font_color", TitleBlack);
            titleLabel.MouseFilter = MouseFilterEnum.Ignore;

            VBoxContainer stack = GetOrAddVBox(this, "MenuStack");
            stack.SetAnchorsAndOffsetsPreset(LayoutPreset.Center);
            stack.CustomMinimumSize = new Vector2(668, 0);
            stack.AddThemeConstantOverride("separation", 10);
            stack.GrowHorizontal = GrowDirection.Both;
            stack.GrowVertical = GrowDirection.Both;
            // Content center = 0.5*H + (OffsetTop+OffsetBottom)/2; target y=618/1080.
            stack.OffsetTop = 0f;
            stack.OffsetBottom = 156f;
            stack.MouseFilter = MouseFilterEnum.Ignore;

            startButton = CreateMenuButton(stack, "StartButton",
                LocalizationExtension.GetString("LEVEL SELECT"), "icon_arrow_white", Accent);
            optionsButton = CreateMenuButton(stack, "OptionsButton",
                LocalizationExtension.GetString("OPTIONS"), "icon_gear", Accent);
            quitButton = CreateMenuButton(stack, "QuitButton",
                LocalizationExtension.GetString("QUIT"), "icon_quit", Danger);

            startButton.Pressed += OnStartButtonClick;
            optionsButton.Pressed += OnOptionsButtonClick;
            quitButton.Pressed += OnQuitButtonClick;
        }

        private Button CreateMenuButton(Node parent, string name, string text, string iconName, Color iconTint)
        {
            // Unity parity: notched white bar with centered label and a tinted
            // trailing glyph; an invisible button covers the hit area.
            Control wrap = new Control();
            wrap.Name = name + "Wrap";
            wrap.CustomMinimumSize = new Vector2(668, 136);
            wrap.MouseFilter = MouseFilterEnum.Ignore;
            parent.AddChild(wrap);

            NotchPanel panel = new NotchPanel();
            panel.Name = name + "Panel";
            panel.SetAnchorsPreset(LayoutPreset.FullRect);
            panel.MouseFilter = MouseFilterEnum.Ignore;
            wrap.AddChild(panel);

            HBoxContainer row = new HBoxContainer();
            row.Name = name + "Row";
            row.SetAnchorsPreset(LayoutPreset.FullRect);
            row.OffsetLeft = 40f;
            row.OffsetRight = -32f;
            row.Alignment = BoxContainer.AlignmentMode.Center;
            row.AddThemeConstantOverride("separation", 18);
            row.MouseFilter = MouseFilterEnum.Ignore;
            wrap.AddChild(row);

            Label label = new Label();
            label.Name = name + "Label";
            label.Text = text;
            label.AddThemeFontSizeOverride("font_size", 56);
            label.AddThemeColorOverride("font_color", TextDark);
            label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            label.HorizontalAlignment = HorizontalAlignment.Center;
            label.MouseFilter = MouseFilterEnum.Ignore;
            row.AddChild(label);

            string path = "res://GameMain/Textures/UI/" + iconName + ".png";
            if (ResourceLoader.Exists(path))
            {
                Texture2D tex = GD.Load<Texture2D>(path);
                if (tex != null)
                {
                    TextureRect icon = new TextureRect();
                    icon.Name = name + "Icon";
                    icon.Texture = tex;
                    icon.Modulate = iconTint;
                    icon.CustomMinimumSize = new Vector2(41, 41);
                    icon.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
                    icon.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
                    icon.SizeFlagsVertical = SizeFlags.ShrinkCenter;
                    icon.MouseFilter = MouseFilterEnum.Ignore;
                    row.AddChild(icon);
                }
            }

            Button button = new Button();
            button.Name = name;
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

            return button;
        }

        /// <summary>White bar with the Unity-style top-right notch.</summary>
        private partial class NotchPanel : Control
        {
            private static readonly Color Fill = new Color(0.93f, 0.94f, 0.96f, 0.97f);
            private const float Notch = 26f;

            public override void _Draw()
            {
                Vector2 s = Size;
                if (s.X < 4f || s.Y < 4f)
                {
                    return;
                }

                float n = Mathf.Min(Notch, Mathf.Min(s.X, s.Y) * 0.4f);
                Vector2[] pts =
                {
                    Vector2.Zero,
                    new Vector2(s.X - n, 0f),
                    new Vector2(s.X, n),
                    new Vector2(s.X, s.Y),
                    new Vector2(0f, s.Y),
                };

                DrawColoredPolygon(pts, Fill);
            }
        }

        public override void OnOpen(object userData)
        {
            base.OnOpen(userData);
            Visible = true;
            VBoxContainer stack = FindChild("MenuStack", true, false) as VBoxContainer;
            stack?.SetAnchorsAndOffsetsPreset(LayoutPreset.Center);
            if (stack != null)
            {
                stack.OffsetTop = 0f;
                stack.OffsetBottom = 156f;
            }
            RefreshLocalizedText();
            GameEntry.Sound?.PlayMusic(EnumSound.MenuBGM);
        }

        private void RefreshLocalizedText()
        {
            if (titleLabel != null)
            {
                titleLabel.Text = LocalizationExtension.GetString("TOWER DEFENSE");
            }

            if (startButton != null)
            {
                startButton.Text = LocalizationExtension.GetString("LEVEL SELECT");
            }

            if (optionsButton != null)
            {
                optionsButton.Text = LocalizationExtension.GetString("OPTIONS");
            }

            if (quitButton != null)
            {
                quitButton.Text = LocalizationExtension.GetString("QUIT");
            }
        }

        public override void OnClose(bool isShutdown, object userData)
        {
            if (startButton != null) startButton.Pressed -= OnStartButtonClick;
            if (optionsButton != null) optionsButton.Pressed -= OnOptionsButtonClick;
            if (quitButton != null) quitButton.Pressed -= OnQuitButtonClick;
            Visible = false;
            base.OnClose(isShutdown, userData);
        }

        private void OnStartButtonClick()
        {
            GameEntry.Sound?.PlaySound(EnumSound.ui_sound_forward);
            GameEntry.UI.OpenUIForm(EnumUIForm.UILevelSelectForm);
            Close();
        }

        private void OnOptionsButtonClick()
        {
            GameEntry.Sound?.PlaySound(EnumSound.ui_sound_forward);
            GameEntry.UI.OpenUIForm(EnumUIForm.UIOptionsForm);
        }

        private void OnQuitButtonClick()
        {
            GameEntry.Sound?.PlaySound(EnumSound.ui_sound_back);
            GetTree()?.Quit();
        }
    }
}
