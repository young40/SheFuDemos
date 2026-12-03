using Godot;
using Shefu;
using System.IO;

namespace Flower
{
    /// <summary>
    /// 资源清单生成（对标 Shefu tools/ResourceManifest）。
    /// 开发态可先用 res:// 直读；若 ResourceComponent 需要版本清单，调用此工具。
    /// </summary>
    public static class ResourceManifestUtility
    {
        /// <summary>
        /// 简单校验关键资源是否存在。
        /// </summary>
        public static void ValidateCriticalAssets()
        {
            string[] required = new string[]
            {
                "res://GameMain/Scenes/GameMain.tscn",
                "res://GameMain/Scenes/Menu.tscn",
                "res://GameMain/Scenes/Level1.tscn",
                "res://GameMain/DataTables/Entity.txt",
                "res://GameMain/Configs/DefaultConfig.txt",
            };

            foreach (string path in required)
            {
                if (!Godot.FileAccess.FileExists(path))
                {
                    Log.Warning("Missing asset: {0}", path);
                }
            }
        }
    }
}
