using Shefu;
using Shefu.Fsm;
using Shefu.Procedure;
using Shefu.Runtime;

namespace Flower.Procedure
{
    /// <summary>
    /// 资源差异比对流程：本地读写区 vs 远端版本列表，得到待更新资源数量。
    /// </summary>
    public class ProcedureCheckResources : ProcedureBase
    {
        private bool checkComplete;

        protected internal override void OnEnter(IFsm<IProcedureManager> procedureOwner)
        {
            base.OnEnter(procedureOwner);

            checkComplete = false;

            Log.Info("Checking resources...");
            GameEntry.Resource.CheckResources(false, OnCheckComplete);
        }

        protected internal override void OnUpdate(IFsm<IProcedureManager> procedureOwner, float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(procedureOwner, elapseSeconds, realElapseSeconds);

            if (!checkComplete)
            {
                return;
            }

            if (HotUpdateContext.UpdateCount > 0)
            {
                ChangeState<ProcedureUpdateResources>(procedureOwner);
            }
            else
            {
                Log.Info("All resources are ready.");
                ChangeState<ProcedurePreload>(procedureOwner);
            }
        }

        private void OnCheckComplete(int movedCount, int removedCount, int updateCount, long updateTotalLength, long updateTotalCompressedLength)
        {
            HotUpdateContext.UpdateCount = updateCount;
            checkComplete = true;

            Log.Info("Check resources complete: moved={0}, removed={1}, update={2}, totalLength={3}, compressedLength={4}",
                movedCount.ToString(), removedCount.ToString(), updateCount.ToString(), updateTotalLength.ToString(), updateTotalCompressedLength.ToString());
        }
    }
}
