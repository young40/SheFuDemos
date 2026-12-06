//------------------------------------------------------------
// TowerDefense (Godot / Shefu). L3 hot-update group probe.
//
// 仅在环境变量 TD_GROUP_PROBE=1 时启用；正常游戏零影响。
// 用途：headless 下端到端验证"按资源组分包下载"对标 Unity 原版行为：
//   1) 进入菜单后 dump 所有资源组的 Ready/Progress（对齐 Unity：组 0 ready、关卡组未 ready）
//   2) 对未就绪的关卡组调用 UpdateResources(group)（对齐 Unity 点击关卡卡片触发下载）
//   3) 下载完成回调里复查 Ready（对齐 Unity：下载完组就绪、可进关）
// 由 ProcedureMenu.OnEnter 末尾调用一次。
//------------------------------------------------------------

using System;
using Shefu;
using Shefu.Resource;

namespace Flower
{
    public static class GroupDownloadProbe
    {
        private const string EnvFlag = "TD_GROUP_PROBE";

        public static bool Enabled
        {
            get
            {
                string v = Environment.GetEnvironmentVariable(EnvFlag);
                return v == "1" || string.Equals(v, "true", StringComparison.OrdinalIgnoreCase);
            }
        }

        /// <summary>从 ProcedureMenu.OnEnter 调用；非探针模式立即返回。</summary>
        public static void Run(string[] levelGroupNames)
        {
            if (!Enabled)
            {
                return;
            }

            GDPrint("[GROUP-PROBE] === begin ===");
            GDPrint("[GROUP-PROBE] ResourceMode=" + GameEntry.Resource.ResourceMode);
            IResourceGroup[] all = GameEntry.Resource.GetAllResourceGroups();
            GDPrint("[GROUP-PROBE] resourceGroupCount=" + all.Length);
            foreach (IResourceGroup g in all)
            {
                GDPrint(string.Format("[GROUP-PROBE] group '{0}' Ready={1} Progress={2:P0} ReadyCount={3}/{4}",
                    g.Name, g.Ready, g.Progress, g.ReadyCount, g.TotalCount));
            }

            if (levelGroupNames == null || levelGroupNames.Length == 0)
            {
                GDPrint("[GROUP-PROBE] no level groups in Level.txt; nothing to download");
                GDPrint("[GROUP-PROBE] === end ===");
                return;
            }

            // 模拟 Unity 点击关卡卡片：对第一个未就绪组触发按需下载
            string target = null;
            foreach (string name in levelGroupNames)
            {
                IResourceGroup g = GameEntry.Resource.GetResourceGroup(name);
                if (g != null && !g.Ready)
                {
                    target = name;
                    break;
                }
            }

            if (target == null)
            {
                GDPrint("[GROUP-PROBE] all level groups ready (no download needed)");
                GDPrint("[GROUP-PROBE] === end ===");
                return;
            }

            GDPrint("[GROUP-PROBE] clicking level card -> UpdateResources('" + target + "')");
            GameEntry.Resource.UpdateResources(target, (group, result) =>
            {
                IResourceGroup after = GameEntry.Resource.GetResourceGroup(target);
                GDPrint(string.Format("[GROUP-PROBE] download complete group='{0}' result={1} Ready={2}",
                    target, result, after != null && after.Ready));
                GDPrint("[GROUP-PROBE] === end ===");
            });
        }

        private static void GDPrint(string msg)
        {
            Godot.GD.Print(msg);
        }
    }
}
