using System.Collections.Generic;
using Shefu.DataTable;

namespace Flower.Data
{
    public sealed class ProjectileData
    {
        private DRProjectile dR;

        public int Id => dR.Id;
        public float Damage => dR.Damage;
        public float SplashDamage => dR.SplashDamage;
        public float SplashRange => dR.SplashRange;

        public ProjectileData(DRProjectile dR)
        {
            this.dR = dR;
        }
    }

    public sealed class DataProjectile : DataBase
    {
        private IDataTable<DRProjectile> dt;
        private Dictionary<int, ProjectileData> dic;

        protected override void OnPreload()
        {
            LoadDataTable("Projectile");
        }

        protected override void OnLoad()
        {
            dt = GameEntry.DataTable.GetDataTable<DRProjectile>();
            if (dt == null)
            {
                throw new System.Exception("Can not get data table Projectile");
            }

            dic = new Dictionary<int, ProjectileData>();
            foreach (DRProjectile row in dt.GetAllDataRows())
            {
                dic[row.Id] = new ProjectileData(row);
            }
        }

        public ProjectileData GetProjectileData(int id)
        {
            return dic != null && dic.TryGetValue(id, out ProjectileData data) ? data : null;
        }

        protected override void OnUnload()
        {
            dt = null;
            dic = null;
        }
    }
}
