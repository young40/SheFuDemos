//------------------------------------------------------------
// Shefu L3 demo. Port of StarForce's AboutForm logic.
// Scrolls the credits (game name / version / description / website) bottom-to-top in
// a loop, switches to the "about" music while it is open and restores the menu music
// when it closes — same behaviour as upstream AboutForm.
//------------------------------------------------------------

using Godot;
using Shefu.Runtime;

namespace StarForce.UI
{
    /// <summary>
    /// 关于界面逻辑。
    /// </summary>
    [GlobalClass]
    public partial class UIFormAboutLogic : UIFormLogic
    {
        private const float ScrollSpeed = 60f;
        private const float MaskHeight = 980f;

        private Control m_Content;
        private Label m_TitleLabel;
        private Label m_VersionLabel;
        private Label m_DescriptionLabel;
        private Label m_IntroductionLabel;
        private Label m_SummaryLabel;
        private Label m_WebsiteLabel;
        private Label m_CreditsLabel;
        private Button m_ReturnButton;

        private float m_ScrollPosition = MaskHeight;
        private float m_ContentHeight = 0f;

        public override void OnInit(object userData)
        {
            base.OnInit(userData);

            m_Content = GetNodeOrNull<Control>("ContentMask/Content");
            m_TitleLabel = GetNodeOrNull<Label>("ContentMask/Content/TitleLabel");
            m_VersionLabel = GetNodeOrNull<Label>("ContentMask/Content/VersionLabel");
            m_DescriptionLabel = GetNodeOrNull<Label>("ContentMask/Content/DescriptionLabel");
            m_IntroductionLabel = GetNodeOrNull<Label>("ContentMask/Content/IntroductionLabel");
            m_SummaryLabel = GetNodeOrNull<Label>("ContentMask/Content/SummaryLabel");
            m_WebsiteLabel = GetNodeOrNull<Label>("ContentMask/Content/WebsiteLabel");
            m_CreditsLabel = GetNodeOrNull<Label>("ContentMask/Content/CreditsLabel");
            m_ReturnButton = GetNodeOrNull<Button>("ReturnButton");

            if (m_ReturnButton != null && !m_ReturnButton.IsConnected(BaseButton.SignalName.Pressed, Callable.From(OnReturnButtonClick)))
            {
                m_ReturnButton.Pressed += OnReturnButtonClick;
            }
        }

        public override void OnOpen(object userData)
        {
            base.OnOpen(userData);

            RefreshContent();
            m_ScrollPosition = MaskHeight;
            m_ContentHeight = 0f;
            ApplyScrollPosition();

            // 换个音乐（Music 表 Id=3 = 关于音乐）。
            SoundComponent soundComponent = Shefu.Runtime.GameEntry.GetComponent<SoundComponent>();
            if (soundComponent != null)
            {
                SoundExtension.PlayMusic(soundComponent, Constant.MusicId.About);
            }

            GD.Print(string.Format("[Shefu Demo] UIFormAbout.OnOpen (serialId={0})", SerialId));
        }

        public override void OnClose(bool isShutdown, object userData)
        {
            // 还原音乐（Music 表 Id=1 = 菜单音乐）。
            SoundComponent soundComponent = Shefu.Runtime.GameEntry.GetComponent<SoundComponent>();
            if (soundComponent != null)
            {
                SoundExtension.PlayMusic(soundComponent, Constant.MusicId.Menu);
            }

            base.OnClose(isShutdown, userData);
        }

        public override void OnUpdate(float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(elapseSeconds, realElapseSeconds);

            if (m_Content == null)
            {
                return;
            }

            // 首帧之后容器尺寸才计算完成，取一次内容高度用于循环。
            if (m_ContentHeight <= 0f)
            {
                m_ContentHeight = m_Content.Size.Y;
            }

            m_ScrollPosition -= ScrollSpeed * realElapseSeconds;
            if (m_ContentHeight > 0f && m_ScrollPosition < -m_ContentHeight)
            {
                m_ScrollPosition = MaskHeight;
            }

            ApplyScrollPosition();
        }

        private void ApplyScrollPosition()
        {
            if (m_Content != null)
            {
                m_Content.Position = new Vector2(m_Content.Position.X, m_ScrollPosition);
            }
        }

        private void RefreshContent()
        {
            SetText(m_TitleLabel, LocalizationText.Get("Game.Name", "STAR FORCE"));
            SetText(m_VersionLabel, GetVersionText());
            SetText(m_DescriptionLabel, LocalizationText.Get("Game.Description", "Game Framework Demo Program"));
            SetText(m_IntroductionLabel, LocalizationText.Get("Game.Introduction", "Use the mouse to move and shoot."));
            SetText(m_SummaryLabel, LocalizationText.Get("Game.Summary", "Shoot asteroids and survive."));
            SetText(m_WebsiteLabel, LocalizationText.Get("Game.Website", "https://gameframework.cn/"));
            SetText(m_CreditsLabel, "Powered by Shefu Game Framework for Godot");

            if (m_ReturnButton != null)
            {
                m_ReturnButton.Text = LocalizationText.Get("About.ReturnButton", "Return");
            }
        }

        private static string GetVersionText()
        {
            ConfigComponent configComponent = Shefu.Runtime.GameEntry.GetComponent<ConfigComponent>();
            string version = configComponent != null ? configComponent.GetString("Game.Version", "1.0.0") : "1.0.0";
            return "Version " + version;
        }

        private static void SetText(Label label, string text)
        {
            if (label != null)
            {
                label.Text = text;
            }
        }

        private void OnReturnButtonClick()
        {
            UIExtension.PlayClickSound();
            Close();
        }
    }
}
