using System.Collections.Generic;
using Godot;
using Shefu;
using Shefu.Event;
using Shefu.Fsm;
using Shefu.Procedure;
using Shefu.Runtime;

namespace Flower.Procedure
{
    /// <summary>
    /// 资源下载更新流程：驱动 L1 UpdateResources 逐资源下载到读写区，
    /// 用 ResourceUpdate* 事件刷新 UIDownloadForm 的进度与速度；
    /// 全部结束后按失败集合决定进入 Preload 还是等待重试。
    /// </summary>
    public class ProcedureUpdateResources : ProcedureBase
    {
        private readonly HashSet<string> resourceNames = new HashSet<string>();
        private readonly Dictionary<string, int> currentLengths = new Dictionary<string, int>();
        private readonly HashSet<string> failedNames = new HashSet<string>();

        private long totalLength;
        private double lastCompletedLength;
        private ulong lastSampleUsec;
        private float currentSpeedKbPerSec;

        private bool updateComplete;
        private bool updateSuccess;
        private bool retryRequested;

        protected internal override void OnEnter(IFsm<IProcedureManager> procedureOwner)
        {
            base.OnEnter(procedureOwner);

            GameEntry.Event.Subscribe(ResourceUpdateStartEventArgs.EventId, OnResourceUpdateStart);
            GameEntry.Event.Subscribe(ResourceUpdateChangedEventArgs.EventId, OnResourceUpdateChanged);
            GameEntry.Event.Subscribe(ResourceUpdateSuccessEventArgs.EventId, OnResourceUpdateSuccess);
            GameEntry.Event.Subscribe(ResourceUpdateFailureEventArgs.EventId, OnResourceUpdateFailure);
            GameEntry.Event.Subscribe(HotUpdateRetryEventArgs.EventId, OnRetry);

            GameEntry.UI.OpenDownloadForm();
            StartUpdate();
        }

        protected internal override void OnLeave(IFsm<IProcedureManager> procedureOwner, bool isShutdown)
        {
            GameEntry.Event.Unsubscribe(ResourceUpdateStartEventArgs.EventId, OnResourceUpdateStart);
            GameEntry.Event.Unsubscribe(ResourceUpdateChangedEventArgs.EventId, OnResourceUpdateChanged);
            GameEntry.Event.Unsubscribe(ResourceUpdateSuccessEventArgs.EventId, OnResourceUpdateSuccess);
            GameEntry.Event.Unsubscribe(ResourceUpdateFailureEventArgs.EventId, OnResourceUpdateFailure);
            GameEntry.Event.Unsubscribe(HotUpdateRetryEventArgs.EventId, OnRetry);

            GameEntry.UI.CloseDownloadForm();
            GameEntry.UI.CloseUpdateForm();

            base.OnLeave(procedureOwner, isShutdown);
        }

        protected internal override void OnUpdate(IFsm<IProcedureManager> procedureOwner, float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(procedureOwner, elapseSeconds, realElapseSeconds);

            UpdateSpeedSample();

            if (!updateComplete)
            {
                return;
            }

            if (updateSuccess)
            {
                ChangeState<ProcedurePreload>(procedureOwner);
                return;
            }

            // 有失败资源：不盲目重试（读写区可能仍缺件），回差异比对重新收敛。
            // 用户点重试前保持停留在本流程并展示失败界面。
            if (retryRequested)
            {
                retryRequested = false;
                GameEntry.UI.CloseUpdateForm();
                ChangeState<ProcedureCheckResources>(procedureOwner);
            }
        }

        private void StartUpdate()
        {
            updateComplete = false;
            updateSuccess = false;
            resourceNames.Clear();
            currentLengths.Clear();
            failedNames.Clear();
            totalLength = 0L;
            lastCompletedLength = 0d;
            lastSampleUsec = Time.GetTicksUsec();
            currentSpeedKbPerSec = 0f;

            Log.Info("Updating resources, {0} to download...", HotUpdateContext.UpdateCount);

            // 对标 Unity 原版 ProcedureUpdateResources：启动期只更新基础包组 "0"，
            // 关卡组（1~5）留到玩家点击关卡卡片时按需下载。
            // 注意 L1 会把所有资源同时放进空名默认组，故不能用无参 UpdateResources()（那会全量下载）。
            // 若清单未配置组 "0"（兼容旧的无分组热更），回退到全量更新。
            if (GameEntry.Resource.HasResourceGroup(BaseResourceGroup))
            {
                Log.Info("Updating base resource group '{0}' only (level groups are on-demand).", BaseResourceGroup);
                GameEntry.Resource.UpdateResources(BaseResourceGroup, OnUpdateComplete);
            }
            else
            {
                Log.Warning("Resource group '{0}' not found; falling back to full update.", BaseResourceGroup);
                GameEntry.Resource.UpdateResources(OnUpdateComplete);
            }
        }

        private const string BaseResourceGroup = "0";

        private void OnUpdateComplete(Shefu.Resource.IResourceGroup resourceGroup, bool result)
        {
            updateComplete = true;
            updateSuccess = result && failedNames.Count == 0;
            if (!updateSuccess)
            {
                ShowFailure(string.Format("Failed to update {0} resource(s){1}. Check your connection / server, then retry.",
                    failedNames.Count,
                    result ? string.Empty : " (updater reported failure)"));
            }
            else
            {
                Log.Info("All resource updates are complete.");
            }
        }

        private void OnResourceUpdateStart(object sender, GameEventArgs e)
        {
            ResourceUpdateStartEventArgs args = e as ResourceUpdateStartEventArgs;
            if (args == null)
            {
                return;
            }

            if (resourceNames.Add(args.Name))
            {
                totalLength += args.CompressedLength;
            }

            currentLengths[args.Name] = args.CurrentLength;
            ShowProgress();
        }

        private void OnResourceUpdateChanged(object sender, GameEventArgs e)
        {
            ResourceUpdateChangedEventArgs args = e as ResourceUpdateChangedEventArgs;
            if (args == null)
            {
                return;
            }

            currentLengths[args.Name] = args.CurrentLength;
            ShowProgress();
        }

        private void OnResourceUpdateSuccess(object sender, GameEventArgs e)
        {
            ResourceUpdateSuccessEventArgs args = e as ResourceUpdateSuccessEventArgs;
            if (args == null)
            {
                return;
            }

            currentLengths[args.Name] = args.CompressedLength;
            Log.Info("Resource '{0}' updated, length={1}.", args.Name, args.Length.ToString());
            ShowProgress();
        }

        private void OnResourceUpdateFailure(object sender, GameEventArgs e)
        {
            ResourceUpdateFailureEventArgs args = e as ResourceUpdateFailureEventArgs;
            if (args == null)
            {
                return;
            }

            // L1 内部自动重试（UpdateRetryCount 次）；事件每轮失败都会到达。
            if (args.RetryCount < args.TotalRetryCount)
            {
                Log.Warning("Resource '{0}' update failed (retry {1}/{2}): {3}",
                    args.Name, args.RetryCount.ToString(), args.TotalRetryCount.ToString(), args.ErrorMessage);
                return;
            }

            failedNames.Add(args.Name);
            Log.Error("Resource '{0}' update failed after {1} retries: {2}", args.Name, args.TotalRetryCount.ToString(), args.ErrorMessage);
        }

        private void OnRetry(object sender, GameEventArgs e)
        {
            retryRequested = true;
        }

        private void ShowProgress()
        {
            long completed = 0L;
            foreach (KeyValuePair<string, int> pair in currentLengths)
            {
                completed += pair.Value;
            }

            float progress = totalLength > 0L ? Mathf.Clamp((float)((double)completed / totalLength), 0f, 1f) : 1f;
            UIDownloadForm form = GameEntry.UI.GetDownloadForm();
            if (form != null)
            {
                form.SetProgress(progress, currentSpeedKbPerSec);
            }
        }

        private void UpdateSpeedSample()
        {
            long completed = 0L;
            foreach (KeyValuePair<string, int> pair in currentLengths)
            {
                completed += pair.Value;
            }

            ulong nowUsec = Time.GetTicksUsec();
            double elapsedSec = (nowUsec - lastSampleUsec) / 1_000_000.0;
            if (elapsedSec < 0.5)
            {
                return;
            }

            currentSpeedKbPerSec = (float)((completed - lastCompletedLength) / 1024.0 / elapsedSec);
            lastCompletedLength = completed;
            lastSampleUsec = nowUsec;
        }

        private void ShowFailure(string message)
        {
            Log.Error(message);
            GameEntry.UI.OpenUpdateForm(message);
        }
    }
}
