//------------------------------------------------------------
// TowerDefense (Godot / Shefu). L3 hot-update context.
// 热更流程链（CheckVersion → UpdateVersion → Verify → Check → Update）
// 各步骤之间共享的上下文。启动期一次性顺序执行，故用静态持有。
//------------------------------------------------------------

namespace Flower
{
    /// <summary>
    /// 热更新流程上下文。
    /// </summary>
    public static class HotUpdateContext
    {
        /// <summary>
        /// ProcedureCheckVersion 拉取并解析的服务器版本信息。
        /// </summary>
        public static VersionInfo VersionInfo;

        /// <summary>
        /// CheckVersionList 结果：本地读写区清单落后，需要下载远端版本列表。
        /// </summary>
        public static bool NeedUpdateVersionList;

        /// <summary>
        /// CheckResources 差异比对得到的待更新资源数量。
        /// </summary>
        public static int UpdateCount;
    }
}
