//------------------------------------------------------------
// Game Framework
// Copyright (c) 2013-2021 Jiang Yin. All rights reserved.
// Homepage: https://gameframework.cn/
//------------------------------------------------------------
// Ported to Shefu (StarForce -> Godot/.NET). L3 entity spawn helpers.
// Upstream resolves the asset via Constant.AssetPriority + AssetUtility.GetEntityAsset and
// ShowEntity(typeof(Logic), group, priority, data). Shefu's EntityComponent.ShowEntity takes
// (entityId, assetName, group, userData), so we resolve the Godot resource path from DREntity.

using Shefu;
using Shefu.DataTable;
using Shefu.Runtime;
using System;

namespace StarForce
{
    /// <summary>
    /// 实体组件扩展方法：按数据类型生成并显示对应实体。
    /// </summary>
    public static class EntityExtension
    {
        public static void ShowMyAircraft(this EntityComponent entityComponent, MyAircraftData data)
        {
            ShowEntity(entityComponent, "Aircraft", data);
        }

        public static void ShowAircraft(this EntityComponent entityComponent, AircraftData data)
        {
            ShowEntity(entityComponent, "Aircraft", data);
        }

        public static void ShowThruster(this EntityComponent entityComponent, ThrusterData data)
        {
            ShowEntity(entityComponent, "Thruster", data);
        }

        public static void ShowWeapon(this EntityComponent entityComponent, WeaponData data)
        {
            ShowEntity(entityComponent, "Weapon", data);
        }

        public static void ShowArmor(this EntityComponent entityComponent, ArmorData data)
        {
            ShowEntity(entityComponent, "Armor", data);
        }

        public static void ShowBullet(this EntityComponent entityComponent, BulletData data)
        {
            ShowEntity(entityComponent, "Bullet", data);
        }

        public static void ShowAsteroid(this EntityComponent entityComponent, AsteroidData data)
        {
            ShowEntity(entityComponent, "Asteroid", data);
        }

        public static void ShowEffect(this EntityComponent entityComponent, EffectData data)
        {
            ShowEntity(entityComponent, "Effect", data);
        }

        private static void ShowEntity(this EntityComponent entityComponent, string entityGroup, EntityData data)
        {
            if (data == null)
            {
                Log.Warning("Data is invalid.");
                return;
            }

            IDataTable<DREntity> dtEntity = Shefu.Runtime.GameEntry.GetComponent<DataTableComponent>().GetDataTable<DREntity>();
            DREntity drEntity = dtEntity.GetDataRow(data.TypeId);
            if (drEntity == null)
            {
                Log.Warning("Can not load entity id '{0}' from data table.", data.TypeId.ToString());
                return;
            }

            string assetName = string.Format("res://GameMain/Entities/{0}.tscn", drEntity.AssetName);
            entityComponent.ShowEntity(data.Id, assetName, entityGroup, data);
        }
    }
}
