//------------------------------------------------------------
// TowerDefense (Godot / Shefu). Custom Data module base.
// Port of Unity Flower.Data.DataBase. Loads DataTable/Config
// synchronously from res:// (Shefu D2: no hot-update).
//------------------------------------------------------------

using System.Collections.Generic;
using Shefu;
using Shefu.DataTable;
using Shefu.Runtime;

namespace Flower.Data
{
    /// <summary>
    /// 数据模块基类。
    /// </summary>
    public abstract class DataBase
    {
        private readonly Dictionary<string, bool> loadedFlag = new Dictionary<string, bool>();
        private EventSubscriber eventSubscriber;

        public bool IsPreloadReady
        {
            get
            {
                foreach (var item in loadedFlag)
                {
                    if (!item.Value)
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        public void Init()
        {
            OnInit();
        }

        public void Preload()
        {
            if (eventSubscriber != null)
            {
                eventSubscriber.UnSubscribeAll();
                ReferencePool.Release(eventSubscriber);
                eventSubscriber = null;
            }

            loadedFlag.Clear();
            OnPreload();
        }

        public void Load()
        {
            OnLoad();
        }

        public void Unload()
        {
            if (eventSubscriber != null)
            {
                eventSubscriber.UnSubscribeAll();
                ReferencePool.Release(eventSubscriber);
                eventSubscriber = null;
            }

            OnUnload();
        }

        public void Shutdown()
        {
            OnShutdown();
        }

        protected virtual void OnInit() { }
        protected virtual void OnPreload() { }
        protected virtual void OnLoad() { }
        protected virtual void OnUnload() { }
        protected virtual void OnShutdown() { }

        protected void Subscribe(int id, System.EventHandler<Shefu.Event.GameEventArgs> handler)
        {
            if (eventSubscriber == null)
            {
                eventSubscriber = EventSubscriber.Create(this);
            }

            eventSubscriber.Subscribe(id, handler);
        }

        protected void UnSubscribe(int id, System.EventHandler<Shefu.Event.GameEventArgs> handler)
        {
            eventSubscriber?.UnSubscribe(id, handler);
        }

        /// <summary>
        /// 同步加载数据表（dev 态 res:// 直读，对标 Unity 异步 LoadDataTable 的 Shefu 简化）。
        /// </summary>
        protected void LoadDataTable(string dataTableName)
        {
            string assetName = AssetUtility.GetDataTableAsset(dataTableName);
            loadedFlag[assetName] = false;

            string text = StorageUtility.ReadAllTextOverridable(assetName);
            if (text == null)
            {
                Log.Error("Can not load data table '{0}' from '{1}'.", dataTableName, assetName);
                loadedFlag[assetName] = true;
                return;
            }

            System.Type rowType = ResolveDataRowType(dataTableName);
            if (rowType == null)
            {
                Log.Error("Unknown data table '{0}'.", dataTableName);
                loadedFlag[assetName] = true;
                return;
            }

            DataTableComponent dataTableComponent = GameEntry.DataTable;
            if (!dataTableComponent.HasDataTable(rowType))
            {
                dataTableComponent.CreateDataTable(rowType);
            }

            dataTableComponent.GetDataTable(rowType).ParseData(text);
            loadedFlag[assetName] = true;
        }

        protected void LoadConfig(string configName)
        {
            string assetName = AssetUtility.GetConfigAsset(configName);
            loadedFlag[assetName] = false;

            string text = StorageUtility.ReadAllTextOverridable(assetName);
            if (text != null)
            {
                GameEntry.Config.ParseData(text);
                Log.Info("Load config '{0}' OK.", assetName);
            }
            else
            {
                Log.Error("Can not load config '{0}'.", assetName);
            }

            loadedFlag[assetName] = true;
        }

        private static System.Type ResolveDataRowType(string dataTableName)
        {
            switch (dataTableName)
            {
                case "AssetsPath": return typeof(DRAssetsPath);
                case "Enemy": return typeof(DREnemy);
                case "Entity": return typeof(DREntity);
                case "EntityGroup": return typeof(DREntityGroup);
                case "Item": return typeof(DRItem);
                case "ItemGroup": return typeof(DRItemGroup);
                case "Level": return typeof(DRLevel);
                case "PoolParam": return typeof(DRPoolParam);
                case "Projectile": return typeof(DRProjectile);
                case "Scene": return typeof(DRScene);
                case "Sound": return typeof(DRSound);
                case "SoundGroup": return typeof(DRSoundGroup);
                case "SoundPlayParam": return typeof(DRSoundPlayParam);
                case "Tower": return typeof(DRTower);
                case "TowerLevel": return typeof(DRTowerLevel);
                case "UIForm": return typeof(DRUIForm);
                case "UIGroup": return typeof(DRUIGroup);
                case "Wave": return typeof(DRWave);
                case "WaveElement": return typeof(DRWaveElement);
                default: return null;
            }
        }
    }
}
