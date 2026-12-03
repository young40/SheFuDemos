using System;
using System.Globalization;
using Godot;
using Shefu;
using Shefu.Event;
using Shefu.Fsm;
using Shefu.Procedure;
using Shefu.Resource;
using Shefu.Runtime;

namespace Flower.Procedure
{
    /// <summary>
    /// 检查版本流程：拉取服务器版本清单（BuildInfo.CheckVersionUrl，{0}=游戏版本），
    /// 解析出远端资源内部版本号与版本列表四元组，交给 L1 CheckVersionList 判定本地读写区是否需要更新。
    /// 失败时打开 UIUpdateResourceForm 并等待重试。
    /// </summary>
    public class ProcedureCheckVersion : ProcedureBase
    {
        private string requestUrl;
        private bool checkComplete;
        private bool checkSuccess;

        protected internal override void OnEnter(IFsm<IProcedureManager> procedureOwner)
        {
            base.OnEnter(procedureOwner);

            GameEntry.Event.Subscribe(WebRequestSuccessEventArgs.EventId, OnWebRequestSuccess);
            GameEntry.Event.Subscribe(WebRequestFailureEventArgs.EventId, OnWebRequestFailure);
            GameEntry.Event.Subscribe(HotUpdateRetryEventArgs.EventId, OnRetry);

            RequestVersion();
        }

        protected internal override void OnLeave(IFsm<IProcedureManager> procedureOwner, bool isShutdown)
        {
            GameEntry.Event.Unsubscribe(WebRequestSuccessEventArgs.EventId, OnWebRequestSuccess);
            GameEntry.Event.Unsubscribe(WebRequestFailureEventArgs.EventId, OnWebRequestFailure);
            GameEntry.Event.Unsubscribe(HotUpdateRetryEventArgs.EventId, OnRetry);
            GameEntry.UI.CloseUpdateForm();

            base.OnLeave(procedureOwner, isShutdown);
        }

        protected internal override void OnUpdate(IFsm<IProcedureManager> procedureOwner, float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(procedureOwner, elapseSeconds, realElapseSeconds);

            if (!checkComplete || !checkSuccess)
            {
                return;
            }

            if (HotUpdateContext.NeedUpdateVersionList)
            {
                ChangeState<ProcedureUpdateVersion>(procedureOwner);
            }
            else
            {
                Log.Info("Resource version list is up to date.");
                ChangeState<ProcedureVerifyResources>(procedureOwner);
            }
        }

        private void RequestVersion()
        {
            checkComplete = false;
            checkSuccess = false;

            BuildInfo buildInfo = GameEntry.BuiltinData.BuildInfo;
            if (string.IsNullOrEmpty(buildInfo.CheckVersionUrl))
            {
                Fail("CheckVersionUrl is not configured in BuildInfo.txt.");
                return;
            }

            requestUrl = string.Format(buildInfo.CheckVersionUrl, buildInfo.GameVersion);
            Log.Info("Checking version from '{0}'...", requestUrl);
            GameEntry.WebRequest.AddWebRequest(requestUrl);
        }

        private void OnWebRequestSuccess(object sender, GameEventArgs e)
        {
            WebRequestSuccessEventArgs args = e as WebRequestSuccessEventArgs;
            if (args == null || args.WebRequestUri != requestUrl)
            {
                return;
            }

            string text = System.Text.Encoding.UTF8.GetString(args.GetWebResponseBytes());
            VersionInfo versionInfo;
            string error;
            if (!TryParseVersionInfo(text, out versionInfo, out error))
            {
                Fail(error);
                return;
            }

            HotUpdateContext.VersionInfo = versionInfo;

            BuildInfo buildInfo = GameEntry.BuiltinData.BuildInfo;
            if (versionInfo.ForceUpdateGame
                && !string.IsNullOrEmpty(versionInfo.LatestGameVersion)
                && versionInfo.LatestGameVersion != buildInfo.GameVersion)
            {
                // 逻辑包不兼容：资源热更无法救回，提示换整包（R25：逻辑不做热更）。
                Fail(string.Format("A newer app version '{0}' is required. Update the game package.", versionInfo.LatestGameVersion));
                return;
            }

            CheckVersionListResult result = GameEntry.Resource.CheckVersionList(versionInfo.InternalResourceVersion);
            HotUpdateContext.NeedUpdateVersionList = result == CheckVersionListResult.NeedUpdate;
            Log.Info("Check version list complete, result={0}.", result.ToString());
            checkComplete = true;
            checkSuccess = true;
        }

        private void OnWebRequestFailure(object sender, GameEventArgs e)
        {
            WebRequestFailureEventArgs args = e as WebRequestFailureEventArgs;
            if (args == null || args.WebRequestUri != requestUrl)
            {
                return;
            }

            Fail(string.Format("Can not check version from '{0}': {1}", args.WebRequestUri, args.ErrorMessage));
        }

        private void OnRetry(object sender, GameEventArgs e)
        {
            Log.Info("Hot update retry requested: re-checking version.");
            GameEntry.UI.CloseUpdateForm();
            RequestVersion();
        }

        private void Fail(string message)
        {
            Log.Error("Check version failed: {0}", message);
            checkComplete = false;
            checkSuccess = false;
            GameEntry.UI.OpenUpdateForm(message);
        }

        /// <summary>
        /// 解析版本清单文本（tools/build_update_server.py 产出，一行一字段）：
        /// 1 LatestGameVersion / 2 LatestInternalGameVersion / 3 ForceUpdateGame /
        /// 4 LatestInternalResourceVersion / 5 UpdatePrefixUri /
        /// 6 VersionListLength / 7 VersionListHashCode / 8 VersionListCompressedLength / 9 VersionListCompressedHashCode。
        /// 哈希为 L1 CRC32 的有符号 int32 十进制。
        /// </summary>
        private static bool TryParseVersionInfo(string text, out VersionInfo versionInfo, out string error)
        {
            versionInfo = null;
            error = null;

            string[] lines = text.Replace("\r\n", "\n").Split('\n');
            if (lines.Length < 9)
            {
                error = string.Format("Version manifest has {0} lines, expected >= 9.", lines.Length);
                return false;
            }

            int internalGameVersion;
            int internalResourceVersion;
            int versionListLength;
            int versionListHashCode;
            int versionListCompressedLength;
            int versionListCompressedHashCode;
            if (!int.TryParse(lines[1].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out internalGameVersion)
                || !int.TryParse(lines[3].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out internalResourceVersion)
                || !int.TryParse(lines[5].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out versionListLength)
                || !int.TryParse(lines[6].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out versionListHashCode)
                || !int.TryParse(lines[7].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out versionListCompressedLength)
                || !int.TryParse(lines[8].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out versionListCompressedHashCode))
            {
                error = "Version manifest contains non-numeric fields.";
                return false;
            }

            bool forceUpdateGame;
            bool.TryParse(lines[2].Trim(), out forceUpdateGame);

            versionInfo = new VersionInfo
            {
                LatestGameVersion = lines[0].Trim(),
                InternalGameVersion = internalGameVersion,
                ForceUpdateGame = forceUpdateGame,
                InternalResourceVersion = internalResourceVersion,
                UpdatePrefixUri = lines[4].Trim(),
                VersionListLength = versionListLength,
                VersionListHashCode = versionListHashCode,
                VersionListZipLength = versionListCompressedLength,
                VersionListZipHashCode = versionListCompressedHashCode,
            };
            return true;
        }
    }
}
