using Godot;
using Shefu;
using Shefu.DataTable;
using Shefu.Entity;
using Shefu.Event;
using Shefu.Runtime;
using System;
using System.Collections.Generic;

namespace Flower
{
    /// <summary>
    /// 实体加载器：按 serialId 跟踪 ShowEntity 成功回调。
    /// </summary>
    public class EntityLoader : IReference
    {
        private Dictionary<int, Action<IEntity>> dicCallback;
        private Dictionary<int, IEntity> dicSerial2Entity;
        private List<int> tempList;

        public object Owner { get; private set; }

        public EntityLoader()
        {
            dicSerial2Entity = new Dictionary<int, IEntity>();
            dicCallback = new Dictionary<int, Action<IEntity>>();
            tempList = new List<int>();
            Owner = null;
        }

        public int ShowEntity(EnumEntity enumEntity, Action<IEntity> onShowSuccess, object userData = null)
        {
            return ShowEntity((int)enumEntity, onShowSuccess, userData);
        }

        public int ShowEntity(int entityId, Action<IEntity> onShowSuccess, object userData = null)
        {
            int serialId = GameEntry.Entity.GenerateSerialId();
            dicCallback[serialId] = onShowSuccess;
            GameEntry.Entity.ShowEntity(serialId, entityId, userData);
            return serialId;
        }

        public int ShowEntity<T>(EnumEntity enumEntity, Action<IEntity> onShowSuccess, object userData = null) where T : EntityLogic
        {
            return ShowEntity((int)enumEntity, onShowSuccess, userData);
        }

        public int ShowEntity<T>(int entityId, Action<IEntity> onShowSuccess, object userData = null) where T : EntityLogic
        {
            return ShowEntity(entityId, onShowSuccess, userData);
        }

        public bool HasEntity(int serialId)
        {
            return GetEntity(serialId) != null;
        }

        public IEntity GetEntity(int serialId)
        {
            if (dicSerial2Entity.TryGetValue(serialId, out IEntity entity))
            {
                return entity;
            }

            return null;
        }

        public IEnumerable<IEntity> GetAllEntities()
        {
            return dicSerial2Entity.Values;
        }

        public void HideEntity(int serialId)
        {
            if (!dicSerial2Entity.TryGetValue(serialId, out IEntity entity))
            {
                Log.Error("Can not find entity serial id '{0}'.", serialId);
                return;
            }

            dicSerial2Entity.Remove(serialId);
            dicCallback.Remove(serialId);

            IEntity[] children = GameEntry.Entity.GetChildEntities(entity);
            if (children != null)
            {
                foreach (IEntity child in children)
                {
                    if (dicSerial2Entity.ContainsKey(child.Id))
                    {
                        HideEntity(child.Id);
                    }
                    else
                    {
                        GameEntry.Entity.DetachEntity(child);
                    }
                }
            }

            GameEntry.Entity.HideEntity(entity);
        }

        public void HideEntity(IEntity entity)
        {
            if (entity == null)
            {
                return;
            }

            HideEntity(entity.Id);
        }

        public void HideAllEntity()
        {
            tempList.Clear();

            foreach (IEntity entity in dicSerial2Entity.Values)
            {
                IEntity parentEntity = GameEntry.Entity.GetParentEntity(entity);
                if (parentEntity != null)
                {
                    if (dicSerial2Entity.ContainsKey(parentEntity.Id))
                    {
                        dicSerial2Entity.Remove(entity.Id);
                        dicCallback.Remove(entity.Id);
                    }
                    else
                    {
                        GameEntry.Entity.DetachEntity(entity);
                    }
                }
            }

            foreach (int serialId in dicSerial2Entity.Keys)
            {
                tempList.Add(serialId);
            }

            foreach (int serialId in tempList)
            {
                HideEntity(serialId);
            }

            dicSerial2Entity.Clear();
            dicCallback.Clear();
        }

        private void OnShowEntitySuccess(object sender, GameEventArgs e)
        {
            Shefu.Runtime.ShowEntitySuccessEventArgs ne = (Shefu.Runtime.ShowEntitySuccessEventArgs)e;
            if (ne == null)
            {
                return;
            }

            if (!dicCallback.TryGetValue(ne.Entity.Id, out Action<IEntity> callback))
            {
                return;
            }

            dicSerial2Entity[ne.Entity.Id] = ne.Entity;
            callback?.Invoke(ne.Entity);
        }

        private void OnShowEntityFail(object sender, GameEventArgs e)
        {
            Shefu.Runtime.ShowEntityFailureEventArgs ne = (Shefu.Runtime.ShowEntityFailureEventArgs)e;
            if (ne == null)
            {
                return;
            }

            if (dicCallback.ContainsKey(ne.EntityId))
            {
                dicCallback.Remove(ne.EntityId);
                Log.Warning("{0} Show entity failure with error message '{1}'.", Owner?.ToString() ?? "EntityLoader", ne.ErrorMessage);
            }
        }

        public static EntityLoader Create(object owner)
        {
            EntityLoader entityLoader = ReferencePool.Acquire<EntityLoader>();
            entityLoader.Owner = owner;
            GameEntry.Event.Subscribe(Shefu.Runtime.ShowEntitySuccessEventArgs.EventId, entityLoader.OnShowEntitySuccess);
            GameEntry.Event.Subscribe(Shefu.Runtime.ShowEntityFailureEventArgs.EventId, entityLoader.OnShowEntityFail);
            return entityLoader;
        }

        public void Clear()
        {
            Owner = null;
            dicSerial2Entity.Clear();
            dicCallback.Clear();
            GameEntry.Event.Unsubscribe(Shefu.Runtime.ShowEntitySuccessEventArgs.EventId, OnShowEntitySuccess);
            GameEntry.Event.Unsubscribe(Shefu.Runtime.ShowEntityFailureEventArgs.EventId, OnShowEntityFail);
        }
    }
}
