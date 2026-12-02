//------------------------------------------------------------
// Shefu L3 demo. StarForce procedure chain: Launch -> Splash -> InitResources ->
// Menu -> ChangeScene -> Main. The Splash shows the splash screen, then hands off
// to InitResources which loads the package version list before the menu opens.
// No real splash asset exists yet (lands with T31), so this is timer-driven.
//------------------------------------------------------------

using Godot;
using Shefu.Fsm;
using Shefu.Procedure;

namespace StarForce.Procedure
{
    /// <summary>
    /// 闪屏流程：展示闪屏后切入资源初始化流程。
    /// </summary>
    public class ProcedureSplash : ProcedureBase
    {
        private const float SplashDuration = 2f;
        private float m_Timer;

        protected internal override void OnEnter(IFsm<IProcedureManager> procedureOwner)
        {
            base.OnEnter(procedureOwner);
            m_Timer = 0f;
            GD.Print("[Shefu Demo] ProcedureSplash.OnEnter — showing splash");
        }

        protected internal override void OnUpdate(IFsm<IProcedureManager> procedureOwner, float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(procedureOwner, elapseSeconds, realElapseSeconds);
            m_Timer += elapseSeconds;
            if (m_Timer >= SplashDuration)
            {
                GD.Print("[Shefu Demo] ProcedureSplash.OnUpdate — timer elapsed, transitioning to ProcedureInitResources");
                ChangeState<ProcedureInitResources>(procedureOwner);
            }
        }

        protected internal override void OnLeave(IFsm<IProcedureManager> procedureOwner, bool isShutdown)
        {
            base.OnLeave(procedureOwner, isShutdown);
            GD.Print(string.Format("[Shefu Demo] ProcedureSplash.OnLeave (isShutdown={0})", isShutdown));
        }
    }
}
