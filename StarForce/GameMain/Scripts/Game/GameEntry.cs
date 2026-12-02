//------------------------------------------------------------
// Shefu L3 demo entry point.
//
// Drives the framework's main loop end-to-end. Here we wire the L2 runtime
// components (Event/UI/Entity/Scene/Sound) as children of this autoload node so they
// register with Shefu.Runtime.GameEntry and self-wire to their L1 managers, then build
// the StarForce procedure chain (Launch -> Splash -> InitResources -> Preload -> Menu -> ChangeScene -> Main) and
// start it. BaseComponent (autoload) pumps GameFrameworkEntry.Update each frame.
//------------------------------------------------------------

using Godot;
using Shefu;
using Shefu.Fsm;
using Shefu.Procedure;
using Shefu.Runtime;
using StarForce.Procedure;

namespace StarForce
{
    public partial class GameEntry : Node
    {
        public override void _EnterTree()
        {
            base._EnterTree();

            // 挂载 L2 运行期组件（对应 Unity 把各 *Component 拖到 GameEntry 物体上）。
            // 它们会自行注册进 Shefu.Runtime.GameEntry 并向各自的 L1 管理器接线。
            EventComponent eventComponent = new EventComponent();
            eventComponent.Name = "Event Component";
            AddChild(eventComponent);

            UIComponent uiComponent = new UIComponent();
            uiComponent.Name = "UI Component";
            AddChild(uiComponent);

            EntityComponent entityComponent = new EntityComponent();
            entityComponent.Name = "Entity Component";
            AddChild(entityComponent);

            // HP bars are driven from TargetableObject.ApplyDamage, so the component has
            // to be reachable through GameEntry before any entity can take damage.
            HPBarComponent hpBarComponent = new HPBarComponent();
            hpBarComponent.Name = "HP Bar Component";
            AddChild(hpBarComponent);

            SceneComponent sceneComponent = new SceneComponent();
            sceneComponent.Name = "Scene Component";
            AddChild(sceneComponent);

            SoundComponent soundComponent = new SoundComponent();
            soundComponent.Name = "Sound Component";
            AddChild(soundComponent);

            // 资源/配置/数据表/设置组件：InitResources 与后续 Preload 依赖它们。
            ResourceComponent resourceComponent = new ResourceComponent();
            resourceComponent.Name = "Resource Component";
            AddChild(resourceComponent);

            // ADR-0009 热更新（运行期接线 #6/#7）：挂载热更组件，启动流在 InitResources 之后
            // 应用 user://hotupdate/ 下较新的分片 PCK（dev 态由组件内部跳过）。
            HotUpdateComponent hotUpdateComponent = new HotUpdateComponent();
            hotUpdateComponent.Name = "Hot Update Component";
            AddChild(hotUpdateComponent);

            ConfigComponent configComponent = new ConfigComponent();
            configComponent.Name = "Config Component";
            AddChild(configComponent);

            DataTableComponent dataTableComponent = new DataTableComponent();
            dataTableComponent.Name = "Data Table Component";
            AddChild(dataTableComponent);

            SettingComponent settingComponent = new SettingComponent();
            settingComponent.Name = "Setting Component";
            AddChild(settingComponent);

            // L2 框架组件：Fsm / ObjectPool / ReferencePool / Network / WebRequest / Download / FileSystem。
            // 解析各自 L1 管理器并自注册进 GameEntry（对标上游 Builtin.cs 的 24 组件装配）。
            FsmComponent fsmComponent = new FsmComponent();
            fsmComponent.Name = "FSM Component";
            AddChild(fsmComponent);

            ObjectPoolComponent objectPoolComponent = new ObjectPoolComponent();
            objectPoolComponent.Name = "Object Pool Component";
            AddChild(objectPoolComponent);

            ReferencePoolComponent referencePoolComponent = new ReferencePoolComponent();
            referencePoolComponent.Name = "Reference Pool Component";
            AddChild(referencePoolComponent);

            NetworkComponent networkComponent = new NetworkComponent();
            networkComponent.Name = "Network Component";
            AddChild(networkComponent);

            WebRequestComponent webRequestComponent = new WebRequestComponent();
            webRequestComponent.Name = "Web Request Component";
            AddChild(webRequestComponent);

            DownloadComponent downloadComponent = new DownloadComponent();
            downloadComponent.Name = "Download Component";
            AddChild(downloadComponent);

            FileSystemComponent fileSystemComponent = new FileSystemComponent();
            fileSystemComponent.Name = "File System Component";
            AddChild(fileSystemComponent);

            // G1 内置数据 + M6 本地化（dev 态 res:// 直读，热更链按 D2 延后）。
            BuiltinDataComponent builtinDataComponent = new BuiltinDataComponent();
            builtinDataComponent.Name = "Builtin Data Component";
            AddChild(builtinDataComponent);

            LocalizationComponent localizationComponent = new LocalizationComponent();
            localizationComponent.Name = "Localization Component";
            AddChild(localizationComponent);

            // T47: mount the debugger overlay. F1 cycles 关闭 / 漂浮框 / 完整窗口.
            DebuggerComponent debuggerComponent = new DebuggerComponent();
            debuggerComponent.Name = "Debugger Component";
            AddChild(debuggerComponent);

            // L3 demo: register a custom debugger window (docs/DEBUGGER.md L3 deliverable).
            // Shows how to extend the debugger via the public IDebuggerWindow contract.
            ChangeLanguageWindow changeLanguageWindow = new ChangeLanguageWindow();
            debuggerComponent.RegisterDebuggerWindow("Other/Change Language", changeLanguageWindow);
        }

        public override void _Ready()
        {
            base._Ready();

            IProcedureManager procedureManager = GameFrameworkEntry.GetModule<IProcedureManager>();
            IFsmManager fsmManager = GameFrameworkEntry.GetModule<IFsmManager>();

            ProcedureBase[] procedures = new ProcedureBase[]
            {
                new ProcedureLaunch(),
                new ProcedureSplash(),
                new ProcedureInitResources(),
                new ProcedureHotUpdate(),
                new ProcedurePreload(),
                new ProcedureMenu(),
                new ProcedureChangeScene(),
                new ProcedureMain(),
            };

            procedureManager.Initialize(fsmManager, procedures);
            procedureManager.StartProcedure<ProcedureLaunch>();

            GD.Print("[Shefu Demo] GameEntry: procedure machine started (Launch -> Splash -> InitResources -> Preload -> Menu -> ChangeScene -> Main).");
        }
    }
}
