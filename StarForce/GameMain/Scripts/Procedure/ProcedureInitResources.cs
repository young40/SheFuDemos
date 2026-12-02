//------------------------------------------------------------
// Shefu L3 demo. Port of StarForce's ProcedureInitResources (Package mode).
//
// Reads the package version list produced by tools/ResourceManifest (ADR-0005) so
// that name-based loading (entities, UI, data tables, audio, scenes) works for the
// rest of the flow. Hot-update procedures are intentionally skipped (R24).
//------------------------------------------------------------

using Godot;
using Shefu.Fsm;
using Shefu.Procedure;
using Shefu.Runtime;

namespace StarForce.Procedure
{
    /// <summary>
    /// 初始化资源流程：加载包内版本清单，使资源系统进入可用状态。
    /// </summary>
    public class ProcedureInitResources : ProcedureBase
    {
        private bool m_InitResourcesComplete;

        protected internal override void OnEnter(IFsm<IProcedureManager> procedureOwner)
        {
            base.OnEnter(procedureOwner);
            m_InitResourcesComplete = false;
            GD.Print("[Shefu Demo] ProcedureInitResources.OnEnter — loading GameFrameworkVersion.dat");

            ResourceComponent resourceComponent = Shefu.Runtime.GameEntry.GetComponent<ResourceComponent>();
            resourceComponent.InitResources(OnInitResourcesComplete);
        }

        protected internal override void OnUpdate(IFsm<IProcedureManager> procedureOwner, float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(procedureOwner, elapseSeconds, realElapseSeconds);
            if (!m_InitResourcesComplete)
            {
                return;
            }

            m_InitResourcesComplete = false;
            ChangeState<ProcedurePreload>(procedureOwner);
        }

        protected internal override void OnLeave(IFsm<IProcedureManager> procedureOwner, bool isShutdown)
        {
            base.OnLeave(procedureOwner, isShutdown);
            GD.Print("[Shefu Demo] ProcedureInitResources.OnLeave");
        }

        private void OnInitResourcesComplete()
        {
            m_InitResourcesComplete = true;
            GD.Print("[Shefu Demo] Resources initialized — package version list loaded.");
        }
    }
}
