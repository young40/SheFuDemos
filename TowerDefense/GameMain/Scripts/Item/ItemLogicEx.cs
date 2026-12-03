using Godot;

namespace Flower
{
    /// <summary>
    /// 动态 Item 逻辑基类（对应 Unity ItemLogic）。
    /// </summary>
    public abstract partial class ItemLogicEx : Control
    {
        public virtual void OnShow(object userData)
        {
        }

        public virtual void OnHide(object userData)
        {
        }
    }
}
