//------------------------------------------------------------
// TowerDefense (Godot / Shefu). L3 game entry autoload.
//
// Mounts Shefu L2 components as children so they register with
// Shefu.Runtime.GameEntry, then starts the procedure chain.
// Mirrors Unity GameEntry.Builtin + GameEntry.Custom component wiring.
//------------------------------------------------------------

using Godot;
using Shefu.Runtime;
using Flower.Data;
using Flower.Procedure;

namespace Flower
{
    /// <summary>
    /// 游戏入口（autoload）。
    /// </summary>
    public partial class GameEntry : Node
    {
        public static GameEntry Instance { get; private set; }

        // ---- Builtin (Shefu L2) ----
        public static Shefu.Runtime.BaseComponent Base => Shefu.Runtime.GameEntry.GetComponent<Shefu.Runtime.BaseComponent>();
        public static Shefu.Runtime.ConfigComponent Config => Shefu.Runtime.GameEntry.GetComponent<Shefu.Runtime.ConfigComponent>();
        public static Shefu.Runtime.DataTableComponent DataTable => Shefu.Runtime.GameEntry.GetComponent<Shefu.Runtime.DataTableComponent>();
        public static Shefu.Runtime.DebuggerComponent Debugger => Shefu.Runtime.GameEntry.GetComponent<Shefu.Runtime.DebuggerComponent>();
        public static Shefu.Runtime.DownloadComponent Download => Shefu.Runtime.GameEntry.GetComponent<Shefu.Runtime.DownloadComponent>();
        public static Shefu.Runtime.EntityComponent Entity => Shefu.Runtime.GameEntry.GetComponent<Shefu.Runtime.EntityComponent>();
        public static Shefu.Runtime.EventComponent Event => Shefu.Runtime.GameEntry.GetComponent<Shefu.Runtime.EventComponent>();
        public static Shefu.Runtime.FileSystemComponent FileSystem => Shefu.Runtime.GameEntry.GetComponent<Shefu.Runtime.FileSystemComponent>();
        public static Shefu.Runtime.HotUpdateComponent HotUpdate => Shefu.Runtime.GameEntry.GetComponent<Shefu.Runtime.HotUpdateComponent>();
        public static Shefu.Runtime.FsmComponent Fsm => Shefu.Runtime.GameEntry.GetComponent<Shefu.Runtime.FsmComponent>();
        public static Shefu.Runtime.LocalizationComponent Localization => Shefu.Runtime.GameEntry.GetComponent<Shefu.Runtime.LocalizationComponent>();
        public static Shefu.Runtime.NetworkComponent Network => Shefu.Runtime.GameEntry.GetComponent<Shefu.Runtime.NetworkComponent>();
        public static Shefu.Runtime.ObjectPoolComponent ObjectPool => Shefu.Runtime.GameEntry.GetComponent<Shefu.Runtime.ObjectPoolComponent>();
        public static Shefu.Runtime.ResourceComponent Resource => Shefu.Runtime.GameEntry.GetComponent<Shefu.Runtime.ResourceComponent>();
        public static Shefu.Runtime.SceneComponent Scene => Shefu.Runtime.GameEntry.GetComponent<Shefu.Runtime.SceneComponent>();
        public static Shefu.Runtime.SettingComponent Setting => Shefu.Runtime.GameEntry.GetComponent<Shefu.Runtime.SettingComponent>();
        public static Shefu.Runtime.SoundComponent Sound => Shefu.Runtime.GameEntry.GetComponent<Shefu.Runtime.SoundComponent>();
        public static Shefu.Runtime.UIComponent UI => Shefu.Runtime.GameEntry.GetComponent<Shefu.Runtime.UIComponent>();
        public static Shefu.Runtime.WebRequestComponent WebRequest => Shefu.Runtime.GameEntry.GetComponent<Shefu.Runtime.WebRequestComponent>();

        // ---- Custom ----
        public static BuiltinDataComponent BuiltinData { get; private set; }
        public static DataComponent Data { get; private set; }

        public override void _EnterTree()
        {
            Instance = this;

            AddComponent(new Shefu.Runtime.EventComponent(), "Event Component");
            AddComponent(new Shefu.Runtime.UIComponent(), "UI Component");
            AddComponent(new Shefu.Runtime.EntityComponent(), "Entity Component");
            AddComponent(new Shefu.Runtime.SceneComponent(), "Scene Component");
            AddComponent(new Shefu.Runtime.SoundComponent(), "Sound Component");
            Shefu.Runtime.ResourceComponent resourceComponent = new Shefu.Runtime.ResourceComponent();
            if (HotUpdateSettings.UseWhilePlayingMode)
            {
                // 边下边玩（对标 Unity L1 UpdatableWhilePlaying）：资源未就绪也允许加载，
                // 由 ResourceLoader 在使用点按需拉取。仍走版本检查链获取更新前缀。
                resourceComponent.SetUpdatableWhilePlayingMode(HotUpdateSettings.PlaceholderUpdatePrefixUri);
            }
            else if (HotUpdateSettings.UseUpdatableMode)
            {
                // 热更模式必须在入树前声明（资源模式一次性）；真实更新前缀由
                // ProcedureCheckVersion 拿到 VersionInfo 后覆盖（占位值见 HotUpdateSettings）。
                resourceComponent.SetUpdatableMode(HotUpdateSettings.PlaceholderUpdatePrefixUri);
            }
            AddComponent(resourceComponent, "Resource Component");
            AddComponent(new Shefu.Runtime.ConfigComponent(), "Config Component");
            AddComponent(new Shefu.Runtime.DataTableComponent(), "Data Table Component");
            AddComponent(new Shefu.Runtime.SettingComponent(), "Setting Component");
            AddComponent(new Shefu.Runtime.LocalizationComponent(), "Localization Component");
            AddComponent(new Shefu.Runtime.FsmComponent(), "FSM Component");
            AddComponent(new Shefu.Runtime.ObjectPoolComponent(), "Object Pool Component");
            AddComponent(new Shefu.Runtime.ReferencePoolComponent(), "Reference Pool Component");
            AddComponent(new Shefu.Runtime.NetworkComponent(), "Network Component");
            AddComponent(new Shefu.Runtime.WebRequestComponent(), "Web Request Component");
            AddComponent(new Shefu.Runtime.DownloadComponent(), "Download Component");
            AddComponent(new Shefu.Runtime.FileSystemComponent(), "File System Component");
            AddComponent(new Shefu.Runtime.HotUpdateComponent(), "Hot Update Component");
            AddComponent(new Shefu.Runtime.DebuggerComponent(), "Debugger Component");

            BuiltinData = new BuiltinDataComponent();
            AddComponent(BuiltinData, "Builtin Data Component");

            Data = new DataComponent();
            AddComponent(Data, "Data Component");

            // Optional headless smoke driver (-- --smoke-level=N).
            AddChild(new SmokeLevelDriver { Name = "SmokeLevelDriver" });
            AddChild(new ScreenshotDriver { Name = "ScreenshotDriver" });
            AddChild(new MenuParticleFrameCapture { Name = "MenuParticleFrameCapture" });
            AddChild(new HpBarDemoCapture { Name = "HpBarDemoCapture" });
        }

        public override void _Ready()
        {
            base._Ready();

            // Hide the Shefu debugger overlay by default (FPS chip pollutes
            // UI-parity captures; enable via Debugger.ActiveWindow when needed).
            Debugger.ActiveWindowType = Shefu.Runtime.DebuggerActiveWindowType.AlwaysClose;
            Debugger.ActiveWindow = false;

            Shefu.Procedure.IProcedureManager procedureManager = Shefu.GameFrameworkEntry.GetModule<Shefu.Procedure.IProcedureManager>();
            Shefu.Fsm.IFsmManager fsmManager = Shefu.GameFrameworkEntry.GetModule<Shefu.Fsm.IFsmManager>();

            Shefu.Procedure.ProcedureBase[] procedures = new Shefu.Procedure.ProcedureBase[]
            {
                new ProcedureLaunch(),
                new ProcedureSplash(),
                new ProcedureCheckVersion(),
                new ProcedureUpdateVersion(),
                new ProcedureVerifyResources(),
                new ProcedureCheckResources(),
                new ProcedureUpdateResources(),
                new ProcedurePreload(),
                new ProcedureMenu(),
                new ProcedureChangeScene(),
                new ProcedureLevel(),
            };

            procedureManager.Initialize(fsmManager, procedures);
            procedureManager.StartProcedure<ProcedureLaunch>();

            GD.Print("[TowerDefense] GameEntry: procedure machine started.");
        }

        private void AddComponent(Node component, string name)
        {
            component.Name = name;
            AddChild(component);
        }
    }
}
