using Godot;
using Shefu;
using Shefu.Event;
using Flower.Data;

namespace Flower
{
    /// <summary>
    /// 关卡主界面：HP / 能量 / 波次信息、暂停、开始波次。
    /// 布局对齐 Unity 原版：左上 HP/能量芯片纵排（图标+数字）、右上橙色开始+白色暂停、
    /// 开波后顶部中央波次横幅、左下 +1000 能量芯片。
    /// </summary>
    public partial class UILevelMainInfoForm : UGuiFormEx
    {
        private Label hpLabel;
        private Label energyLabel;
        private Label waveLabel;
        private Button pauseButton;
        private Button startWaveButton;
        private ProgressBar waveProgressBar;
        private Button debugEnergyButton;
        private PanelContainer waveBanner;
        private DataPlayer dataPlayer;
        private EventSubscriber eventSubscriber;

        public override void OnInit(object userData)
        {
            base.OnInit(userData);

            SetAnchorsPreset(LayoutPreset.FullRect);
            MouseFilter = MouseFilterEnum.Ignore;

            // Unity parity: HP / energy chips stacked at the top-left corner,
            // icon + number only (no label text).
            PanelContainer hpChip = MakeChip(this, "HPLabel", "icon_health", new Color(0.80f, 0.24f, 0.10f, 0.94f));
            hpChip.SetAnchorsPreset(LayoutPreset.TopLeft);
            hpChip.Position = new Vector2(14f, 14f);

            PanelContainer energyChip = MakeChip(this, "EnergyLabel", "icon_energy", new Color(0.10f, 0.38f, 0.85f, 0.94f));
            energyChip.SetAnchorsPreset(LayoutPreset.TopLeft);
            energyChip.Position = new Vector2(14f, 72f);

            hpLabel = hpChip.FindChild("HPLabel", true, false) as Label;
            energyLabel = energyChip.FindChild("EnergyLabel", true, false) as Label;

            // Top-center wave banner: "波次 1/10" + orange progress bar.
            waveBanner = GetOrAdd<PanelContainer>(this, "WaveBanner");
            if (waveBanner == null)
            {
                waveBanner = new PanelContainer();
                waveBanner.Name = "WaveBanner";
                AddChild(waveBanner);
            }

            StyleBoxFlat bannerStyle = new StyleBoxFlat();
            bannerStyle.BgColor = new Color(1f, 1f, 1f, 0.82f);
            bannerStyle.CornerRadiusTopLeft = 10;
            bannerStyle.CornerRadiusTopRight = 10;
            bannerStyle.CornerRadiusBottomLeft = 10;
            bannerStyle.CornerRadiusBottomRight = 10;
            bannerStyle.ContentMarginLeft = 22;
            bannerStyle.ContentMarginRight = 22;
            bannerStyle.ContentMarginTop = 8;
            bannerStyle.ContentMarginBottom = 10;
            waveBanner.AddThemeStyleboxOverride("panel", bannerStyle);

            VBoxContainer bannerBox = waveBanner.FindChild("WaveBannerBox", true, false) as VBoxContainer;
            if (bannerBox == null)
            {
                bannerBox = new VBoxContainer();
                bannerBox.Name = "WaveBannerBox";
                bannerBox.AddThemeConstantOverride("separation", 4);
                waveBanner.AddChild(bannerBox);
            }

            waveLabel = bannerBox.FindChild("WaveLabel", true, false) as Label;
            if (waveLabel == null)
            {
                waveLabel = new Label();
                waveLabel.Name = "WaveLabel";
                bannerBox.AddChild(waveLabel);
            }

            waveLabel.HorizontalAlignment = HorizontalAlignment.Center;
            waveLabel.AddThemeFontSizeOverride("font_size", 24);
            waveLabel.AddThemeColorOverride("font_color", new Color(0.12f, 0.14f, 0.18f, 1f));

            waveProgressBar = GetOrAdd<ProgressBar>(bannerBox, "WaveProgress");
            if (waveProgressBar == null)
            {
                waveProgressBar = new ProgressBar();
                waveProgressBar.Name = "WaveProgress";
                bannerBox.AddChild(waveProgressBar);
            }

            waveProgressBar.CustomMinimumSize = new Vector2(360, 10);
            waveProgressBar.MinValue = 0f;
            waveProgressBar.MaxValue = 1f;
            waveProgressBar.Value = 0f;
            waveProgressBar.ShowPercentage = false;
            StyleBoxFlat fillStyle = new StyleBoxFlat();
            fillStyle.BgColor = new Color(0.95f, 0.45f, 0.12f, 1f);
            fillStyle.CornerRadiusTopLeft = 4;
            fillStyle.CornerRadiusTopRight = 4;
            fillStyle.CornerRadiusBottomLeft = 4;
            fillStyle.CornerRadiusBottomRight = 4;
            waveProgressBar.AddThemeStyleboxOverride("fill", fillStyle);
            StyleBoxFlat backStyle = new StyleBoxFlat();
            backStyle.BgColor = new Color(0.85f, 0.86f, 0.88f, 1f);
            backStyle.CornerRadiusTopLeft = 4;
            backStyle.CornerRadiusTopRight = 4;
            backStyle.CornerRadiusBottomLeft = 4;
            backStyle.CornerRadiusBottomRight = 4;
            waveProgressBar.AddThemeStyleboxOverride("background", backStyle);

            waveBanner.SetAnchorsPreset(LayoutPreset.CenterTop);
            waveBanner.OffsetLeft = -230f;
            waveBanner.OffsetRight = 230f;
            waveBanner.OffsetTop = 10f;
            waveBanner.OffsetBottom = 74f;
            waveBanner.Visible = false;

            // Unity: white square pause at the very top-right corner.
            pauseButton = GetOrAddButton(this, "PauseButton", string.Empty);
            pauseButton.SetAnchorsPreset(LayoutPreset.TopRight);
            pauseButton.OffsetLeft = -76f;
            pauseButton.OffsetTop = 12f;
            pauseButton.OffsetRight = -16f;
            pauseButton.OffsetBottom = 72f;
            ApplyIconToButton(pauseButton, "icon_pause");
            pauseButton.ExpandIcon = true;
            StyleWhiteButton(pauseButton);
            pauseButton.Pressed += OnPauseButtonClick;

            // Unity: large orange "开始 ▶" just left of the pause button.
            startWaveButton = GetOrAddButton(this, "StartWaveButton", LocalizationExtension.GetString("START WAVE"));
            startWaveButton.SetAnchorsPreset(LayoutPreset.TopRight);
            startWaveButton.OffsetLeft = -436f;
            startWaveButton.OffsetTop = 12f;
            startWaveButton.OffsetRight = -92f;
            startWaveButton.OffsetBottom = 72f;
            startWaveButton.CustomMinimumSize = new Vector2(344, 60);
            startWaveButton.AddThemeFontSizeOverride("font_size", 30);
            startWaveButton.AddThemeColorOverride("font_color", Colors.White);
            StyleOrangeButton(startWaveButton);
            startWaveButton.Pressed += OnStartWaveButtonClick;

            // Unity: blue "+1000" energy chip at the bottom-left (debug energy).
            debugEnergyButton = GetOrAddButton(this, "DebugEnergyButton", "+1000");
            debugEnergyButton.SetAnchorsPreset(LayoutPreset.BottomLeft);
            debugEnergyButton.OffsetLeft = 14f;
            debugEnergyButton.OffsetTop = -78f;
            debugEnergyButton.OffsetRight = 150f;
            debugEnergyButton.OffsetBottom = -14f;
            debugEnergyButton.AddThemeFontSizeOverride("font_size", 26);
            debugEnergyButton.AddThemeColorOverride("font_color", Colors.White);
            ApplyIconToButton(debugEnergyButton, "icon_energy");
            debugEnergyButton.ExpandIcon = true;
            StyleBlueButton(debugEnergyButton);
            debugEnergyButton.Pressed += OnDebugEnergyClick;
        }

        private static PanelContainer MakeChip(Node parent, string name, string iconName, Color bgColor)
        {
            PanelContainer chip = parent.FindChild(name + "Chip", true, false) as PanelContainer;
            if (chip == null)
            {
                chip = new PanelContainer();
                chip.Name = name + "Chip";
                parent.AddChild(chip);
            }

            StyleBoxFlat style = new StyleBoxFlat();
            style.BgColor = bgColor;
            style.CornerRadiusTopLeft = 10;
            style.CornerRadiusTopRight = 10;
            style.CornerRadiusBottomLeft = 10;
            style.CornerRadiusBottomRight = 10;
            style.ContentMarginLeft = 12;
            style.ContentMarginRight = 16;
            style.ContentMarginTop = 6;
            style.ContentMarginBottom = 6;
            chip.AddThemeStyleboxOverride("panel", style);

            HBoxContainer row = chip.FindChild(name + "Row", true, false) as HBoxContainer;
            if (row == null)
            {
                row = new HBoxContainer();
                row.Name = name + "Row";
                row.AddThemeConstantOverride("separation", 8);
                chip.AddChild(row);
            }

            if (!string.IsNullOrEmpty(iconName))
            {
                TextureRect icon = row.FindChild(name + "Icon", true, false) as TextureRect;
                if (icon == null)
                {
                    string path = "res://GameMain/Textures/UI/" + iconName + ".png";
                    if (ResourceLoader.Exists(path))
                    {
                        icon = new TextureRect();
                        icon.Name = name + "Icon";
                        icon.CustomMinimumSize = new Vector2(26, 26);
                        icon.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
                        icon.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
                        icon.Texture = GD.Load<Texture2D>(path);
                        row.AddChild(icon);
                    }
                }
            }

            Label label = row.FindChild(name, true, false) as Label;
            if (label == null)
            {
                label = new Label();
                label.Name = name;
                row.AddChild(label);
            }

            label.AddThemeFontSizeOverride("font_size", 24);
            label.AddThemeColorOverride("font_color", Colors.White);
            return chip;
        }

        private static void StyleWhiteButton(Button button)
        {
            if (button == null)
            {
                return;
            }

            StyleBoxFlat style = new StyleBoxFlat();
            style.BgColor = new Color(0.97f, 0.97f, 0.98f, 0.96f);
            style.CornerRadiusTopLeft = 10;
            style.CornerRadiusTopRight = 10;
            style.CornerRadiusBottomLeft = 10;
            style.CornerRadiusBottomRight = 10;
            button.AddThemeStyleboxOverride("normal", style);
            button.AddThemeColorOverride("font_color", new Color(0.2f, 0.24f, 0.3f, 1f));
        }

        private static void StyleBlueButton(Button button)
        {
            if (button == null)
            {
                return;
            }

            StyleBoxFlat style = new StyleBoxFlat();
            style.BgColor = new Color(0.13f, 0.46f, 0.90f, 0.94f);
            style.CornerRadiusTopLeft = 10;
            style.CornerRadiusTopRight = 10;
            style.CornerRadiusBottomLeft = 10;
            style.CornerRadiusBottomRight = 10;
            style.ContentMarginLeft = 12;
            style.ContentMarginRight = 12;
            button.AddThemeStyleboxOverride("normal", style);
            button.AddThemeColorOverride("font_color", Colors.White);
        }

        private static void StyleOrangeButton(Button button)
        {
            StyleBoxFlat style = new StyleBoxFlat();
            style.BgColor = new Color(0.92f, 0.42f, 0.12f, 1f);
            style.CornerRadiusTopLeft = 8;
            style.CornerRadiusTopRight = 8;
            style.CornerRadiusBottomLeft = 8;
            style.CornerRadiusBottomRight = 8;
            style.ContentMarginLeft = 16;
            style.ContentMarginRight = 16;
            style.ContentMarginTop = 10;
            style.ContentMarginBottom = 10;
            button.AddThemeStyleboxOverride("normal", style);

            StyleBoxFlat hover = style.Duplicate() as StyleBoxFlat;
            if (hover != null)
            {
                hover.BgColor = new Color(1f, 0.5f, 0.18f, 1f);
            }

            button.AddThemeStyleboxOverride("hover", hover);
            button.AddThemeColorOverride("font_color", Colors.White);
        }

        public override void OnOpen(object userData)
        {
            base.OnOpen(userData);
            Visible = true;

            dataPlayer = GameEntry.Data.GetData<DataPlayer>();
            RefreshPlayerInfo();
            RefreshWaveInfo(1, 0, 0f);

            if (startWaveButton != null)
            {
                startWaveButton.Visible = true;
                startWaveButton.Text = LocalizationExtension.GetString("START WAVE");
            }

            if (pauseButton != null)
            {
                pauseButton.Text = LocalizationExtension.GetString("Pause");
            }

            eventSubscriber = EventSubscriber.Create(this);
            eventSubscriber.Subscribe(PlayerHPChangeEventArgs.EventId, OnPlayerHPChange);
            eventSubscriber.Subscribe(PlayerEnergyChangeEventArgs.EventId, OnPlayerEnergyChange);
            eventSubscriber.Subscribe(WaveInfoUpdateEventArgs.EventId, OnWaveInfoUpdate);
            eventSubscriber.Subscribe(LevelStateChangeEventArgs.EventId, OnLevelStateChange);
            eventSubscriber.Subscribe(StartWaveEventArgs.EventId, OnStartWave);
            eventSubscriber.Subscribe(GameoverEventArgs.EventId, OnGameOver);

            DataLevel openLevel = GameEntry.Data.GetData<DataLevel>();
            ApplyLevelState(openLevel?.LevelState ?? EnumLevelState.Prepare);
        }

        public override void OnClose(bool isShutdown, object userData)
        {
            eventSubscriber?.UnSubscribeAll();
            if (eventSubscriber != null)
            {
                ReferencePool.Release(eventSubscriber);
                eventSubscriber = null;
            }

            dataPlayer = null;
            Visible = false;
            base.OnClose(isShutdown, userData);
        }

        protected static void ApplyIconToButton(Button button, string iconName)
        {
            if (button == null || string.IsNullOrEmpty(iconName))
            {
                return;
            }

            string path = "res://GameMain/Textures/UI/" + iconName + ".png";
            if (!ResourceLoader.Exists(path))
            {
                return;
            }

            Texture2D tex = GD.Load<Texture2D>(path);
            if (tex != null)
            {
                button.Icon = tex;
            }
        }

        private void RefreshPlayerInfo()
        {
            if (dataPlayer == null)
            {
                return;
            }

            // Unity parity: icon + current value only.
            if (hpLabel != null)
            {
                hpLabel.Text = dataPlayer.HP.ToString();
            }

            if (energyLabel != null)
            {
                energyLabel.Text = ((int)dataPlayer.Energy).ToString();
            }
        }

        private void RefreshWaveInfo(int currentWave, int totalWave, float progress)
        {
            if (waveLabel == null)
            {
                return;
            }

            if (totalWave <= 0)
            {
                DataLevel dataLevel = GameEntry.Data.GetData<DataLevel>();
                totalWave = dataLevel?.CurrentLevel?.WaveDatas?.Length ?? 0;
            }

            string waveKey = LocalizationExtension.GetString("WAVE");
            waveLabel.Text = string.Format("{0} {1}/{2}", waveKey, currentWave, totalWave > 0 ? totalWave : currentWave);

            if (waveProgressBar != null)
            {
                waveProgressBar.Value = Mathf.Clamp(progress, 0f, 1f);
            }
        }

        private void ApplyLevelState(EnumLevelState state)
        {
            bool preparing = state == EnumLevelState.Prepare || state == EnumLevelState.None;
            bool running = !preparing && state != EnumLevelState.Win && state != EnumLevelState.Lose;
            if (startWaveButton != null)
            {
                startWaveButton.Visible = preparing;
            }

            // Unity: the wave banner replaces the start button once a wave runs.
            if (waveBanner != null)
            {
                waveBanner.Visible = running;
            }
        }

        private void OnLevelStateChange(object sender, GameEventArgs e)
        {
            if (e is LevelStateChangeEventArgs ne)
            {
                ApplyLevelState(ne.CurrentState);
            }
        }

        private void OnPauseButtonClick()
        {
            GameEntry.Sound?.PlaySound(EnumSound.ui_sound_forward);
            GameEntry.UI.OpenUIForm(EnumUIForm.UIPausePanelForm);
        }

        private void OnStartWaveButtonClick()
        {
            GameEntry.Sound?.PlaySound(EnumSound.ui_sound_forward);
            GameEntry.Event.FireNow(this, StartWaveEventArgs.Create());
            ApplyLevelState(EnumLevelState.Normal);
        }

        private void OnDebugEnergyClick()
        {
            GameEntry.Sound?.PlaySound(EnumSound.ui_sound_forward);
            if (dataPlayer != null)
            {
                // Unity debug chip grants a flat +1000 energy.
                dataPlayer.Energy += 1000;
                RefreshPlayerInfo();
            }
        }

        private void OnPlayerHPChange(object sender, GameEventArgs e)
        {
            RefreshPlayerInfo();
        }

        private void OnPlayerEnergyChange(object sender, GameEventArgs e)
        {
            RefreshPlayerInfo();
        }

        private void OnWaveInfoUpdate(object sender, GameEventArgs e)
        {
            if (e is WaveInfoUpdateEventArgs ne)
            {
                RefreshWaveInfo(ne.CurrentWave, ne.TotalWave, ne.CurrentWaveProgress);
            }
        }

        private void OnStartWave(object sender, GameEventArgs e)
        {
            ApplyLevelState(EnumLevelState.Normal);
        }

        private void OnGameOver(object sender, GameEventArgs e)
        {
            if (pauseButton != null)
            {
                pauseButton.Visible = false;
            }

            if (startWaveButton != null)
            {
                startWaveButton.Visible = false;
            }

            if (waveBanner != null)
            {
                waveBanner.Visible = false;
            }
        }
    }
}
