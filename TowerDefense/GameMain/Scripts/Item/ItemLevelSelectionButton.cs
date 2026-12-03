using Godot;
using Shefu;
using Flower.Data;

namespace Flower
{
    /// <summary>
    /// 关卡选择卡片：Unity Doc/9 大卡 — 右上切角、标题/描述/大星/PLAY。
    /// </summary>
    public partial class ItemLevelSelectionButton : ItemLogicEx
    {
        public class UserData
        {
            public LevelData LevelData;
            public int StarCount;
        }

        private Button button;
        private HBoxContainer starBox;
        private Label descriptionLabel;
        private Label playLabel;
        private Label titleLabel;
        private VBoxContainer box;
        private LevelData levelData;
        private bool selected;
        private static Texture2D starFull;
        private static Texture2D starEmpty;

        private static readonly Color CardFill = new Color(0.91f, 0.92f, 0.93f, 0.96f);
        private static readonly Color CardFillSelected = new Color(0.72f, 0.82f, 0.93f, 0.96f);
        private static readonly Color CardBorder = new Color(0.55f, 0.58f, 0.62f, 0.9f);
        private const float Notch = 42f;

        public override void _Ready()
        {
            base._Ready();
            CustomMinimumSize = new Vector2(320, 400);
            SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
            SizeFlagsVertical = SizeFlags.ShrinkCenter;
            MouseFilter = MouseFilterEnum.Stop;
            ClipContents = false;

            box = FindChild("Root", true, false) as VBoxContainer;
            if (box == null)
            {
                box = new VBoxContainer();
                box.Name = "Root";
                box.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
                box.OffsetLeft = 22;
                box.OffsetRight = -22;
                box.OffsetTop = 28;
                box.OffsetBottom = -18;
                box.AddThemeConstantOverride("separation", 10);
                box.MouseFilter = MouseFilterEnum.Ignore;
                AddChild(box);
            }

            titleLabel = box.FindChild("TitleLabel", true, false) as Label;
            if (titleLabel == null)
            {
                titleLabel = new Label();
                titleLabel.Name = "TitleLabel";
                box.AddChild(titleLabel);
            }

            titleLabel.AddThemeFontSizeOverride("font_size", 40);
            titleLabel.AddThemeColorOverride("font_color", new Color(0.08f, 0.10f, 0.14f, 1f));
            titleLabel.HorizontalAlignment = HorizontalAlignment.Left;
            titleLabel.CustomMinimumSize = new Vector2(0, 40);

            descriptionLabel = box.FindChild("DescriptionLabel", true, false) as Label;
            if (descriptionLabel == null)
            {
                descriptionLabel = new Label();
                descriptionLabel.Name = "DescriptionLabel";
                box.AddChild(descriptionLabel);
            }

            descriptionLabel.HorizontalAlignment = HorizontalAlignment.Left;
            descriptionLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            descriptionLabel.SizeFlagsVertical = SizeFlags.ExpandFill;
            descriptionLabel.CustomMinimumSize = new Vector2(0, 80);
            descriptionLabel.AddThemeColorOverride("font_color", new Color(0.22f, 0.24f, 0.28f, 1f));
            descriptionLabel.AddThemeFontSizeOverride("font_size", 21);

            starBox = box.FindChild("StarBox", true, false) as HBoxContainer;
            if (starBox == null)
            {
                starBox = new HBoxContainer();
                starBox.Name = "StarBox";
                box.AddChild(starBox);
            }

            starBox.Alignment = BoxContainer.AlignmentMode.Begin;
            starBox.AddThemeConstantOverride("separation", 4);
            starBox.CustomMinimumSize = new Vector2(0, 56);
            starBox.MouseFilter = MouseFilterEnum.Ignore;

            playLabel = box.FindChild("PlayLabel", true, false) as Label;
            if (playLabel == null)
            {
                playLabel = new Label();
                playLabel.Name = "PlayLabel";
                box.AddChild(playLabel);
            }

            playLabel.Text = "PLAY ▶";
            playLabel.AddThemeFontSizeOverride("font_size", 40);
            playLabel.AddThemeColorOverride("font_color", new Color(0.18f, 0.48f, 0.78f, 1f));
            playLabel.CustomMinimumSize = new Vector2(0, 44);
            playLabel.HorizontalAlignment = HorizontalAlignment.Left;
            playLabel.MouseFilter = MouseFilterEnum.Ignore;

            // Invisible hit target over whole card (Unity PLAY row / card click).
            button = box.FindChild("LevelButton", true, false) as Button;
            if (button == null)
            {
                button = new Button();
                button.Name = "LevelButton";
                button.Text = string.Empty;
                button.Flat = true;
                button.MouseFilter = MouseFilterEnum.Stop;
                StyleBoxFlat empty = new StyleBoxFlat();
                empty.BgColor = new Color(0, 0, 0, 0);
                button.AddThemeStyleboxOverride("normal", empty);
                button.AddThemeStyleboxOverride("hover", empty);
                button.AddThemeStyleboxOverride("pressed", empty);
                button.AddThemeStyleboxOverride("disabled", empty);
                button.AddThemeStyleboxOverride("focus", empty);
                button.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
                // Place under box so it doesn't clip text; set as sibling covering card.
                AddChild(button);
            }

            button.Pressed += OnButtonClick;
            EnsureStarTextures();
            QueueRedraw();
        }

        public override void _Notification(int what)
        {
            if (what == NotificationResized)
            {
                QueueRedraw();
            }
        }

        public override void _Draw()
        {
            Vector2 s = Size;
            if (s.X < 4f || s.Y < 4f)
            {
                return;
            }

            float notch = Mathf.Min(Mathf.Min(Notch, s.X * 0.25f), s.Y * 0.25f);
            Color fill = selected ? CardFillSelected : CardFill;
            Vector2[] pts =
            {
                Vector2.Zero,
                new Vector2(s.X - notch, 0f),
                new Vector2(s.X, notch),
                new Vector2(s.X, s.Y),
                new Vector2(0f, s.Y),
            };

            DrawColoredPolygon(pts, fill);
            // thin border along the notched outline
            for (int i = 0; i < pts.Length; i++)
            {
                Vector2 a = pts[i];
                Vector2 b = pts[(i + 1) % pts.Length];
                DrawLine(a, b, CardBorder, 1.5f);
            }
        }

        public void SetSelected(bool value)
        {
            selected = value;
            QueueRedraw();
        }

        private static void EnsureStarTextures()
        {
            if (starFull == null)
            {
                string p = "res://GameMain/Textures/UI/star_big.png";
                if (!ResourceLoader.Exists(p))
                {
                    p = "res://GameMain/Textures/UI/icon_star_small_gold.png";
                }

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
                child.QueueFree();
            }

            for (int i = 0; i < 3; i++)
            {
                TextureRect rect = new TextureRect();
                rect.CustomMinimumSize = new Vector2(52, 52);
                rect.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
                rect.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
                rect.MouseFilter = MouseFilterEnum.Ignore;
                Texture2D tex = i < count ? starFull : starEmpty;
                if (tex == null)
                {
                    Label fallback = new Label();
                    fallback.Text = i < count ? "★" : "☆";
                    fallback.AddThemeFontSizeOverride("font_size", 30);
                    fallback.AddThemeColorOverride("font_color",
                        i < count ? new Color(0.93f, 0.76f, 0.16f, 1f) : new Color(0.74f, 0.76f, 0.78f, 1f));
                    starBox.AddChild(fallback);
                    continue;
                }

                rect.Texture = tex;
                starBox.AddChild(rect);
            }
        }

        public override void OnShow(object userData)
        {
            base.OnShow(userData);

            if (userData is not UserData data || data.LevelData == null)
            {
                Log.Warning("ItemLevelSelectionButton: invalid userData");
                return;
            }

            levelData = data.LevelData;

            if (titleLabel != null)
            {
                string localized = LocalizationExtension.GetString(levelData.NameId);
                if (!string.IsNullOrEmpty(levelData.NameId) && localized != levelData.NameId)
                {
                    titleLabel.Text = localized;
                }
                else if (!string.IsNullOrEmpty(levelData.NameId))
                {
                    titleLabel.Text = levelData.NameId;
                }
                else
                {
                    titleLabel.Text = string.Format("Level {0}", levelData.Id);
                }
            }

            RefreshStars(Mathf.Clamp(data.StarCount, 0, 3));

            if (descriptionLabel != null)
            {
                string desId = levelData.DescriptionId;
                string des = string.IsNullOrEmpty(desId) ? string.Empty : LocalizationExtension.GetString(desId);
                descriptionLabel.Text = (des == desId && !string.IsNullOrEmpty(desId)) ? string.Empty : des;
            }

            if (playLabel != null)
            {
                playLabel.Text = "PLAY ▶";
            }

            // Unity parity: no default selected tint on cards.
            SetSelected(false);
        }

        public override void OnHide(object userData)
        {
            if (button != null)
            {
                button.Pressed -= OnButtonClick;
            }

            levelData = null;
            base.OnHide(userData);
        }

        private void OnButtonClick()
        {
            if (levelData == null)
            {
                return;
            }

            GameEntry.Sound?.PlaySound(EnumSound.ui_sound_forward);
            GameEntry.Event.FireNow(this, LoadLevelEventArgs.Create(levelData));

            Control node = this;
            while (node != null)
            {
                if (node is UGuiFormEx uiForm)
                {
                    uiForm.Close();
                    break;
                }

                node = node.GetParent() as Control;
            }
        }
    }
}
