using Godot;

namespace Flower
{
    /// <summary>
    /// GameMain 根场景：仅作为入口占位，逻辑由 autoload GameEntry 驱动。
    /// </summary>
    public partial class GameMainRoot : Node3D
    {
        public override void _Ready()
        {
            GD.Print("[TowerDefense] GameMain scene ready.");
        }
    }
}
