using Godot;
using Shefu;
using Flower.Data;

namespace Flower
{
    /// <summary>
    /// 动态 Item 扩展：优先 PackedScene 实例化，失败时代码构造兜底。
    /// </summary>
    public static class ItemExtension
    {
        /// <summary>
        /// 创建并挂载动态 Item。场景资源存在时走 ItemLoader；否则 new T()。
        /// </summary>
        public static T CreateItem<T>(EnumItem enumItem, Control parent, object userData = null)
            where T : ItemLogicEx, new()
        {
            return CreateItem<T>((int)enumItem, parent, userData);
        }

        public static T CreateItem<T>(int itemId, Control parent, object userData = null)
            where T : ItemLogicEx, new()
        {
            Control instance = ItemLoader.ShowItem(itemId, parent, userData);
            if (instance is T typedFromScene)
            {
                return typedFromScene;
            }

            if (instance != null)
            {
                // Scene root type mismatch: free and rebuild in code.
                instance.QueueFree();
            }

            T instanceFromCode = new T();
            instanceFromCode.Name = typeof(T).Name;
            parent?.AddChild(instanceFromCode);
            if (userData != null)
            {
                instanceFromCode.OnShow(userData);
            }

            return instanceFromCode;
        }

        /// <summary>
        /// 隐藏并释放 Item。
        /// </summary>
        public static void HideItem(ItemLogicEx item, object userData = null)
        {
            if (item == null)
            {
                return;
            }

            item.OnHide(userData);
            item.QueueFree();
        }
    }
}
