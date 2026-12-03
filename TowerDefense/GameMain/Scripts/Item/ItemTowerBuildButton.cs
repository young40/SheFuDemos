using Godot;
using Shefu;
using Flower.Data;

namespace Flower
{
    /// <summary>
    /// 建造炮塔按钮：显示名称与造价，点击 ShowPreviewTowerEventArgs；能量不足时禁用。
    /// </summary>
    public partial class ItemTowerBuildButton : ItemLogicEx
    {
        public class UserData
        {
            public TowerData TowerData;
            public int CurrentEnergy;
        }

        private Button button;
        private Label costLabel;
        private TextureRect iconRect;
        private TowerData towerData;
        private int buildEnergy;
        private static readonly Color EnergyOkColor = new Color(1f, 0.92f, 0.35f);
        private static readonly Color EnergyBadColor = new Color(0.75f, 0.25f, 0.25f);

        public override void _Ready()
        {
            base._Ready();

            CustomMinimumSize = new Vector2(84, 96);

            PanelContainer card = this.FindChild("Card", true, false) as PanelContainer;
            if (card == null)
            {
                card = new PanelContainer();
                card.Name = "Card";
                card.SetAnchorsPreset(LayoutPreset.FullRect);
                StyleBoxFlat style = new StyleBoxFlat();
                // Unity parity: no white card — the hex tower icon stands alone
                // on a subtle dark pad.
                style.BgColor = new Color(0.07f, 0.10f, 0.14f, 0.55f);
                style.CornerRadiusTopLeft = 12;
                style.CornerRadiusTopRight = 12;
                style.CornerRadiusBottomLeft = 12;
                style.CornerRadiusBottomRight = 12;
                style.ContentMarginLeft = 4;
                style.ContentMarginRight = 4;
                style.ContentMarginTop = 4;
                style.ContentMarginBottom = 2;
                card.AddThemeStyleboxOverride("panel", style);
                AddChild(card);
            }

            VBoxContainer root = card.FindChild("Root", true, false) as VBoxContainer;
            if (root == null)
            {
                root = new VBoxContainer();
                root.Name = "Root";
                root.AddThemeConstantOverride("separation", 0);
                card.AddChild(root);
            }

            iconRect = root.FindChild("Icon", true, false) as TextureRect;
            if (iconRect == null)
            {
                iconRect = new TextureRect();
                iconRect.Name = "Icon";
                iconRect.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
                iconRect.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
                iconRect.CustomMinimumSize = new Vector2(68, 62);
                iconRect.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
                root.AddChild(iconRect);
            }

            button = root.FindChild("BuildButton", true, false) as Button;
            if (button == null)
            {
                button = new Button();
                button.Name = "BuildButton";
                button.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                button.CustomMinimumSize = new Vector2(0, 20);
                // Unity shows no tower name on the build button; the tower
                // name/DPS readout lives in the build-info panel instead.
                button.AddThemeFontSizeOverride("font_size", 1);
                button.AddThemeColorOverride("font_color", new Color(0, 0, 0, 0));
                StyleBoxFlat btnStyle = new StyleBoxFlat();
                btnStyle.BgColor = new Color(0, 0, 0, 0);
                button.AddThemeStyleboxOverride("normal", btnStyle);
                button.AddThemeStyleboxOverride("hover", btnStyle);
                button.AddThemeStyleboxOverride("pressed", btnStyle);
                root.AddChild(button);
            }

            costLabel = root.FindChild("CostLabel", true, false) as Label;
            if (costLabel == null)
            {
                costLabel = new Label();
                costLabel.Name = "CostLabel";
                costLabel.HorizontalAlignment = HorizontalAlignment.Center;
                costLabel.AddThemeFontSizeOverride("font_size", 17);
                root.AddChild(costLabel);
            }

            button.Pressed += OnButtonClick;
        }

        private void ApplyIcon(string iconName)
        {
            if (iconRect == null || string.IsNullOrEmpty(iconName) || iconName == "null")
            {
                return;
            }

            string path = "res://GameMain/Textures/UI/" + iconName + ".png";
            if (!ResourceLoader.Exists(path))
            {
                return;
            }

            Texture2D texture = GD.Load<Texture2D>(path);
            if (texture != null)
            {
                iconRect.Texture = texture;
            }
        }

        public override void OnShow(object userData)
        {
            base.OnShow(userData);

            if (userData is not UserData data || data.TowerData == null)
            {
                Log.Warning("ItemTowerBuildButton: invalid userData");
                return;
            }

            towerData = data.TowerData;
            TowerLevelData level0 = towerData.GetTowerLevelData(0);
            buildEnergy = level0?.BuildEnergy ?? 0;

            if (button != null)
            {
                // Unity parity: icon-only button, no name text.
                button.Text = string.Empty;
            }

            ApplyIcon(towerData.Icon);

            if (costLabel != null)
            {
                costLabel.Text = buildEnergy.ToString();
            }

            RefreshAffordability(data.CurrentEnergy);
        }

        public override void OnHide(object userData)
        {
            if (button != null)
            {
                button.Pressed -= OnButtonClick;
            }

            towerData = null;
            base.OnHide(userData);
        }

        /// <summary>
        /// 根据当前能量刷新可点状态。
        /// </summary>
        public void RefreshAffordability(int currentEnergy)
        {
            if (button == null)
            {
                return;
            }

            bool affordable = currentEnergy >= buildEnergy;
            button.Disabled = !affordable;
            if (iconRect != null)
            {
                // Unity dims unaffordable tower icons.
                iconRect.Modulate = affordable ? Colors.White : new Color(0.45f, 0.45f, 0.5f, 0.9f);
            }

            if (costLabel != null)
            {
                costLabel.AddThemeColorOverride("font_color", affordable ? EnergyOkColor : EnergyBadColor);
            }
        }

        private void OnButtonClick()
        {
            if (towerData == null)
            {
                return;
            }

            GameEntry.Sound?.PlaySound(EnumSound.ui_sound_forward);
            GameEntry.Event.FireNow(this, ShowPreviewTowerEventArgs.Create(towerData));
        }
    }
}
