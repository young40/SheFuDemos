namespace Flower
{
    public static partial class Constant
    {
        public static class AssetPriority
        {
            public const int ConfigAsset = 100;
            public const int DataTableAsset = 100;
            public const int DictionaryAsset = 100;
            public const int FontAsset = 50;
            public const int MusicAsset = 20;
            public const int SceneAsset = 0;
            public const int SoundAsset = 30;
            public const int UIFormAsset = 50;
            public const int UISoundAsset = 30;
            public const int ItemAsset = 70;
            public const int EntityAsset = 60;
        }

        public static class Setting
        {
            public const string Language = "Setting.Language";
            public const string QualityLevel = "Setting.QualityLevel";
            public const string SoundGroupMuted = "Setting.{0}Muted";
            public const string SoundGroupVolume = "Setting.{0}Volume";
            public const string MusicMuted = "Setting.MusicMuted";
            public const string MusicVolume = "Setting.MusicVolume";
            public const string SoundMuted = "Setting.SoundMuted";
            public const string SoundVolume = "Setting.SoundVolume";
            public const string UISoundMuted = "Setting.UISoundMuted";
            public const string UISoundVolume = "Setting.UISoundVolume";
            public const string LevelStarRecord = "Setting.Level{0}LevelStarRecord";
        }

        public static class ProcedureData
        {
            public const string NextSceneId = "NextSceneId";
            public const string TargetPathNodeIndex = "TargetPathNodeIndex";
        }

        public static class Config
        {
            public const string GameId = "Game.Id";
            public const string SceneGameStart = "Scene.GameStart";
            public const string SceneMenu = "Scene.Menu";
            public const string PlayerHP = "Player.HP";
            public const string LevelStar1 = "Level.Star1";
            public const string LevelStar2 = "Level.Star2";
            public const string LevelStar3 = "Level.Star3";
        }

        /// <summary>
        /// Godot physics layer indices (see project.godot layer_names).
        /// </summary>
        public static class PhysicsLayer
        {
            public const uint World = 1 << 0;
            public const uint Towers = 1 << 1;
            public const uint Enemies = 1 << 2;
            public const uint Projectiles = 1 << 3;
            public const uint Placement = 1 << 4;
        }
    }
}
