using Godot;

namespace Flower
{
    /// <summary>
    /// Unity 风格 UI 共用组件：切角面板 / 白条按钮 / 遮罩 / 常用色。
    /// 尺寸与颜色取自 Unity prefab × 1.695（1920×1080 基准）或基准图实测，
    /// 供各表单画面对标复用（结算面板批次已验收的实现保持独立，见 UIGameOverForm）。
    /// </summary>
    public static class UnityUiKit
    {
        // Unity prefab 标准色。
        public static readonly Color TextDark = new Color(0.196f, 0.196f, 0.196f, 1f);      // #323232
        public static readonly Color HoverOrange = new Color(0.914f, 0.569f, 0.435f, 1f);   // #E9916F
        public static readonly Color PressedOrange = new Color(0.922f, 0.275f, 0.02f, 1f);  // #EB4605
        public static readonly Color ArrowBlue = new Color(0.306f, 0.635f, 1f, 1f);         // #4EA2FF
        public static readonly Color ArrowOrange = new Color(0.945f, 0.278f, 0f, 1f);       // #F14700
        public static readonly Color SliderTrack = new Color(0.729f, 0.729f, 0.729f, 1f);   // #BABABA
        public static readonly Color SliderFill = new Color(0.259f, 0.737f, 0.969f, 1f);    // #42BCF7
        public static readonly Color BlockerGrey = new Color(0.384f, 0.384f, 0.384f, 0.365f); // #6262625D

        public const float PatchMargin = 55f;

        public static Texture2D LoadUiTexture(string name)
        {
            string path = "res://GameMain/Textures/UI/" + name + ".png";
            return ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
        }

        /// <summary>
        /// 右上（或左上）切角白面板，贴图 box_white_topright / box_white_topleft。
        /// </summary>
        public static NinePatchRect CreateNotchedPanel(Node parent, string name, Vector2 size, bool topLeftNotch = false)
        {
            NinePatchRect panel = new NinePatchRect();
            panel.Name = name;
            panel.Texture = LoadUiTexture(topLeftNotch ? "box_white_topleft" : "box_white_topright");
            panel.PatchMarginRight = topLeftNotch ? 0 : (int)PatchMargin;
            panel.PatchMarginLeft = topLeftNotch ? (int)PatchMargin : 0;
            panel.PatchMarginBottom = (int)PatchMargin;
            panel.CustomMinimumSize = size;
            panel.MouseFilter = Control.MouseFilterEnum.Ignore;
            parent.AddChild(panel);
            return panel;
        }

        /// <summary>
        /// Unity 风白条按钮：box_white_whole 底 + 深灰文字（左对齐或居中）+ 图标 + 透明按钮层。
        /// iconOffsetX 为图标中心相对按钮中心的横向偏移；hover/pressed 用 Modulate 染色。
        /// </summary>
        public static Button CreatePanelButton(Node parent, string name, string text,
            float width, float height, float fontSize, float textLeft,
            string iconName, Color iconTint, bool flipIcon, float iconOffsetX, Vector2 iconSize,
            Color hoverTint, Color pressedTint, System.Action onClick, bool textCentered = false)
        {
            Control wrap = new Control();
            wrap.Name = name + "Wrap";
            wrap.CustomMinimumSize = new Vector2(width, height);
            wrap.MouseFilter = Control.MouseFilterEnum.Ignore;
            parent.AddChild(wrap);

            TextureRect bg = new TextureRect();
            bg.Name = name + "Bg";
            bg.Texture = LoadUiTexture("box_white_whole");
            bg.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
            bg.StretchMode = TextureRect.StretchModeEnum.Scale;
            bg.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            bg.MouseFilter = Control.MouseFilterEnum.Ignore;
            wrap.AddChild(bg);

            Label label = new Label();
            label.Name = name + "Label";
            label.Text = text;
            label.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            if (textCentered)
            {
                label.HorizontalAlignment = HorizontalAlignment.Center;
            }
            else
            {
                label.OffsetLeft = textLeft;
                label.OffsetRight = -textLeft;
                label.HorizontalAlignment = HorizontalAlignment.Left;
            }

            label.VerticalAlignment = VerticalAlignment.Center;
            label.AddThemeFontSizeOverride("font_size", (int)fontSize);
            label.AddThemeColorOverride("font_color", TextDark);
            label.MouseFilter = Control.MouseFilterEnum.Ignore;
            wrap.AddChild(label);

            if (!string.IsNullOrEmpty(iconName))
            {
                TextureRect icon = new TextureRect();
                icon.Name = name + "Icon";
                icon.Texture = LoadUiTexture(iconName);
                icon.Modulate = iconTint;
                icon.FlipH = flipIcon;
                icon.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
                icon.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
                icon.AnchorLeft = 0.5f;
                icon.AnchorTop = 0.5f;
                icon.AnchorRight = 0.5f;
                icon.AnchorBottom = 0.5f;
                icon.OffsetLeft = iconOffsetX - iconSize.X / 2f;
                icon.OffsetRight = iconOffsetX + iconSize.X / 2f;
                icon.OffsetTop = -iconSize.Y / 2f;
                icon.OffsetBottom = iconSize.Y / 2f;
                icon.MouseFilter = Control.MouseFilterEnum.Ignore;
                wrap.AddChild(icon);
            }

            Button button = new Button();
            button.Name = name + "Button";
            button.Text = string.Empty;
            button.Flat = true;
            button.MouseFilter = Control.MouseFilterEnum.Stop;
            StyleBoxFlat empty = new StyleBoxFlat();
            empty.BgColor = new Color(0, 0, 0, 0);
            button.AddThemeStyleboxOverride("normal", empty);
            button.AddThemeStyleboxOverride("hover", empty);
            button.AddThemeStyleboxOverride("pressed", empty);
            button.AddThemeStyleboxOverride("focus", empty);
            button.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            wrap.AddChild(button);

            button.MouseEntered += () => SetRowTint(bg, hoverTint);
            button.MouseExited += () => SetRowTint(bg, Colors.White);
            button.ButtonDown += () => SetRowTint(bg, pressedTint);
            button.ButtonUp += () => SetRowTint(bg, hoverTint);
            if (onClick != null)
            {
                button.Pressed += onClick;
            }

            return button;
        }

        private static void SetRowTint(TextureRect bg, Color tint)
        {
            if (bg != null)
            {
                bg.Modulate = tint;
            }
        }
    }
}
