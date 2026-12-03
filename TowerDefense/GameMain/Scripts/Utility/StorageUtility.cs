//------------------------------------------------------------
// TowerDefense (Godot / Shefu). L3 storage utility.
//
// Updatable 热更把新文本资源落到 user://（L1 读写区），与本包内
// res:// 相对路径同名。数据表/配置/本地化等走 FileAccess 直读，
// 不经过 L1 资源系统，因此需要显式的 user:// 优先解析。
//------------------------------------------------------------

using Godot;
using Shefu;

namespace Flower
{
    /// <summary>
    /// 资源读取工具：热更覆盖优先。
    /// </summary>
    public static class StorageUtility
    {
        /// <summary>
        /// 按项目相对路径读取文本，user:// 同名覆盖文件优先于 res:// 随包文件。
        /// </summary>
        /// <param name="relativePath">项目相对路径，如 "GameMain/DataTables/Level.txt"。</param>
        /// <returns>文件内容；两处均不存在时返回 null。</returns>
        public static string ReadAllTextOverridable(string relativePath)
        {
            if (string.IsNullOrEmpty(relativePath))
            {
                return null;
            }

            string userPath = "user://" + relativePath;
            if (FileAccess.FileExists(userPath))
            {
                using FileAccess userFile = FileAccess.Open(userPath, FileAccess.ModeFlags.Read);
                if (userFile != null)
                {
                    return userFile.GetAsText();
                }
            }

            using FileAccess resFile = FileAccess.Open("res://" + relativePath, FileAccess.ModeFlags.Read);
            return resFile?.GetAsText();
        }

        /// <summary>
        /// 判断项目相对路径的资源是否存在（含热更覆盖）。
        /// </summary>
        public static bool FileExists(string relativePath)
        {
            if (string.IsNullOrEmpty(relativePath))
            {
                return false;
            }

            return FileAccess.FileExists("user://" + relativePath) || FileAccess.FileExists("res://" + relativePath);
        }
    }
}
