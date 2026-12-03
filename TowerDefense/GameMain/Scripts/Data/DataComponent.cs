//------------------------------------------------------------
// TowerDefense (Godot / Shefu). Custom Data module (port of
// Unity Flower.Data / GameFramework.Data). Not part of Shefu —
// game-level facade over DataTable / Config / Localization.
//------------------------------------------------------------

using System;
using System.Collections.Generic;
using Shefu;

namespace Flower.Data
{
    /// <summary>
    /// 数据组件：持有全部 DataBase 实例，供 GameEntry.Data 访问。
    /// </summary>
    public sealed partial class DataComponent : Godot.Node
    {
        private readonly List<DataBase> m_Datas = new List<DataBase>();
        private readonly Dictionary<Type, DataBase> m_DataByType = new Dictionary<Type, DataBase>();

        public override void _EnterTree()
        {
            Name = "Data Component";

            // Order matters: foundation tables first, then dependents.
            RegisterData(new DataPoolParam());
            RegisterData(new DataAssetsPath());
            RegisterData(new DataScene());
            RegisterData(new DataUI());
            RegisterData(new DataSound());
            RegisterData(new DataEntity());
            RegisterData(new DataItem());
            // DataWave must load before DataLevel: DataLevel.OnLoad resolves
            // each level's WaveIds through DataWave.
            RegisterData(new DataWave());
            RegisterData(new DataLevel());
            RegisterData(new DataTower());
            RegisterData(new DataEnemy());
            RegisterData(new DataProjectile());
            RegisterData(new DataPlayer());

            foreach (DataBase data in m_Datas)
            {
                data.Init();
            }
        }

        private void RegisterData(DataBase data)
        {
            m_Datas.Add(data);
            m_DataByType[data.GetType()] = data;
        }

        public T GetData<T>() where T : DataBase
        {
            if (m_DataByType.TryGetValue(typeof(T), out DataBase data))
            {
                return (T)data;
            }

            return null;
        }

        public DataBase[] GetAllData()
        {
            return m_Datas.ToArray();
        }

        public void InitAllData()
        {
            foreach (DataBase data in m_Datas)
            {
                data.Init();
            }
        }

        public void PreLoadAllData()
        {
            foreach (DataBase data in m_Datas)
            {
                data.Preload();
            }
        }

        public void LoadAllData()
        {
            foreach (DataBase data in m_Datas)
            {
                data.Load();
            }
        }

        public void UnloadAllData()
        {
            foreach (DataBase data in m_Datas)
            {
                data.Unload();
            }
        }

        public void ShutdownAllData()
        {
            foreach (DataBase data in m_Datas)
            {
                data.Shutdown();
            }
        }
    }
}
