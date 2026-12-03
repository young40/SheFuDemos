using Shefu;
using Shefu.Event;
using Shefu.Fsm;
using Shefu.Procedure;
using Shefu.Resource;
using Shefu.Runtime;

namespace Flower.Procedure
{
    /// <summary>
    /// 下载远端版本列表流程：用 VersionInfo 的版本列表四元组（长度/哈希/压缩长度/压缩哈希）
    /// 驱动 L1 UpdateVersionList 下载、CRC 校验并解压落地到读写区。
    /// </summary>
    public class ProcedureUpdateVersion : ProcedureBase
    {
        private bool updateComplete;
        private bool updateSuccess;

        protected internal override void OnEnter(IFsm<IProcedureManager> procedureOwner)
        {
            base.OnEnter(procedureOwner);

            GameEntry.Event.Subscribe(HotUpdateRetryEventArgs.EventId, OnRetry);
            StartUpdate();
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

            if (!updateComplete || !updateSuccess)
            {
                return;
            }

            ChangeState<ProcedureVerifyResources>(procedureOwner);
        }

        private void StartUpdate()
        {
            updateComplete = false;
            updateSuccess = false;

            VersionInfo versionInfo = HotUpdateContext.VersionInfo;
            if (versionInfo == null)
            {
                Fail("Version info is missing; can not update version list.");
                return;
            }

            GameEntry.Resource.UpdatePrefixUri = versionInfo.UpdatePrefixUri;
            Log.Info("Updating version list from '{0}'...", versionInfo.UpdatePrefixUri);
            GameEntry.Resource.UpdateVersionList(
                versionInfo.VersionListLength,
                versionInfo.VersionListHashCode,
                versionInfo.VersionListZipLength,
                versionInfo.VersionListZipHashCode,
                new UpdateVersionListCallbacks(OnUpdateSuccess, OnUpdateFailure));
        }

        private void OnUpdateSuccess(string downloadPath, string downloadUri)
        {
            Log.Info("Version list updated from '{0}' to '{1}'.", downloadUri, downloadPath);
            updateComplete = true;
            updateSuccess = true;
        }

        private void OnUpdateFailure(string downloadUri, string errorMessage)
        {
            Fail(string.Format("Can not update version list from '{0}': {1}", downloadUri, errorMessage));
        }

        private void OnRetry(object sender, GameEventArgs e)
        {
            Log.Info("Hot update retry requested: re-updating version list.");
            GameEntry.UI.CloseUpdateForm();
            StartUpdate();
        }

        private void Fail(string message)
        {
            Log.Error("Update version failed: {0}", message);
            updateComplete = false;
            updateSuccess = false;
            GameEntry.UI.OpenUpdateForm(message);
        }
    }
}
