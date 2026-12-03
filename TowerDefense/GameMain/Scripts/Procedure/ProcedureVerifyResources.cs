using Shefu;
using Shefu.Event;
using Shefu.Fsm;
using Shefu.Procedure;
using Shefu.Runtime;

namespace Flower.Procedure
{
    /// <summary>
    /// 校验读写区资源流程：对读写区已有资源做 CRC 复核，坏文件由 L1 删除并回写本地清单。
    /// </summary>
    public class ProcedureVerifyResources : ProcedureBase
    {
        private bool verifyComplete;
        private bool verifySuccess;

        protected internal override void OnEnter(IFsm<IProcedureManager> procedureOwner)
        {
            base.OnEnter(procedureOwner);

            GameEntry.Event.Subscribe(HotUpdateRetryEventArgs.EventId, OnRetry);
            StartVerify();
        }

        protected internal override void OnLeave(IFsm<IProcedureManager> procedureOwner, bool isShutdown)
        {
            GameEntry.Event.Unsubscribe(HotUpdateRetryEventArgs.EventId, OnRetry);
            GameEntry.UI.CloseUpdateForm();

            base.OnLeave(procedureOwner, isShutdown);
        }

        protected internal override void OnUpdate(IFsm<IProcedureManager> procedureOwner, float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(procedureOwner, elapseSeconds, realElapseSeconds);

            if (!verifyComplete || !verifySuccess)
            {
                return;
            }

            ChangeState<ProcedureCheckResources>(procedureOwner);
        }

        private void StartVerify()
        {
            verifyComplete = false;
            verifySuccess = false;

            Log.Info("Verifying resources in read-write area...");
            GameEntry.Resource.VerifyResources(0, OnVerifyComplete);
        }

        private void OnVerifyComplete(bool result)
        {
            verifyComplete = true;
            verifySuccess = result;
            if (!result)
            {
                Fail("Resource verification failed; corrupted files could not be repaired.");
            }
            else
            {
                Log.Info("Resource verification complete.");
            }
        }

        private void OnRetry(object sender, GameEventArgs e)
        {
            Log.Info("Hot update retry requested: re-verifying resources.");
            GameEntry.UI.CloseUpdateForm();
            StartVerify();
        }

        private void Fail(string message)
        {
            Log.Error(message);
            GameEntry.UI.OpenUpdateForm(message);
        }
    }
}
