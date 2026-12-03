using Godot;
using Shefu;
using System.IO;

namespace Flower
{
    /// <summary>
    /// 内置数据组件：BuildInfo 等随包发布、不可热更的数据。
    /// </summary>
    public partial class BuiltinDataComponent : Node
    {
        public BuildInfo BuildInfo { get; private set; }

        public void InitBuildInfo()
        {
            string text = ReadAllText("res://GameMain/Configs/BuildInfo.txt");
            if (string.IsNullOrEmpty(text))
            {
                BuildInfo = new BuildInfo
                {
                    GameVersion = "0.1.0",
                    InternalGameVersion = 0,
                    CheckVersionUrl = string.Empty,
                };
                Log.Warning("BuildInfo.txt missing; using defaults.");
                return;
            }

            // Unity stores BuildInfo as JSON (LitJson). Parse lightly without a full JSON lib.
            BuildInfo = new BuildInfo
            {
                GameVersion = ExtractJsonString(text, "GameVersion") ?? "0.1.0",
                InternalGameVersion = ExtractJsonInt(text, "InternalGameVersion"),
                CheckVersionUrl = ExtractJsonString(text, "CheckVersionUrl") ?? string.Empty,
                WindowsAppUrl = ExtractJsonString(text, "WindowsAppUrl") ?? string.Empty,
                MacOSAppUrl = ExtractJsonString(text, "MacOSAppUrl") ?? string.Empty,
                IOSAppUrl = ExtractJsonString(text, "IOSAppUrl") ?? string.Empty,
                AndroidAppUrl = ExtractJsonString(text, "AndroidAppUrl") ?? string.Empty,
            };

            Log.Info("BuildInfo loaded: version={0}, internal={1}", BuildInfo.GameVersion, BuildInfo.InternalGameVersion);
        }

        public void InitDefaultDictionary()
        {
            // Localization dictionaries load in ProcedurePreload via LocalizationComponent.
        }

        private static string ReadAllText(string resPath)
        {
            using (Godot.FileAccess file = Godot.FileAccess.Open(resPath, Godot.FileAccess.ModeFlags.Read))
            {
                return file?.GetAsText();
            }
        }

        private static string ExtractJsonString(string json, string key)
        {
            string pattern = "\"" + key + "\"";
            int keyIndex = json.IndexOf(pattern);
            if (keyIndex < 0)
            {
                return null;
            }

            int colon = json.IndexOf(':', keyIndex);
            int firstQuote = json.IndexOf('"', colon + 1);
            if (firstQuote < 0)
            {
                return null;
            }

            int secondQuote = json.IndexOf('"', firstQuote + 1);
            if (secondQuote < 0)
            {
                return null;
            }

            return json.Substring(firstQuote + 1, secondQuote - firstQuote - 1);
        }

        private static int ExtractJsonInt(string json, string key)
        {
            string pattern = "\"" + key + "\"";
            int keyIndex = json.IndexOf(pattern);
            if (keyIndex < 0)
            {
                return 0;
            }

            int colon = json.IndexOf(':', keyIndex);
            if (colon < 0)
            {
                return 0;
            }

            int start = colon + 1;
            while (start < json.Length && (json[start] == ' ' || json[start] == '\t'))
            {
                start++;
            }

            int end = start;
            while (end < json.Length && (char.IsDigit(json[end]) || json[end] == '-'))
            {
                end++;
            }

            if (int.TryParse(json.Substring(start, end - start), out int value))
            {
                return value;
            }

            return 0;
        }
    }
}
