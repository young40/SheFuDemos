//------------------------------------------------------------
// TowerDefense (Godot / Shefu). Asset name → Godot resource path.
// Port of Unity AssetUtility. Names match ADR-0005 (no res:// scheme
// except audio helpers that pass full res:// to SoundComponent).
//------------------------------------------------------------

using Shefu;

namespace Flower
{
    public static class AssetUtility
    {
        public static string GetConfigAsset(string assetName)
        {
            return Utility.Text.Format("GameMain/Configs/{0}.txt", assetName);
        }

        public static string GetDataTableAsset(string assetName)
        {
            return Utility.Text.Format("GameMain/DataTables/{0}.txt", assetName);
        }

        public static string GetDictionaryAsset(string assetName, string language)
        {
            return Utility.Text.Format("GameMain/Localization/{0}/Dictionaries/{1}.json", language, assetName);
        }

        public static string GetFontAsset(string assetName)
        {
            return Utility.Text.Format("GameMain/Fonts/{0}.ttf", assetName);
        }

        public static string GetSceneAsset(string assetName)
        {
            return Utility.Text.Format("GameMain/Scenes/{0}.tscn", assetName);
        }

        public static string GetMusicAsset(string assetName)
        {
            return Utility.Text.Format("res://GameMain/Music/{0}.wav", assetName);
        }

        public static string GetSoundAsset(string assetName)
        {
            return Utility.Text.Format("res://GameMain/Sounds/{0}.wav", assetName);
        }

        public static string GetEntityAsset(string assetName)
        {
            return Utility.Text.Format("GameMain/Entities/{0}.tscn", assetName);
        }

        public static string GetUIFormAsset(string assetName)
        {
            return Utility.Text.Format("GameMain/UI/UIForms/{0}.tscn", assetName);
        }

        public static string GetUISoundAsset(string assetName)
        {
            return Utility.Text.Format("res://GameMain/Sounds/UI/{0}.wav", assetName);
        }

        public static string GetItemAsset(string assetName)
        {
            return Utility.Text.Format("GameMain/Item/{0}.tscn", assetName);
        }
    }
}
