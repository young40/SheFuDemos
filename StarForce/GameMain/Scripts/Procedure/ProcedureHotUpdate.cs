//------------------------------------------------------------
// Shefu L3 demo (ADR-0009 #2/#6/#7). Inserted between
// ProcedureInitResources and ProcedurePreload. Applies locally
// available hot-update shard PCKs via HotUpdateComponent before
// the demo begins to load content. Dev/editor runs skip (handled
// inside HotUpdateComponent).
//
// NOTE: Verify-Pending — sandbox has no Godot GUI.
//------------------------------------------------------------

using Godot;
using Shefu.Fsm;
using Shefu.Procedure;
using Shefu.Runtime;

namespace StarForce.Procedure
{
    /// <summary>
    /// 热更新流程：在 InitResources 之后、Preload 之前，应用本地较新的分片 PCK。
    /// </summary>
    public class ProcedureHotUpdate : ProcedureBase
    {
        private bool m_ApplyDone;

        protected internal override void OnEnter(IFsm<IProcedureManager> procedureOwner)
        {
            base.OnEnter(procedureOwner);
            m_ApplyDone = false;
            GD.Print("[Shefu Demo] ProcedureHotUpdate.OnEnter");

            HotUpdateComponent hotUpdateComponent = Shefu.Runtime.GameEntry.GetComponent<HotUpdateComponent>();
            if (hotUpdateComponent != null)
            {
                hotUpdateComponent.ApplyLocalShards();
            }
            else
            {
                GD.Print("[Shefu Demo] HotUpdateComponent not mounted; skipping hot update.");
            }

            m_ApplyDone = true;
        }

        protected internal override void OnUpdate(IFsm<IProcedureManager> procedureOwner, float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(procedureOwner, elapseSeconds, realElapseSeconds);
            if (m_ApplyDone)
            {
                ChangeState<ProcedurePreload>(procedureOwner);
            }
        }
    }
}
