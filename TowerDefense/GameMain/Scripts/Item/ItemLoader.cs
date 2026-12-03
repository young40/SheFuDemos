using Godot;
using Shefu;
using Flower.Data;

namespace Flower
{
    /// <summary>
    /// 动态 UI Item 加载器（关卡按钮、建塔按钮等）。
    /// 从 DataItem 解析资源路径并实例化 PackedScene，挂到 parent 下。
    /// </summary>
    public static class ItemLoader
    {
        public static Control ShowItem(EnumItem enumItem, Control parent, object userData = null)
        {
            return ShowItem((int)enumItem, parent, userData);
        }

        public static Control ShowItem(int itemId, Control parent, object userData = null)
        {
            ItemData itemData = GameEntry.Data.GetData<DataItem>().GetItemData(itemId);
            if (itemData == null)
            {
                Log.Error("Can not load item id '{0}'.", itemId);
                return null;
            }

            string assetName = ResolveAssetPath(itemId, itemData);
            if (string.IsNullOrEmpty(assetName))
            {
                return null;
            }

            PackedScene packedScene = ResourceLoader.Load<PackedScene>(assetName);
            if (packedScene == null)
            {
                Log.Warning("Can not load item scene '{0}'.", assetName);
                return null;
            }

            Control instance = packedScene.Instantiate<Control>();
            if (instance == null)
            {
                Log.Error("Item scene '{0}' root is not Control.", assetName);
                return null;
            }

            parent?.AddChild(instance);

            // Caller may set userData after controls are built (_Ready); skip null OnShow.
            if (instance is ItemLogicEx itemLogic && userData != null)
            {
                itemLogic.OnShow(userData);
            }

            return instance;
        }

        private static string ResolveAssetPath(int itemId, ItemData itemData)
        {
            // 优先数据表解析出的 Godot 路径。
            string assetName = itemData.AssetPath;
            if (!string.IsNullOrEmpty(assetName))
            {
                if (!assetName.StartsWith("res://") && !assetName.StartsWith("user://"))
                {
                    assetName = "res://" + assetName;
                }

                if (ResourceLoader.Exists(assetName))
                {
                    return assetName;
                }
            }

            // 回退 AssetUtility.GetItemAsset 约定路径。
            string fallbackName = AssetUtility.GetItemAsset(itemData.Name);
            if (string.IsNullOrEmpty(fallbackName))
            {
                return assetName;
            }

            if (!fallbackName.StartsWith("res://") && !fallbackName.StartsWith("user://"))
            {
                fallbackName = "res://" + fallbackName;
            }

            return fallbackName;
        }
    }
}
