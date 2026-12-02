//------------------------------------------------------------
// Shefu L3 demo. Port of StarForce's Constant (Definition layer).
// Resource priorities used by asset loads across the demo. Mirrors
// upstream Constant.AssetPriority; kept as a partial so M4/M5 can add more.
//------------------------------------------------------------

namespace StarForce
{
    /// <summary>
    /// 常量定义。
    /// </summary>
    public static partial class Constant
    {
        /// <summary>
        /// 实体相对原版世界单位的缩放。竖屏可视宽度只有原版横屏的 1/3.16，按"占屏宽比例"缩会让
        /// 飞船只有 25px 宽（原版 61px）。这里按"屏幕像素尺寸"对齐：视野 11.25 宽 / 720px 视口，
        /// 1 世界单位 = 64px，原版 35.5 宽 / 1920px 视口 = 54px，比值 0.845 —— 取 0.85 后飞船
        /// 与陨石的像素尺寸与原版一致。实体场景根节点与代码中挂载点偏移都用它。
        /// </summary>
        public const float EntityWorldScale = 0.85f;

        /// <summary>
        /// 资源优先级。
        /// </summary>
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

            public const int MyAircraftAsset = 90;
            public const int AircraftAsset = 80;
            public const int ThrusterAsset = 30;
            public const int WeaponAsset = 30;
            public const int ArmorAsset = 30;
            public const int BulletAsset = 80;
            public const int AsteroiAsset = 80;
            public const int EffectAsset = 80;
        }

        /// <summary>
        /// 界面音效编号（UISound 表）。
        /// </summary>
        public static class UISoundId
        {
            public const int Select = 10000;
            public const int Click = 10001;
        }

        /// <summary>
        /// 音乐编号（Music 表）。
        /// </summary>
        public static class MusicId
        {
            public const int Menu = 1;
            public const int Battle = 2;
            public const int About = 3;
        }

        /// <summary>
        /// 设置项键名（对应上游 Constant.Setting）。
        /// </summary>
        public static class Setting
        {
            public const string Language = "Language";
            public const string MusicMuted = "MusicMuted";
            public const string MusicVolume = "MusicVolume";
            public const string SoundMuted = "SoundMuted";
            public const string SoundVolume = "SoundVolume";
            public const string UISoundMuted = "UISoundMuted";
            public const string UISoundVolume = "UISoundVolume";
        }
    }
}
