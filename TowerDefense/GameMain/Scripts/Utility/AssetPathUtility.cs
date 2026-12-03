namespace Flower
{
    /// <summary>
    /// Unity Assets 路径 → Godot res:// 项目路径。
    /// </summary>
    public static class AssetPathUtility
    {
        /// <summary>
        /// 将数据表中的 Unity 资源路径转换为 Godot 项目路径（不含 res://）。
        /// 例：Assets/GameMain/Entity/Foo.prefab → GameMain/Entities/Foo.tscn
        /// </summary>
        public static string ToGodotAssetName(string unityPath)
        {
            if (string.IsNullOrEmpty(unityPath))
            {
                return unityPath;
            }

            string p = unityPath.Replace('\\', '/');

            if (p.StartsWith("res://") || p.StartsWith("user://"))
            {
                return p;
            }

            // Scenes: Assets/GameMain/Scenes/Level1/Level1.unity → GameMain/Scenes/Level1.tscn
            //         Assets/GameMain/Scenes/Menu/Menu.unity → GameMain/Scenes/Menu.tscn
            if (p.Contains("/Scenes/"))
            {
                string name = System.IO.Path.GetFileNameWithoutExtension(p);
                return "GameMain/Scenes/" + name + ".tscn";
            }

            // Entities live under Assets/GameMain/Entity/ in Unity; Godot uses GameMain/Entities/
            if (p.Contains("/Entity/") || p.Contains("/Entities/"))
            {
                string name = System.IO.Path.GetFileNameWithoutExtension(p);
                return "GameMain/Entities/" + name + ".tscn";
            }

            // UI forms / dynamic items: .prefab → .tscn under GameMain/UI/...
            if (p.EndsWith(".prefab"))
            {
                p = p.Replace("Assets/GameMain/", "GameMain/");
                p = p.Substring(0, p.Length - ".prefab".Length) + ".tscn";
                return p;
            }

            // Other assets: strip Assets/ prefix, swap extension
            p = p.Replace("Assets/GameMain/", "GameMain/");
            if (p.StartsWith("Assets/"))
            {
                p = p.Substring("Assets/".Length);
            }

            if (p.EndsWith(".unity"))
            {
                p = p.Substring(0, p.Length - ".unity".Length) + ".tscn";
            }

            // Unity ships some audio as .mp3; Godot placeholders are .wav.
            if (p.EndsWith(".mp3", System.StringComparison.OrdinalIgnoreCase)
                || p.EndsWith(".ogg", System.StringComparison.OrdinalIgnoreCase))
            {
                p = p.Substring(0, p.Length - 4) + ".wav";
            }

            return p;
        }

        public static string ToGodotResPath(string unityPath)
        {
            string name = ToGodotAssetName(unityPath);
            if (name.StartsWith("res://") || name.StartsWith("user://"))
            {
                return name;
            }

            return "res://" + name;
        }
    }
}
