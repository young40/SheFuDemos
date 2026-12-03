using System.Collections.Generic;
using Shefu.DataTable;

namespace Flower.Data
{
    public sealed class EnemyData
    {
        private DREnemy dREnemy;
        private EntityData entityData;

        public int Id => dREnemy.Id;
        public string NameId => dREnemy.NameId;
        public int EntityId => dREnemy.EntityId;
        public string Type => dREnemy.Type;
        public float MaxHP => dREnemy.MaxHP;
        public int Damage => dREnemy.Damage;
        public float TowerDamage => dREnemy.TowerDamage;
        public int ProjectileEntityId => dREnemy.ProjectileEntityId;
        public string ProjectileType => dREnemy.ProjectileType;
        public int ProjectileData => dREnemy.ProjectileData;
        public float FireRate => dREnemy.FireRate;
        public float Range => dREnemy.Range;
        public bool IsMultiAttack => dREnemy.IsMultiAttack;
        public float Speed => dREnemy.Speed;
        public float AddEnergy => dREnemy.AddEnergy;
        public EntityData EntityData => entityData;

        public EnemyData(DREnemy dREnemy, EntityData entityData)
        {
            this.dREnemy = dREnemy;
            this.entityData = entityData;
        }
    }

    public sealed class DataEnemy : DataBase
    {
        private IDataTable<DREnemy> dtEnemy;
        private Dictionary<int, EnemyData> dicEnemyData;

        protected override void OnPreload()
        {
            LoadDataTable("Enemy");
        }

        protected override void OnLoad()
        {
            dtEnemy = GameEntry.DataTable.GetDataTable<DREnemy>();
            if (dtEnemy == null)
            {
                throw new System.Exception("Can not get data table Enemy");
            }

            dicEnemyData = new Dictionary<int, EnemyData>();
            DataEntity dataEntity = GameEntry.Data.GetData<DataEntity>();

            foreach (DREnemy drEnemy in dtEnemy.GetAllDataRows())
            {
                EntityData entityData = dataEntity.GetEntityData(drEnemy.EntityId);
                dicEnemyData[drEnemy.Id] = new EnemyData(drEnemy, entityData);
            }
        }

        public EnemyData GetEnemyData(int id)
        {
            return dicEnemyData != null && dicEnemyData.TryGetValue(id, out EnemyData data) ? data : null;
        }

        protected override void OnUnload()
        {
            dtEnemy = null;
            dicEnemyData = null;
        }
    }
}
