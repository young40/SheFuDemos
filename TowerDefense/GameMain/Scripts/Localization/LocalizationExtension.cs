using Godot;
using Shefu;
using Shefu.Localization;

namespace Flower
{
    /// <summary>
    /// 本地化扩展：LocalizationComponent 的 GetString 包装（缺 key 时回退原文）。
    /// </summary>
    public static class LocalizationExtension
    {
        public static string GetString(this Shefu.Runtime.LocalizationComponent localizationComponent, string key)
        {
            return GetString(key);
        }

        public static string GetString(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return string.Empty;
            }

            ILocalizationManager localizationManager = GameFrameworkEntry.GetModule<ILocalizationManager>();
            if (localizationManager != null && localizationManager.DictionaryCount > 0
                && localizationManager.HasRawString(key))
            {
                return localizationManager.GetString(key);
            }

            return Fallback(key);
        }

        /// <summary>
        /// Keys missing from the Unity dictionary (and common UI labels).
        /// </summary>
        private static string Fallback(string key)
        {
            return key switch
            {
                "TOWER DEFENSE" => "塔防",
                "LEVEL SELECT" => "选择关卡",
                "OPTIONS" => "设置",
                "QUIT" => "退出",
                "MAIN MENU" => "主菜单",
                "START WAVE" => "开始",
                "WAVE" => "波次",
                "Pause" => "暂停",
                "Resume" => "继续",
                "RESTART" => "重开",
                "UPGRADE" => "升级",
                "SELL" => "出售",
                "Confirm" => "确定",
                "Cancel" => "取消",
                "Max Level" => "已满级",
                "PLAY" => "开始游戏",
                "Energy" => "能量",
                "HP" => "血量",
                _ => key,
            };
        }

        public static bool HasString(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return false;
            }

            ILocalizationManager localizationManager = GameFrameworkEntry.GetModule<ILocalizationManager>();
            return localizationManager != null && localizationManager.HasRawString(key);
        }
    }
}
