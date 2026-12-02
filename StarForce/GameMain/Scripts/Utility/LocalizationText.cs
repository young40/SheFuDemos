//------------------------------------------------------------
// Shefu L3 demo. Thin localization helper for UI forms.
//
// Upstream reads strings through GameEntry.Localization (the L2 component). Shefu's
// localization lives on the L1 ILocalizationManager (the dictionary is loaded by
// LocalizationComponent at startup), so forms go through this helper instead.
// A missing key falls back to the supplied default instead of upstream's "<NoKey>"
// marker, so a partially translated dictionary never leaks placeholders on screen.
//------------------------------------------------------------

using Shefu;
using Shefu.Localization;

namespace StarForce
{
    /// <summary>
    /// 本地化文本读取。
    /// </summary>
    public static class LocalizationText
    {
        /// <summary>
        /// 读取字典文本；键缺失或本地化未就绪时返回兜底文本。
        /// </summary>
        /// <param name="key">字典主键。</param>
        /// <param name="fallback">兜底文本。</param>
        public static string Get(string key, string fallback = null)
        {
            ILocalizationManager localizationManager = GameFrameworkEntry.GetModule<ILocalizationManager>();
            if (localizationManager == null || !localizationManager.HasRawString(key))
            {
                return fallback ?? key;
            }

            return localizationManager.GetString(key);
        }
    }
}
