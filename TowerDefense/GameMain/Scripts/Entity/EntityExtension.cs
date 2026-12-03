using Godot;
using Shefu;
using Shefu.DataTable;
using Shefu.Entity;
using Shefu.Runtime;
using System;
using Flower.Data;

namespace Flower
{
    /// <summary>
    /// 实体扩展：按枚举/编号显示实体，解析 DREntity 资源路径。
    /// Shefu 的场景根节点自带 EntityLogic 脚本，无需再传 logicType。
    /// </summary>
    public static class EntityExtension
    {
        public static void ShowEntity(this EntityComponent entityComponent, int serialId, EnumEntity enumEntity, object userData = null)
        {
            entityComponent.ShowEntity(serialId, (int)enumEntity, userData);
        }

        public static void ShowEntity(this EntityComponent entityComponent, int serialId, int entityId, object userData = null)
        {
            Flower.Data.EntityData entityData = GameEntry.Data.GetData<Flower.Data.DataEntity>().GetEntityData(entityId);
            if (entityData == null)
            {
                Log.Error("Can not load entity id '{0}' from data table.", entityId.ToString());
                return;
            }

            string groupName = entityData.EntityGroupData.Name;
            if (!entityComponent.HasEntityGroup(groupName))
            {
                PoolParamData poolParamData = entityData.EntityGroupData.PoolParamData;
                DefaultEntityGroupHelper helper = new DefaultEntityGroupHelper();
                helper.Name = groupName;
                entityComponent.AddEntityGroup(groupName, poolParamData.InstanceAutoReleaseInterval, poolParamData.InstanceCapacity, poolParamData.InstanceExpireTime, poolParamData.InstancePriority, helper);
            }

            // Shefu EntityComponent takes (entityId, assetName, group[, priority, userData]).
            // Asset names in data tables are already Godot project paths (GameMain/Entities/X.tscn).
            string assetName = entityData.AssetPath;
            if (!assetName.StartsWith("res://") && !assetName.StartsWith("user://"))
            {
                assetName = "res://" + assetName;
            }

            entityComponent.ShowEntity(serialId, assetName, groupName, Constant.AssetPriority.EntityAsset, userData);
        }
    }
}
