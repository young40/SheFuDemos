using Godot;
using Shefu;
using Shefu.Fsm;
using Shefu.Localization;
using Shefu.Procedure;
using Shefu.Runtime;

namespace Flower.Procedure
{
    /// <summary>
    /// 启动流程。
    /// </summary>
    public class ProcedureLaunch : ProcedureBase
    {
        private const string DictionaryPath = "GameMain/Localization/DefaultLanguage.xml";

        protected internal override void OnEnter(IFsm<IProcedureManager> procedureOwner)
        {
            base.OnEnter(procedureOwner);
            GD.Print("[TowerDefense] ProcedureLaunch.OnEnter");

            GameEntry.BuiltinData.InitBuildInfo();
            InitLanguageSettings();
            GameEntry.BuiltinData.InitDefaultDictionary();

            ChangeState<ProcedureSplash>(procedureOwner);
        }

        private void InitLanguageSettings()
        {
            // Demo parity: default Simplified Chinese unless player already chose another language.
            string languageName = GameEntry.Setting.GetString(Constant.Setting.Language, Language.ChineseSimplified.ToString());
            Language language;
            if (!System.Enum.TryParse(languageName, out language)
                || (language != Language.English
                    && language != Language.ChineseSimplified
                    && language != Language.ChineseTraditional))
            {
                language = Language.ChineseSimplified;
            }

            GameEntry.Setting.SetString(Constant.Setting.Language, language.ToString());
            ILocalizationManager localizationManager = Shefu.GameFrameworkEntry.GetModule<ILocalizationManager>();
            localizationManager.Language = language;

            // LocalizationComponent parses DefaultLanguage.xml in _Ready with Language=English
            // (set in its _EnterTree). Re-parse after applying the saved language so Chinese
            // keys overlay English; otherwise GetString always returns the English baseline.
            ReloadDictionary(localizationManager);
            Log.Info("Init language settings complete, current language is '{0}'.", language.ToString());
        }

        private static void ReloadDictionary(ILocalizationManager localizationManager)
        {
            if (localizationManager == null)
            {
                return;
            }

            if (!StorageUtility.FileExists(DictionaryPath))
            {
                Log.Warning("Localization dictionary missing at {0}", DictionaryPath);
                return;
            }

            string dictionaryText = StorageUtility.ReadAllTextOverridable(DictionaryPath);
            if (string.IsNullOrEmpty(dictionaryText))
            {
                return;
            }

            bool ok = Shefu.Runtime.XmlLocalizationHelper.ParseDictionary(localizationManager, dictionaryText);
            Log.Info("Localization dictionary reload ok={0}, keys={1}", ok.ToString(), localizationManager.DictionaryCount.ToString());
        }
    }
}
