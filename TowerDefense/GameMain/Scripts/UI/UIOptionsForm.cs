using Godot;
using Shefu;
using Shefu.Localization;
using Shefu.Sound;

namespace Flower
{
    /// <summary>
    /// 设置：对标 Unity UIOptionsForm。
    /// 大切角面板（右上切角）+ 左缘 Back 竖条（半透影 + 橙左箭头）+ 三行音量滑条
    /// （灰轨/蓝填充/白圆柄）+ 语言单选（圆点 + 对勾）。无遮罩，背景透出。
    /// 逻辑保持：SettingComponent 音量分组 + 语言切换持久化。
    /// </summary>
    public partial class UIOptionsForm : UGuiFormEx
    {
        private const string MusicGroupName = "Music";
        private const string SfxGroupName = "SFX";
        private const string UiSfxGroupName = "SFX/UI";

        // Unity prefab × 1.695（1920×1080 基准）。
        private const float RootWidth = 1803f;   // 1064
        private const float RootHeight = 864f;   // 510
        private const float PanelInset = 85f;    // 50
        private const float BackWidth = 161f;    // 95
        private const float ShadowWidth = 105f;  // 61.95
        private const float RowTop = 42f;        // 25
        private const float RowHeight = 68f;     // 40
        private const float RowPitch = 93f;      // 55（行高 + 缝）
        private const float FontSize = 41f;      // 24
        private const float ToggleSize = 51f;    // 30
        private const float TogglePitch = 85f;   // 50

        private HSlider musicVolumeSlider;
        private HSlider soundVolumeSlider;
        private HSlider uiVolumeSlider;
        private Label languageTipsLabel;
        private readonly System.Collections.Generic.List<Button> languageButtons = new System.Collections.Generic.List<Button>();
        private readonly System.Collections.Generic.List<TextureRect> languageChecks = new System.Collections.Generic.List<TextureRect>();
        private Language currentLanguage;
        private Language selectLanguage;

        // 显示顺序对齐 Unity prefab：简体中文（最上）/ 繁体中文 / 英语（最下）。
        private static readonly Language[] LanguageOptions =
        {
            Language.ChineseSimplified,
            Language.ChineseTraditional,
            Language.English,
        };

        public override void OnInit(object userData)
        {
            base.OnInit(userData);

            SetAnchorsPreset(LayoutPreset.FullRect);

            // Root：居中大容器（Unity Root 1064×510）。
            Control root = GetOrAdd<Control>(this, "Root");
            root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center);
            root.CustomMinimumSize = new Vector2(RootWidth, RootHeight);
            root.GrowHorizontal = GrowDirection.Both;
            root.GrowVertical = GrowDirection.Both;
            root.MouseFilter = MouseFilterEnum.Ignore;

            // Panel：右上切角主面板（Root 内左右缩进、全高）。
            NinePatchRect panel = UnityUiKit.CreateNotchedPanel(root, "Panel",
                new Vector2(RootWidth - PanelInset * 2, RootHeight));
            panel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            panel.OffsetLeft = PanelInset;
            panel.OffsetRight = -PanelInset;

            // Back：Root 左缘白条（层级在 Panel 之上），半透影 + 橙左箭头，点击关闭。
            Control backWrap = new Control();
            backWrap.Name = "BackWrap";
            backWrap.CustomMinimumSize = new Vector2(BackWidth, RootHeight);
            backWrap.MouseFilter = MouseFilterEnum.Ignore;
            root.AddChild(backWrap);

            TextureRect backBg = new TextureRect();
            backBg.Name = "BackBg";
            backBg.Texture = UnityUiKit.LoadUiTexture("box_white_whole");
            backBg.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
            backBg.StretchMode = TextureRect.StretchModeEnum.Scale;
            backBg.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            backBg.MouseFilter = MouseFilterEnum.Ignore;
            backWrap.AddChild(backBg);

            TextureRect backShadow = new TextureRect();
            backShadow.Name = "BackShadow";
            backShadow.Texture = UnityUiKit.LoadUiTexture("level_select_shadow");
            backShadow.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
            backShadow.StretchMode = TextureRect.StretchModeEnum.Scale;
            backShadow.AnchorLeft = 1f;
            backShadow.AnchorTop = 0f;
            backShadow.AnchorRight = 1f;
            backShadow.AnchorBottom = 1f;
            backShadow.OffsetLeft = -ShadowWidth;
            backShadow.OffsetRight = 0f;
            // Unity 染色 #FFFFFF6D（半透白）；贴图本身是深色，压低 alpha 到接近不可见。
            backShadow.Modulate = new Color(1f, 1f, 1f, 0.35f);
            backShadow.MouseFilter = MouseFilterEnum.Ignore;
            backWrap.AddChild(backShadow);

            TextureRect backArrow = new TextureRect();
            backArrow.Name = "BackArrow";
            backArrow.Texture = UnityUiKit.LoadUiTexture("icon_arrow_white");
            backArrow.Modulate = UnityUiKit.ArrowOrange;
            backArrow.FlipH = true;
            backArrow.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
            backArrow.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
            backArrow.AnchorLeft = 0.5f;
            backArrow.AnchorTop = 0.5f;
            backArrow.AnchorRight = 0.5f;
            backArrow.AnchorBottom = 0.5f;
            backArrow.OffsetLeft = -19f;
            backArrow.OffsetRight = 19f;
            backArrow.OffsetTop = -19f;
            backArrow.OffsetBottom = 19f;
            backArrow.MouseFilter = MouseFilterEnum.Ignore;
            backWrap.AddChild(backArrow);

            Button backButton = new Button();
            backButton.Name = "BackButton";
            backButton.Text = string.Empty;
            backButton.Flat = true;
            backButton.MouseFilter = MouseFilterEnum.Stop;
            StyleBoxFlat backEmpty = new StyleBoxFlat();
            backEmpty.BgColor = new Color(0, 0, 0, 0);
            backButton.AddThemeStyleboxOverride("normal", backEmpty);
            backButton.AddThemeStyleboxOverride("hover", backEmpty);
            backButton.AddThemeStyleboxOverride("pressed", backEmpty);
            backButton.AddThemeStyleboxOverride("focus", backEmpty);
            backButton.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            backWrap.AddChild(backButton);
            backButton.MouseEntered += () => backBg.Modulate = UnityUiKit.HoverOrange;
            backButton.MouseExited += () => backBg.Modulate = Colors.White;
            backButton.Pressed += OnBackButtonClick;

            // 三行音量滑条（音乐 / 特效 / 界面，Unity Label 顺序）。
            musicVolumeSlider = CreateVolumeRow(root, "Music", LocalizationExtension.GetString("MUSIC VOLUME"), RowTop);
            soundVolumeSlider = CreateVolumeRow(root, "Sfx", LocalizationExtension.GetString("SFX VOLUME"), RowTop + RowPitch);
            uiVolumeSlider = CreateVolumeRow(root, "Ui", LocalizationExtension.GetString("UI VOLUME"), RowTop + RowPitch * 2);

            // 语言区。
            Label languageTitle = GetOrAddLabel(root, "LanguageTitle", LocalizationExtension.GetString("LANGUAGES"));
            languageTitle.Position = new Vector2(216, 362);
            languageTitle.AddThemeFontSizeOverride("font_size", (int)FontSize);
            languageTitle.AddThemeColorOverride("font_color", UnityUiKit.TextDark);
            languageTitle.MouseFilter = MouseFilterEnum.Ignore;

            languageButtons.Clear();
            languageChecks.Clear();
            for (int i = 0; i < LanguageOptions.Length; i++)
            {
                CreateLanguageToggle(root, i, 477f + TogglePitch * i);
            }

            languageTipsLabel = GetOrAddLabel(root, "LanguageTips", "");
            languageTipsLabel.Position = new Vector2(216, 790);
            languageTipsLabel.Size = new Vector2(1200, 60);
            languageTipsLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            languageTipsLabel.AddThemeColorOverride("font_color", UnityUiKit.ArrowOrange);
            languageTipsLabel.AddThemeFontSizeOverride("font_size", (int)FontSize);
            languageTipsLabel.Visible = false;

            musicVolumeSlider.ValueChanged += OnMusicVolumeChanged;
            soundVolumeSlider.ValueChanged += OnSoundVolumeChanged;
            uiVolumeSlider.ValueChanged += OnUiVolumeChanged;
            backButton.Pressed += OnBackButtonClick;

            ApplyRobotoFont(this);
        }

        /// <summary>一行音量：左 41 号标签 + 右 HSlider（灰轨 / 蓝填充 / 白圆柄）。</summary>
        private HSlider CreateVolumeRow(Node parent, string prefix, string title, float top)
        {
            Control row = new Control();
            row.Name = prefix + "Row";
            row.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopWide);
            row.OffsetLeft = 216f;
            row.OffsetRight = -100f;
            row.OffsetTop = top;
            row.OffsetBottom = top + RowHeight;
            row.MouseFilter = MouseFilterEnum.Ignore;
            parent.AddChild(row);

            Label label = new Label();
            label.Name = prefix + "Label";
            label.Text = title;
            label.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            label.OffsetRight = -860f;
            label.HorizontalAlignment = HorizontalAlignment.Left;
            label.VerticalAlignment = VerticalAlignment.Center;
            label.AddThemeFontSizeOverride("font_size", (int)FontSize);
            label.AddThemeColorOverride("font_color", UnityUiKit.TextDark);
            label.MouseFilter = MouseFilterEnum.Ignore;
            row.AddChild(label);

            HSlider slider = new HSlider();
            slider.Name = prefix + "VolumeSlider";
            slider.MinValue = 0f;
            slider.MaxValue = 1f;
            slider.Step = 0.01f;
            slider.AnchorLeft = 0.42f;
            slider.AnchorTop = 0.5f;
            slider.AnchorRight = 1f;
            slider.AnchorBottom = 0.5f;
            slider.OffsetTop = -26f;
            slider.OffsetBottom = 26f;
            slider.MouseFilter = MouseFilterEnum.Stop;

            StyleBoxFlat track = new StyleBoxFlat();
            track.BgColor = UnityUiKit.SliderTrack;
            track.ContentMarginTop = 10f;
            track.ContentMarginBottom = 10f;
            slider.AddThemeStyleboxOverride("slider", track);

            StyleBoxFlat fill = new StyleBoxFlat();
            fill.BgColor = UnityUiKit.SliderFill;
            fill.ContentMarginTop = 10f;
            fill.ContentMarginBottom = 10f;
            slider.AddThemeStyleboxOverride("grabber_area", fill);
            slider.AddThemeStyleboxOverride("grabber_area_highlight", fill);

            Texture2D dot = UnityUiKit.LoadUiTexture("icon_drag_dot_white");
            if (dot != null)
            {
                slider.AddThemeIconOverride("grabber", dot);
                slider.AddThemeIconOverride("grabber_highlight", dot);
                slider.AddThemeIconOverride("grabber_disabled", dot);
            }

            row.AddChild(slider);
            return slider;
        }

        /// <summary>语言单选行：灰圆点 + 选中对勾 + 标签。</summary>
        private void CreateLanguageToggle(Node parent, int index, float top)
        {
            Language language = LanguageOptions[index];

            Button row = new Button();
            row.Name = "Language" + language;
            row.Text = string.Empty;
            row.Flat = true;
            row.MouseFilter = MouseFilterEnum.Stop;
            StyleBoxFlat empty = new StyleBoxFlat();
            empty.BgColor = new Color(0, 0, 0, 0);
            row.AddThemeStyleboxOverride("normal", empty);
            row.AddThemeStyleboxOverride("hover", empty);
            row.AddThemeStyleboxOverride("pressed", empty);
            row.AddThemeStyleboxOverride("focus", empty);
            row.Position = new Vector2(216, top);
            row.Size = new Vector2(700, ToggleSize + 13);
            parent.AddChild(row);

            TextureRect dot = new TextureRect();
            dot.Name = "Dot";
            dot.Texture = UnityUiKit.LoadUiTexture("icon_drag_dot_white");
            dot.Modulate = UnityUiKit.SliderTrack;
            dot.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
            dot.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
            dot.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterLeft);
            dot.OffsetLeft = 0f;
            dot.OffsetRight = ToggleSize;
            dot.OffsetTop = -ToggleSize / 2f;
            dot.OffsetBottom = ToggleSize / 2f;
            dot.MouseFilter = MouseFilterEnum.Ignore;
            row.AddChild(dot);

            TextureRect check = new TextureRect();
            check.Name = "Check";
            check.Texture = UnityUiKit.LoadUiTexture("icon_confirm_yes");
            check.Modulate = Colors.White;
            check.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
            check.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
            check.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterLeft);
            check.OffsetLeft = 0f;
            check.OffsetRight = ToggleSize;
            check.OffsetTop = -ToggleSize / 2f;
            check.OffsetBottom = ToggleSize / 2f;
            check.MouseFilter = MouseFilterEnum.Ignore;
            row.AddChild(check);

            Label label = new Label();
            label.Name = "Label";
            label.Text = GetLanguageDisplayName(language);
            label.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            label.OffsetLeft = ToggleSize + 22f;
            label.HorizontalAlignment = HorizontalAlignment.Left;
            label.VerticalAlignment = VerticalAlignment.Center;
            label.AddThemeFontSizeOverride("font_size", (int)FontSize);
            label.AddThemeColorOverride("font_color", UnityUiKit.TextDark);
            label.MouseFilter = MouseFilterEnum.Ignore;
            row.AddChild(label);

            row.Pressed += () => OnLanguageRowPressed(index);
            languageButtons.Add(row);
            languageChecks.Add(check);
        }

        private static string GetLanguageDisplayName(Language language)
        {
            return language switch
            {
                Language.English => LocalizationExtension.GetString("ENGLISH"),
                Language.ChineseSimplified => LocalizationExtension.GetString("CHINESE SIMPLIFIED"),
                Language.ChineseTraditional => LocalizationExtension.GetString("CHINESE TRADITIONAL"),
                _ => language.ToString(),
            };
        }

        public override void OnOpen(object userData)
        {
            base.OnOpen(userData);
            Visible = true;
            RefreshFromSettings();
        }

        public override void OnClose(bool isShutdown, object userData)
        {
            if (musicVolumeSlider != null)
            {
                musicVolumeSlider.ValueChanged -= OnMusicVolumeChanged;
            }

            if (soundVolumeSlider != null)
            {
                soundVolumeSlider.ValueChanged -= OnSoundVolumeChanged;
            }

            if (uiVolumeSlider != null)
            {
                uiVolumeSlider.ValueChanged -= OnUiVolumeChanged;
            }

            GameEntry.Setting?.Save();
            Visible = false;
            base.OnClose(isShutdown, userData);
        }

        private void OnLanguageRowPressed(int index)
        {
            if (index < 0 || index >= LanguageOptions.Length)
            {
                return;
            }

            selectLanguage = LanguageOptions[index];
            RefreshLanguageChecks();

            if (selectLanguage == currentLanguage)
            {
                return;
            }

            GameEntry.Setting?.SetString(Constant.Setting.Language, selectLanguage.ToString());

            ILocalizationManager localizationManager = GameFrameworkEntry.GetModule<ILocalizationManager>();
            if (localizationManager != null)
            {
                localizationManager.Language = selectLanguage;
            }

            currentLanguage = selectLanguage;
            RefreshLanguageTips();
        }

        private void RefreshLanguageChecks()
        {
            for (int i = 0; i < languageChecks.Count; i++)
            {
                if (languageChecks[i] != null)
                {
                    languageChecks[i].Visible = LanguageOptions[i] == currentLanguage;
                }
            }
        }

        private void RefreshFromSettings()
        {
            if (GameEntry.Setting == null)
            {
                return;
            }

            float musicVolume = GameEntry.Setting.GetFloat(Constant.Setting.MusicVolume, 1f);
            float soundVolume = GameEntry.Setting.GetFloat(Constant.Setting.SoundVolume, 1f);
            float uiVolume = GameEntry.Setting.GetFloat(Constant.Setting.UISoundVolume, 1f);
            musicVolumeSlider.SetValueNoSignal(musicVolume);
            soundVolumeSlider.SetValueNoSignal(soundVolume);
            uiVolumeSlider.SetValueNoSignal(uiVolume);

            string languageName = GameEntry.Setting.GetString(Constant.Setting.Language, Language.English.ToString());
            if (!System.Enum.TryParse(languageName, out currentLanguage))
            {
                currentLanguage = Language.English;
            }

            selectLanguage = currentLanguage;
            RefreshLanguageChecks();
            RefreshLanguageTips();
        }

        private void RefreshLanguageTips()
        {
            if (languageTipsLabel == null)
            {
                return;
            }

            bool changed = selectLanguage != currentLanguage;
            languageTipsLabel.Visible = changed;
            languageTipsLabel.Text = changed
                ? LocalizationExtension.GetString("CHANGE LANGUAGE NEED RESTART")
                : string.Empty;
        }

        private void OnMusicVolumeChanged(double value)
        {
            float volume = (float)value;
            GameEntry.Setting?.SetFloat(Constant.Setting.MusicVolume, volume);
            ApplyGroupVolume(MusicGroupName, volume);
        }

        private void OnSoundVolumeChanged(double value)
        {
            float volume = (float)value;
            GameEntry.Setting?.SetFloat(Constant.Setting.SoundVolume, volume);
            ApplyGroupVolume(SfxGroupName, volume);
            ApplyCombatSfxGroups(volume);
        }

        private void OnUiVolumeChanged(double value)
        {
            float volume = (float)value;
            GameEntry.Setting?.SetFloat(Constant.Setting.UISoundVolume, volume);
            ApplyGroupVolume(UiSfxGroupName, volume);
        }

        private void OnBackButtonClick()
        {
            GameEntry.Sound?.PlaySound(EnumSound.ui_sound_back);
            GameEntry.Setting?.Save();
            Close();
        }

        private static void ApplyGroupVolume(string groupName, float volume)
        {
            if (GameEntry.Sound == null || string.IsNullOrEmpty(groupName))
            {
                return;
            }

            ISoundGroup soundGroup = GameEntry.Sound.GetSoundGroup(groupName);
            if (soundGroup != null)
            {
                soundGroup.Volume = volume;
                soundGroup.Mute = volume <= 0f;
            }
        }

        private static void ApplyCombatSfxGroups(float volume)
        {
            // Combat SFX live in several groups; master SFX slider drives them all.
            string[] groups =
            {
                "SFX/GameSFX/Towers/TowerAttacks/MG",
                "SFX/GameSFX/Towers/TowerAttacks/Laser",
                "SFX/GameSFX/Towers/TowerAttacks/Rocket",
                "SFX/GameSFX/Towers/TowerAttacks/SuperTower",
                "SFX/GameSFX/Explosions/EnemyDeath",
                "SFX/GameSFX/EnemyFiring",
                "SFX/GameSFX/Explosions/BaseHit",
                "SFX/GameSFX/Towers/Passive/TowerIdle",
                "SFX/GameSFX/Towers/Passive/CurrencyEarning",
                "SFX/GameSFX/Explosions/TowerDeath",
            };

            foreach (string group in groups)
            {
                ApplyGroupVolume(group, volume);
            }
        }
    }
}
