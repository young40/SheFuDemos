using Godot;
using Shefu;
using Flower.Data;

namespace Flower
{
    /// <summary>
    /// 炮塔控制面板：对标 Unity UITowerControllerForm。
    /// 全屏透明阻挡层（点击关闭）+ 左上切角信息面板（塔名 / DPS / 描述）
    /// + UPGRADE（青 hover，含升级描述与能量花费）/ SELL（黄 hover，二次确认）按钮。
    /// 面板固定于屏幕中心右上（prefab pos 93.1,12.8）。userData 为 EntityTowerBase。
    /// </summary>
    public partial class UITowerControllerForm : UGuiFormEx
    {
        private static readonly Color HoverCyan = new Color(0.259f, 0.969f, 0.906f, 1f);   // #42F7E7
        private static readonly Color PressedCyan = new Color(0.647f, 0.863f, 0.969f, 1f); // #A5DCF7
        private static readonly Color HoverYellow = new Color(0.922f, 0.824f, 0.02f, 1f);  // #EBD205
        private static readonly Color PressedYellow = new Color(0.910f, 0.569f, 0.435f, 1f); // #E8916F

        // Unity prefab × 1.695。
        private const float PanelWidth = 615f;        // 363.1
        private const float PanelHeight = 537f;       // 317
        private const float PanelOffsetX = 158f;      // 93.1
        private const float PanelOffsetY = 22f;       // 12.8
        private const float TitleHeight = 273f;
        private const float UpgradeHeight = 142f;     // 83.8
        private const float SellHeight = 107f;        // 62.9
        private const float Inset = 82f;              // 48.25
        private const int FontMain = 34;              // 20
        private const int FontSmall = 30;             // 18

        private Label nameLabel;
        private Label dpsLabel;
        private Label descriptionLabel;
        private Label upgradeDescriptionLabel;
        private Label upgradePriceLabel;
        private Label sellPriceLabel;
        private Button upgradeButton;
        private Button sellButton;
        private Button sellConfirmButton;
        private Control sellConfirmWrap;
        private EntityTowerBase towerEntity;
        private bool sellConfirmShown;

        public override void OnInit(object userData)
        {
            base.OnInit(userData);

            SetAnchorsPreset(LayoutPreset.FullRect);

            // Unity Blocker：全屏透明按钮，点击关闭面板。
            Button blocker = new Button();
            blocker.Name = "Blocker";
            blocker.Text = string.Empty;
            blocker.Flat = true;
            blocker.MouseFilter = MouseFilterEnum.Stop;
            StyleBoxFlat blockerEmpty = new StyleBoxFlat();
            blockerEmpty.BgColor = new Color(0, 0, 0, 0);
            blocker.AddThemeStyleboxOverride("normal", blockerEmpty);
            blocker.AddThemeStyleboxOverride("hover", blockerEmpty);
            blocker.AddThemeStyleboxOverride("pressed", blockerEmpty);
            blocker.AddThemeStyleboxOverride("focus", blockerEmpty);
            blocker.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            AddChild(blocker);
            MoveChild(blocker, 0);
            blocker.Pressed += OnCloseButtonClick;

            // Panel：中心右上偏移的信息面板。
            Control panel = GetOrAdd<Control>(this, "Panel");
            panel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center);
            panel.CustomMinimumSize = new Vector2(PanelWidth, PanelHeight);
            panel.GrowHorizontal = GrowDirection.Both;
            panel.GrowVertical = GrowDirection.Both;
            panel.Position = new Vector2(960f + PanelOffsetX - PanelWidth / 2f,
                540f + PanelOffsetY - PanelHeight / 2f);
            panel.MouseFilter = MouseFilterEnum.Ignore;

            // TitlePanel：左上切角，塔名 / DPS / 描述。
            NinePatchRect titlePanel = UnityUiKit.CreateNotchedPanel(panel, "TitlePanel",
                new Vector2(PanelWidth - Inset * 2, TitleHeight), topLeftNotch: true);

            nameLabel = GetOrAddLabel(titlePanel, "NameLabel", string.Empty);
            nameLabel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopWide);
            nameLabel.OffsetLeft = 51f;
            nameLabel.OffsetRight = -51f;
            nameLabel.OffsetTop = 34f;
            nameLabel.OffsetBottom = 119f;
            nameLabel.HorizontalAlignment = HorizontalAlignment.Left;
            nameLabel.VerticalAlignment = VerticalAlignment.Top;
            nameLabel.AddThemeFontSizeOverride("font_size", 42);
            nameLabel.AddThemeColorOverride("font_color", UnityUiKit.TextDark);
            nameLabel.MouseFilter = MouseFilterEnum.Ignore;

            dpsLabel = GetOrAddLabel(titlePanel, "DpsLabel", string.Empty);
            dpsLabel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopWide);
            dpsLabel.OffsetLeft = 51f;
            dpsLabel.OffsetRight = -51f;
            dpsLabel.OffsetTop = 140f;
            dpsLabel.OffsetBottom = 183f;
            dpsLabel.HorizontalAlignment = HorizontalAlignment.Left;
            dpsLabel.VerticalAlignment = VerticalAlignment.Center;
            dpsLabel.AddThemeFontSizeOverride("font_size", FontSmall);
            dpsLabel.AddThemeColorOverride("font_color", UnityUiKit.TextDark);
            dpsLabel.MouseFilter = MouseFilterEnum.Ignore;

            descriptionLabel = GetOrAddLabel(titlePanel, "DescriptionLabel", string.Empty);
            descriptionLabel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopWide);
            descriptionLabel.OffsetLeft = 51f;
            descriptionLabel.OffsetRight = -51f;
            descriptionLabel.OffsetTop = 190f;
            descriptionLabel.OffsetBottom = 268f;
            descriptionLabel.HorizontalAlignment = HorizontalAlignment.Left;
            descriptionLabel.VerticalAlignment = VerticalAlignment.Top;
            descriptionLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            descriptionLabel.AddThemeFontSizeOverride("font_size", FontMain);
            descriptionLabel.AddThemeColorOverride("font_color", UnityUiKit.TextDark);
            descriptionLabel.MouseFilter = MouseFilterEnum.Ignore;

            // Upgrade：白条（青 hover），上行 UPGRADE + 图标/花费，下行升级描述。
            VBoxContainer buttons = GetOrAddVBox(panel, "Buttons");
            buttons.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomWide);
            buttons.OffsetLeft = Inset;
            buttons.OffsetRight = -Inset;
            buttons.OffsetTop = -(UpgradeHeight + SellHeight + 6f);
            buttons.AddThemeConstantOverride("separation", 6);
            buttons.MouseFilter = MouseFilterEnum.Ignore;

            upgradeButton = UnityUiKit.CreatePanelButton(buttons, "Upgrade", string.Empty,
                PanelWidth - Inset * 2, UpgradeHeight, FontMain, 30f,
                string.Empty, Colors.White, false, 0f, Vector2.Zero,
                HoverCyan, PressedCyan, OnUpgradeButtonClick);

            Label upgradeTitle = CreateOverlayLabel(upgradeButton.GetParent(), "UpgradeTitle",
                LocalizationExtension.GetString("UPGRADE"), FontMain, -36f);
            upgradeDescriptionLabel = CreateOverlayLabel(upgradeButton.GetParent(), "UpgradeDescription",
                string.Empty, FontSmall, 36f);
            TextureRect upgradeIcon = CreateOverlayIcon(upgradeButton.GetParent(), "UpgradeIcon",
                "icon_upgrade", Colors.White, 150f, -36f, new Vector2(39, 25));
            upgradePriceLabel = CreateOverlayLabel(upgradeButton.GetParent(), "UpgradePrice",
                string.Empty, FontMain, -36f, HorizontalAlignment.Right, 96f);
            TextureRect upgradeEnergy = CreateOverlayIcon(upgradeButton.GetParent(), "UpgradeEnergy",
                "icon_energy_small_white", Colors.White, -60f, -36f, new Vector2(41, 31));

            // Sell：白条（黄 hover），SELL + 图标 / 右侧 '+' 花费；确认条覆盖右半。
            sellButton = UnityUiKit.CreatePanelButton(buttons, "Sell", string.Empty,
                PanelWidth - Inset * 2, SellHeight, FontMain, 30f,
                string.Empty, Colors.White, false, 0f, Vector2.Zero,
                HoverYellow, PressedYellow, OnSellButtonClick);

            Label sellTitle = CreateOverlayLabel(sellButton.GetParent(), "SellTitle",
                LocalizationExtension.GetString("SELL"), FontMain, 0f);
            TextureRect sellIcon = CreateOverlayIcon(sellButton.GetParent(), "SellIcon",
                "icon_sell_white", Colors.White, 130f, 0f, new Vector2(39, 25));
            sellPriceLabel = CreateOverlayLabel(sellButton.GetParent(), "SellPrice",
                string.Empty, FontMain, 0f, HorizontalAlignment.Right, 60f);
            Label sellPlus = CreateOverlayLabel(sellButton.GetParent(), "SellPlus",
                "+", 42, 0f, HorizontalAlignment.Right, 130f);
            TextureRect sellEnergy = CreateOverlayIcon(sellButton.GetParent(), "SellEnergy",
                "icon_energy_small_white", Colors.White, -40f, 0f, new Vector2(42, 30));

            // 确认条：覆盖按钮右半，白底 + 白色对勾（Unity SellConfirmButton）。
            sellConfirmWrap = new Control();
            sellConfirmWrap.Name = "SellConfirmWrap";
            sellConfirmWrap.MouseFilter = MouseFilterEnum.Ignore;
            sellConfirmWrap.Visible = false;
            buttons.AddChild(sellConfirmWrap);

            TextureRect confirmBg = new TextureRect();
            confirmBg.Name = "SellConfirmBg";
            confirmBg.Texture = UnityUiKit.LoadUiTexture("box_white_whole");
            confirmBg.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
            confirmBg.StretchMode = TextureRect.StretchModeEnum.Scale;
            confirmBg.MouseFilter = MouseFilterEnum.Ignore;
            sellConfirmWrap.AddChild(confirmBg);

            TextureRect confirmIcon = new TextureRect();
            confirmIcon.Name = "SellConfirmIcon";
            confirmIcon.Texture = UnityUiKit.LoadUiTexture("icon_confirm_yes");
            confirmIcon.Modulate = Colors.White;
            confirmIcon.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
            confirmIcon.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
            confirmIcon.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center);
            confirmIcon.OffsetLeft = -28f;
            confirmIcon.OffsetRight = 28f;
            confirmIcon.OffsetTop = -28f;
            confirmIcon.OffsetBottom = 28f;
            confirmIcon.MouseFilter = MouseFilterEnum.Ignore;
            sellConfirmWrap.AddChild(confirmIcon);

            sellConfirmButton = new Button();
            sellConfirmButton.Name = "SellConfirmButton";
            sellConfirmButton.Text = string.Empty;
            sellConfirmButton.Flat = true;
            sellConfirmButton.MouseFilter = MouseFilterEnum.Stop;
            sellConfirmButton.AddThemeStyleboxOverride("normal", blockerEmpty);
            sellConfirmButton.AddThemeStyleboxOverride("hover", blockerEmpty);
            sellConfirmButton.AddThemeStyleboxOverride("pressed", blockerEmpty);
            sellConfirmButton.AddThemeStyleboxOverride("focus", blockerEmpty);
            sellConfirmButton.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            sellConfirmWrap.AddChild(sellConfirmButton);
            sellConfirmButton.Pressed += OnSellConfirmButtonClick;

            ApplyRobotoFont(this);
        }

        /// <summary>按钮内浮动文字：垂直居中锚 + 中心偏移（FullRect 下 offsets 是边缘语义，不能用）。</summary>
        private Label CreateOverlayLabel(Node parent, string name, string text, float fontSize,
            float centerYOffset, HorizontalAlignment align = HorizontalAlignment.Left, float rightInset = 30f)
        {
            Label label = new Label();
            label.Name = name;
            label.Text = text;
            label.AnchorLeft = 0f;
            label.AnchorTop = 0.5f;
            label.AnchorRight = 1f;
            label.AnchorBottom = 0.5f;
            label.OffsetLeft = 30f;
            label.OffsetRight = -rightInset;
            label.OffsetTop = centerYOffset - 26f;
            label.OffsetBottom = centerYOffset + 26f;
            label.HorizontalAlignment = align;
            label.VerticalAlignment = VerticalAlignment.Center;
            label.AddThemeFontSizeOverride("font_size", (int)fontSize);
            label.AddThemeColorOverride("font_color", UnityUiKit.TextDark);
            label.MouseFilter = MouseFilterEnum.Ignore;
            parent.AddChild(label);
            return label;
        }

        private TextureRect CreateOverlayIcon(Node parent, string name, string textureName,
            Color tint, float centerX, float centerY, Vector2 size)
        {
            TextureRect icon = new TextureRect();
            icon.Name = name;
            icon.Texture = UnityUiKit.LoadUiTexture(textureName);
            icon.Modulate = tint;
            icon.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
            icon.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
            icon.AnchorLeft = 0.5f;
            icon.AnchorTop = 0.5f;
            icon.AnchorRight = 0.5f;
            icon.AnchorBottom = 0.5f;
            icon.OffsetLeft = centerX - size.X / 2f;
            icon.OffsetRight = centerX + size.X / 2f;
            icon.OffsetTop = centerY - size.Y / 2f;
            icon.OffsetBottom = centerY + size.Y / 2f;
            icon.MouseFilter = MouseFilterEnum.Ignore;
            parent.AddChild(icon);
            return icon;
        }

        public override void OnOpen(object userData)
        {
            base.OnOpen(userData);
            Visible = true;

            towerEntity = userData as EntityTowerBase;
            if (towerEntity == null || towerEntity.Tower == null)
            {
                Log.Warning("UITowerControllerForm: invalid tower entity userData");
                Close();
                return;
            }

            sellConfirmShown = false;
            RefreshView();
        }

        public override void OnClose(bool isShutdown, object userData)
        {
            towerEntity = null;
            sellConfirmShown = false;
            Visible = false;
            base.OnClose(isShutdown, userData);
        }

        private Tower Tower => towerEntity?.Tower;

        private void RefreshView()
        {
            Tower tower = Tower;
            if (tower == null)
            {
                return;
            }

            if (nameLabel != null)
            {
                nameLabel.Text = LocalizationExtension.GetString(tower.Name);
            }

            if (dpsLabel != null)
            {
                dpsLabel.Text = string.Format("{0:0}  DPS", GetTowerDps(tower));
            }

            if (descriptionLabel != null)
            {
                descriptionLabel.Text = LocalizationExtension.GetString(
                    tower.GetTowerLevelData(tower.Level)?.DesId ?? string.Empty);
            }

            bool hasUpgrade = !tower.IsMaxLevel;
            upgradeButton.Visible = hasUpgrade;
            if (hasUpgrade)
            {
                int cost = tower.GetBuildEnergy(tower.Level + 1);
                if (upgradeDescriptionLabel != null)
                {
                    string des = LocalizationExtension.GetString(
                        tower.GetTowerLevelData(tower.Level)?.UpgradeDesId ?? string.Empty);
                    upgradeDescriptionLabel.Text = string.IsNullOrEmpty(des)
                        ? string.Empty
                        : string.Format("+ {0}", des);
                }

                if (upgradePriceLabel != null)
                {
                    upgradePriceLabel.Text = cost.ToString();
                }

                DataPlayer dataPlayer = GameEntry.Data.GetData<DataPlayer>();
                upgradeButton.Disabled = dataPlayer != null && dataPlayer.Energy < cost;
            }

            if (sellPriceLabel != null)
            {
                DataLevel dataLevel = GameEntry.Data.GetData<DataLevel>();
                int price = dataLevel != null && dataLevel.LevelState == EnumLevelState.Prepare
                    ? tower.TotalCostEnergy
                    : tower.SellEnergy;
                sellPriceLabel.Text = price.ToString();
            }

            UpdateSellConfirmLayout();
        }

        private static float GetTowerDps(Tower tower)
        {
            int projectileId = tower.ProjectileDataId;
            if (projectileId <= 0)
            {
                return 0f;
            }

            DRProjectile projectile = GameEntry.DataTable.GetDataTable<DRProjectile>()?.GetDataRow(projectileId);
            if (projectile == null)
            {
                return 0f;
            }

            return (projectile.Damage + projectile.SplashDamage) * tower.FireRate;
        }

        /// <summary>确认条覆盖按钮右半（Unity SellConfirm 从右滑出覆盖）。</summary>
        private void UpdateSellConfirmLayout()
        {
            if (sellConfirmWrap == null || sellButton == null)
            {
                return;
            }

            float width = sellButton.Size.X;
            float height = sellButton.Size.Y;
            sellConfirmWrap.Position = new Vector2(width - 190f, 0f);
            sellConfirmWrap.Size = new Vector2(190f, height);
            sellConfirmWrap.Visible = sellConfirmShown;
        }

        private void OnUpgradeButtonClick()
        {
            Tower tower = Tower;
            if (tower == null || tower.IsMaxLevel || upgradeButton.Disabled)
            {
                return;
            }

            int cost = tower.GetBuildEnergy(tower.Level + 1);
            DataPlayer dataPlayer = GameEntry.Data.GetData<DataPlayer>();
            if (dataPlayer != null && dataPlayer.Energy >= cost)
            {
                float lastEnergy = dataPlayer.Energy;
                dataPlayer.Energy -= cost;
                GameEntry.Event.FireNow(this, PlayerEnergyChangeEventArgs.Create(lastEnergy, dataPlayer.Energy));
            }

            GameEntry.Sound?.PlaySound(EnumSound.TDTowerUpgrade);
            towerEntity.Upgrade();
            Close();
        }

        private void OnSellButtonClick()
        {
            if (Tower == null)
            {
                return;
            }

            GameEntry.Sound?.PlaySound(EnumSound.ui_sound_forward);
            sellConfirmShown = true;
            UpdateSellConfirmLayout();
        }

        private void OnSellConfirmButtonClick()
        {
            if (Tower == null)
            {
                return;
            }

            GameEntry.Sound?.PlaySound(EnumSound.TDTowerSell);
            towerEntity.Sell();
            Close();
        }

        private void OnCloseButtonClick()
        {
            GameEntry.Sound?.PlaySound(EnumSound.ui_sound_back);
            Close();
        }
    }
}
