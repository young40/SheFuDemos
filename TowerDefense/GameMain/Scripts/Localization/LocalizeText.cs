using Godot;
using Shefu.Event;

namespace Flower
{
    /// <summary>
    /// Label 本地化：按 Key 取字典文本，缺 key 时回退显示 Key 本身。
    /// </summary>
    public partial class LocalizeText : Label
    {
        [Export] public string Key { get; set; } = string.Empty;

        public override void _Ready()
        {
            base._Ready();
            ApplyLocalization();
        }

        public void SetKey(string key)
        {
            Key = key;
            ApplyLocalization();
        }

        public void ApplyLocalization()
        {
            Text = LocalizationExtension.GetString(Key);
        }
    }
}
