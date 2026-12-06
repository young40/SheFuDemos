//------------------------------------------------------------
// TowerDefense (Godot / Shefu). L3 hot-update settings.
//
// Updatable 模式（ADR-0009 方案 A）在导出包中启用；编辑器默认为
// Package 模式（不阻塞 F5 玩测），可用启动参数 -- --hot-update
// 在编辑器/headless 下端到端验证热更链路。
//------------------------------------------------------------

using Godot;

namespace Flower
{
    /// <summary>
    /// 热更新装配开关。
    /// </summary>
    public static class HotUpdateSettings
    {
        /// <summary>
        /// 是否以 Updatable 资源模式装配 ResourceComponent。
        /// </summary>
        public static readonly bool UseUpdatableMode = !OS.HasFeature("editor") || HasCmdlineFlag("--hot-update");

        /// <summary>
        /// 是否以"边下边玩"（UpdatableWhilePlaying）模式装配。
        /// 命令行加 -- --while-playing 启用（同时要求 Updatable 前提成立）。
        /// 对标 Unity L1：该模式下资源未就绪也允许加载，由 ResourceLoader 按需拉取。
        /// </summary>
        public static readonly bool UseWhilePlayingMode = HasCmdlineFlag("--while-playing");

        /// <summary>
        /// SetUpdatableMode 需要一个非空占位 URI；真实更新前缀在
        /// ProcedureCheckVersion 拿到 VersionInfo 后通过 UpdatePrefixUri 覆盖。
        /// </summary>
        public const string PlaceholderUpdatePrefixUri = "https://update.invalid/";

        private static bool HasCmdlineFlag(string flag)
        {
            foreach (string arg in OS.GetCmdlineUserArgs())
            {
                if (arg == flag)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
