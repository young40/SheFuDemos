//------------------------------------------------------------
// Shefu L3 demo. Custom debugger window example (docs/DEBUGGER.md L3 deliverable).
//
// Shows how to extend the debugger through the public IDebuggerWindow contract:
// a window that switches the demo language at runtime. It is registered under
// "Other/Change Language" from GameEntry. Implement the six IDebuggerWindow
// methods and be a Godot Control (the DebuggerComponent hosts any window that
// is a Control), and register it via DebuggerComponent.RegisterDebuggerWindow.

using Godot;
using Shefu;
using Shefu.Debugger;
using Shefu.Localization;

namespace StarForce
{
    /// <summary>
    /// 调试器自定义窗口示例：运行时切换 demo 语言。
    /// </summary>
    public sealed partial class ChangeLanguageWindow : VBoxContainer, IDebuggerWindow
    {
        private ILocalizationManager m_LocalizationManager = null;

        /// <summary>
        /// 初始化调试器窗口，构建语言切换按钮。
        /// </summary>
        /// <param name="args">初始化参数（未使用）。</param>
        public void Initialize(params object[] args)
        {
            m_LocalizationManager = GameFrameworkEntry.GetModule<ILocalizationManager>();

            AddLanguageButton("English", Language.English);
            AddLanguageButton("Chinese Simplified", Language.ChineseSimplified);
            AddLanguageButton("Chinese Traditional", Language.ChineseTraditional);
            AddLanguageButton("Japanese", Language.Japanese);
            AddLanguageButton("Korean", Language.Korean);
            AddLanguageButton("French", Language.French);
            AddLanguageButton("German", Language.German);
            AddLanguageButton("Spanish", Language.Spanish);
        }

        private void AddLanguageButton(string label, Language language)
        {
            Button button = new Button();
            button.Text = label;
            button.CustomMinimumSize = new Vector2(0f, 30f);
            button.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            button.Pressed += () =>
            {
                if (m_LocalizationManager != null)
                {
                    m_LocalizationManager.Language = language;
                }
            };

            AddChild(button);
        }

        /// <summary>
        /// 关闭调试器窗口（无状态需清理）。
        /// </summary>
        public void Shutdown()
        {
        }

        /// <summary>
        /// 进入窗口（静态按钮，无需处理）。
        /// </summary>
        public void OnEnter()
        {
        }

        /// <summary>
        /// 离开窗口（无需处理）。
        /// </summary>
        public void OnLeave()
        {
        }

        /// <summary>
        /// 窗口轮询（无需处理）。
        /// </summary>
        public void OnUpdate(float elapseSeconds, float realElapseSeconds)
        {
        }

        /// <summary>
        /// 窗口绘制（静态按钮，无需处理）。
        /// </summary>
        public void OnDraw()
        {
        }
    }
}
