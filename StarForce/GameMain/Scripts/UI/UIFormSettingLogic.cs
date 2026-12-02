//------------------------------------------------------------
// Shefu L3 demo. Port of StarForce's SettingForm logic.
// Mirrors the music / sound / UI-sound groups (mute toggle + volume slider), the
// four-language selector and the "language change demands restarting" tip.
// Volume / mute changes apply to the live sound groups right away and are written
// to the SettingComponent so they persist across runs; the language selection is
// only committed by Submit, which (like upstream) restarts the game.
//------------------------------------------------------------

using Godot;
using Shefu;
using Shefu.Localization;
using Shefu.Runtime;
using Shefu.Sound;
using System;

namespace StarForce.UI
{
    /// <summary>
    /// 设置界面逻辑。
    /// </summary>
    [GlobalClass]
    public partial class UIFormSettingLogic : UIFormLogic
    {
        private static readonly Language[] Languages = new Language[]
        {
            Language.English,
            Language.ChineseSimplified,
            Language.ChineseTraditional,
            Language.Korean,
        };

        private Label m_TitleLabel;
        private Label m_MusicLabel;
        private Label m_SoundLabel;
        private Label m_UISoundLabel;
        private Label m_LanguageLabel;
        private Label m_LanguageTipsLabel;

        private CheckBox m_MusicMuteToggle;
        private HSlider m_MusicVolumeSlider;
        private CheckBox m_SoundMuteToggle;
        private HSlider m_SoundVolumeSlider;
        private CheckBox m_UISoundMuteToggle;
        private HSlider m_UISoundVolumeSlider;
        private OptionButton m_LanguageOption;
        private Button m_SubmitButton;
        private Button m_ReturnButton;

        private SettingComponent m_SettingComponent;
        private SoundComponent m_SoundComponent;

        private Language m_SelectedLanguage = Language.Unspecified;
        private float m_TipsTime = 0f;

        public override void OnInit(object userData)
        {
            base.OnInit(userData);

            m_TitleLabel = GetNodeOrNull<Label>("TitleLabel");
            m_MusicLabel = GetNodeOrNull<Label>("MusicLabel");
            m_SoundLabel = GetNodeOrNull<Label>("SoundLabel");
            m_UISoundLabel = GetNodeOrNull<Label>("UISoundLabel");
            m_LanguageLabel = GetNodeOrNull<Label>("LanguageLabel");
            m_LanguageTipsLabel = GetNodeOrNull<Label>("LanguageTipsLabel");

            m_MusicMuteToggle = GetNodeOrNull<CheckBox>("MusicMuteToggle");
            m_MusicVolumeSlider = GetNodeOrNull<HSlider>("MusicVolumeSlider");
            m_SoundMuteToggle = GetNodeOrNull<CheckBox>("SoundMuteToggle");
            m_SoundVolumeSlider = GetNodeOrNull<HSlider>("SoundVolumeSlider");
            m_UISoundMuteToggle = GetNodeOrNull<CheckBox>("UISoundMuteToggle");
            m_UISoundVolumeSlider = GetNodeOrNull<HSlider>("UISoundVolumeSlider");
            m_LanguageOption = GetNodeOrNull<OptionButton>("LanguageOption");
            m_SubmitButton = GetNodeOrNull<Button>("SubmitButton");
            m_ReturnButton = GetNodeOrNull<Button>("ReturnButton");

            Connect(m_MusicMuteToggle, BaseButton.SignalName.Toggled, OnMusicMuteChanged);
            Connect(m_SoundMuteToggle, BaseButton.SignalName.Toggled, OnSoundMuteChanged);
            Connect(m_UISoundMuteToggle, BaseButton.SignalName.Toggled, OnUISoundMuteChanged);
            Connect(m_LanguageOption, OptionButton.SignalName.ItemSelected, OnLanguageSelected);
            Connect(m_SubmitButton, BaseButton.SignalName.Pressed, OnSubmitButtonClick);
            Connect(m_ReturnButton, BaseButton.SignalName.Pressed, OnReturnButtonClick);

            if (m_LanguageOption != null && m_LanguageOption.ItemCount == 0)
            {
                foreach (Language language in Languages)
                {
                    m_LanguageOption.AddItem(language.ToString());
                }
            }
        }

        public override void OnOpen(object userData)
        {
            base.OnOpen(userData);
            GD.Print(string.Format("[Shefu Demo] UIFormSetting.OnOpen (serialId={0})", SerialId));

            m_SettingComponent = Shefu.Runtime.GameEntry.GetComponent<SettingComponent>();
            m_SoundComponent = Shefu.Runtime.GameEntry.GetComponent<SoundComponent>();

            RefreshLocalization();

            // 静音开关 / 音量滑块：以已保存（或默认）偏好初始化，并立即作用到声音组。
            InitSoundGroup("Music", Constant.Setting.MusicMuted, Constant.Setting.MusicVolume, m_MusicMuteToggle, m_MusicVolumeSlider);
            InitSoundGroup("Sound", Constant.Setting.SoundMuted, Constant.Setting.SoundVolume, m_SoundMuteToggle, m_SoundVolumeSlider);
            InitSoundGroup("UISound", Constant.Setting.UISoundMuted, Constant.Setting.UISoundVolume, m_UISoundMuteToggle, m_UISoundVolumeSlider);

            // 语言：以上一次保存（或当前）语言为准。
            m_SelectedLanguage = GetCurrentLanguage();
            SelectLanguage(m_SelectedLanguage);
            RefreshLanguageTips();

            // 音量变更在打开时已连好（OnInit），避免重复订阅。
            ConnectSlider(m_MusicVolumeSlider, OnMusicVolumeChanged);
            ConnectSlider(m_SoundVolumeSlider, OnSoundVolumeChanged);
            ConnectSlider(m_UISoundVolumeSlider, OnUISoundVolumeChanged);
        }

        public override void OnClose(bool isShutdown, object userData)
        {
            DisconnectSlider(m_MusicVolumeSlider, OnMusicVolumeChanged);
            DisconnectSlider(m_SoundVolumeSlider, OnSoundVolumeChanged);
            DisconnectSlider(m_UISoundVolumeSlider, OnUISoundVolumeChanged);

            base.OnClose(isShutdown, userData);
        }

        public override void OnUpdate(float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(elapseSeconds, realElapseSeconds);

            // 语言提示闪烁（上游用 CanvasGroup alpha 做正弦呼吸）。
            if (m_LanguageTipsLabel == null || !m_LanguageTipsLabel.Visible)
            {
                return;
            }

            m_TipsTime += realElapseSeconds;
            Color modulate = m_LanguageTipsLabel.Modulate;
            modulate.A = 0.5f + 0.5f * Mathf.Sin(Mathf.Pi * m_TipsTime);
            m_LanguageTipsLabel.Modulate = modulate;
        }

        /// <summary>
        /// 背景音乐静音开关。
        /// </summary>
        private void OnMusicMuteChanged(bool isOn)
        {
            OnMuteChanged("Music", Constant.Setting.MusicMuted, isOn, m_MusicVolumeSlider);
        }

        /// <summary>
        /// 音效静音开关。
        /// </summary>
        private void OnSoundMuteChanged(bool isOn)
        {
            OnMuteChanged("Sound", Constant.Setting.SoundMuted, isOn, m_SoundVolumeSlider);
        }

        /// <summary>
        /// 界面音效静音开关。
        /// </summary>
        private void OnUISoundMuteChanged(bool isOn)
        {
            OnMuteChanged("UISound", Constant.Setting.UISoundMuted, isOn, m_UISoundVolumeSlider);
        }

        private void OnMuteChanged(string soundGroupName, string settingKey, bool muted, HSlider slider)
        {
            ApplyMute(soundGroupName, muted);
            if (slider != null)
            {
                slider.Editable = !muted;
            }

            if (m_SettingComponent != null)
            {
                m_SettingComponent.SetBool(settingKey, muted);
                m_SettingComponent.Save();
            }

            GD.Print(string.Format("[Shefu Demo] UIFormSettingLogic mute changed group={0} muted={1}", soundGroupName, muted));
        }

        private void OnMusicVolumeChanged(double value)
        {
            OnVolumeChanged("Music", Constant.Setting.MusicVolume, value);
        }

        private void OnSoundVolumeChanged(double value)
        {
            OnVolumeChanged("Sound", Constant.Setting.SoundVolume, value);
        }

        private void OnUISoundVolumeChanged(double value)
        {
            OnVolumeChanged("UISound", Constant.Setting.UISoundVolume, value);
        }

        private void OnVolumeChanged(string soundGroupName, string settingKey, double value)
        {
            float volume = (float)value;
            ApplyVolume(soundGroupName, volume);

            if (m_SettingComponent != null)
            {
                m_SettingComponent.SetFloat(settingKey, volume);
                m_SettingComponent.Save();
            }

            GD.Print(string.Format("[Shefu Demo] UIFormSettingLogic volume changed group={0} volume={1:F2}", soundGroupName, volume));
        }

        private void OnLanguageSelected(long index)
        {
            m_SelectedLanguage = Languages[(int)index];
            RefreshLanguageTips();
            GD.Print(string.Format("[Shefu Demo] UIFormSettingLogic language selected language={0}", m_SelectedLanguage));
        }

        /// <summary>
        /// 提交：语言变更需要重启（与上游一致），否则直接关闭。
        /// </summary>
        private void OnSubmitButtonClick()
        {
            UIExtension.PlayClickSound();

            if (m_SelectedLanguage == GetCurrentLanguage())
            {
                Close();
                return;
            }

            if (m_SettingComponent != null)
            {
                m_SettingComponent.SetString(Constant.Setting.Language, m_SelectedLanguage.ToString());
                m_SettingComponent.Save();
            }

            SoundComponent soundComponent = m_SoundComponent ?? Shefu.Runtime.GameEntry.GetComponent<SoundComponent>();
            if (soundComponent != null)
            {
                soundComponent.StopMusic();
            }

            GD.Print(string.Format("[Shefu Demo] UIFormSettingLogic submit language={0}, restarting", m_SelectedLanguage));
            Shefu.Runtime.GameEntry.Shutdown(ShutdownType.Restart);
        }

        /// <summary>
        /// 返回：放弃未提交的语言选择并关闭。
        /// </summary>
        private void OnReturnButtonClick()
        {
            UIExtension.PlayClickSound();
            Close();
        }

        private void InitSoundGroup(string soundGroupName, string muteKey, string volumeKey, CheckBox muteToggle, HSlider volumeSlider)
        {
            ISoundGroup soundGroup = GetSoundGroup(soundGroupName);
            bool muted = m_SettingComponent != null
                ? m_SettingComponent.GetBool(muteKey, soundGroup != null && soundGroup.Mute)
                : soundGroup != null && soundGroup.Mute;
            float volume = m_SettingComponent != null
                ? m_SettingComponent.GetFloat(volumeKey, soundGroup != null ? soundGroup.Volume : 1f)
                : soundGroup != null ? soundGroup.Volume : 1f;

            ApplyMute(soundGroupName, muted);
            ApplyVolume(soundGroupName, volume);

            if (muteToggle != null)
            {
                muteToggle.SetPressedNoSignal(muted);
            }

            if (volumeSlider != null)
            {
                volumeSlider.SetValueNoSignal(volume);
                volumeSlider.Editable = !muted;
            }
        }

        private void ApplyMute(string soundGroupName, bool muted)
        {
            ISoundGroup soundGroup = GetSoundGroup(soundGroupName);
            if (soundGroup != null)
            {
                soundGroup.Mute = muted;
            }
        }

        private void ApplyVolume(string soundGroupName, float volume)
        {
            ISoundGroup soundGroup = GetSoundGroup(soundGroupName);
            if (soundGroup != null)
            {
                soundGroup.Volume = volume;
            }
        }

        private ISoundGroup GetSoundGroup(string soundGroupName)
        {
            SoundComponent soundComponent = m_SoundComponent ?? Shefu.Runtime.GameEntry.GetComponent<SoundComponent>();
            return soundComponent?.GetSoundGroup(soundGroupName);
        }

        private Language GetCurrentLanguage()
        {
            ILocalizationManager localizationManager = GameFrameworkEntry.GetModule<ILocalizationManager>();
            if (localizationManager != null)
            {
                return localizationManager.Language;
            }

            return Language.Unspecified;
        }

        private void SelectLanguage(Language language)
        {
            if (m_LanguageOption == null)
            {
                return;
            }

            for (int i = 0; i < Languages.Length; i++)
            {
                if (Languages[i] == language)
                {
                    m_LanguageOption.Select(i);
                    return;
                }
            }
        }

        private void RefreshLanguageTips()
        {
            if (m_LanguageTipsLabel == null)
            {
                return;
            }

            bool changed = m_SelectedLanguage != GetCurrentLanguage();
            m_LanguageTipsLabel.Visible = changed;
            if (changed)
            {
                m_TipsTime = 0f;
            }
        }

        private void RefreshLocalization()
        {
            SetLabelText(m_TitleLabel, "Setting.Title", "SETTINGS");
            SetLabelText(m_MusicLabel, "Setting.Music", "Music");
            SetLabelText(m_SoundLabel, "Setting.Sound", "Sound FX");
            SetLabelText(m_UISoundLabel, "Setting.UISound", "UI Sound FX");
            SetLabelText(m_LanguageLabel, "Setting.Language", "Language");
            SetLabelText(m_LanguageTipsLabel, "Setting.LanguageTips", "Language change demands restarting.");
            SetButtonText(m_SubmitButton, "Setting.SubmitButton", "Submit");
            SetButtonText(m_ReturnButton, "Setting.ReturnButton", "Return");
            SetToggleText(m_MusicMuteToggle, "Setting.Mute", "Mute");
            SetToggleText(m_SoundMuteToggle, "Setting.Mute", "Mute");
            SetToggleText(m_UISoundMuteToggle, "Setting.Mute", "Mute");
        }

        private static void SetLabelText(Label label, string key, string fallback)
        {
            if (label != null)
            {
                label.Text = LocalizationText.Get(key, fallback);
            }
        }

        private static void SetButtonText(Button button, string key, string fallback)
        {
            if (button != null)
            {
                button.Text = LocalizationText.Get(key, fallback);
            }
        }

        private static void SetToggleText(CheckBox checkBox, string key, string fallback)
        {
            if (checkBox != null)
            {
                checkBox.Text = LocalizationText.Get(key, fallback);
            }
        }

        private static void Connect(Node node, StringName signal, Action<long> handler)
        {
            if (node == null)
            {
                return;
            }

            Callable callable = Callable.From(handler);
            if (!node.IsConnected(signal, callable))
            {
                node.Connect(signal, callable);
            }
        }

        private static void Connect(Node node, StringName signal, Action<bool> handler)
        {
            if (node == null || node.IsConnected(signal, Callable.From(handler)))
            {
                return;
            }

            node.Connect(signal, Callable.From(handler));
        }

        private static void Connect(Node node, StringName signal, Action handler)
        {
            if (node == null || node.IsConnected(signal, Callable.From(handler)))
            {
                return;
            }

            node.Connect(signal, Callable.From(handler));
        }

        private static void ConnectSlider(Slider slider, Action<double> handler)
        {
            if (slider == null || slider.IsConnected(Godot.Range.SignalName.ValueChanged, Callable.From(handler)))
            {
                return;
            }

            slider.Connect(Godot.Range.SignalName.ValueChanged, Callable.From(handler));
        }

        private static void DisconnectSlider(Slider slider, Action<double> handler)
        {
            if (slider == null || !slider.IsConnected(Godot.Range.SignalName.ValueChanged, Callable.From(handler)))
            {
                return;
            }

            slider.Disconnect(Godot.Range.SignalName.ValueChanged, Callable.From(handler));
        }
    }
}
