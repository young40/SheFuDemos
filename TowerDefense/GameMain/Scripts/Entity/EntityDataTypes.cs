using Godot;
using Shefu;
using Flower.Data;

namespace Flower
{
    public class EntityDataEnemy : EntityData
    {
        public EnemyData EnemyData { get; private set; }
        public LevelPath Path { get; private set; }

        public static EntityDataEnemy Create(EnemyData enemyData, LevelPath path, Vector3 position, Quaternion rotation)
        {
            EntityDataEnemy data = ReferencePool.Acquire<EntityDataEnemy>();
            data.EnemyData = enemyData;
            data.Path = path;
            data.Position = position;
            data.Rotation = rotation;
            return data;
        }

        public new void Clear()
        {
            EnemyData = null;
            Path = null;
            base.Clear();
        }
    }

    public class EntityDataTower : EntityData
    {
        public Tower Tower { get; private set; }

        public static EntityDataTower Create(Tower tower, Vector3 position, Quaternion rotation)
        {
            EntityDataTower data = ReferencePool.Acquire<EntityDataTower>();
            data.Tower = tower;
            data.Position = position;
            data.Rotation = rotation;
            return data;
        }

        public new void Clear()
        {
            Tower = null;
            base.Clear();
        }
    }

    public class EntityDataTowerPreview : EntityData
    {
        public TowerData TowerData { get; private set; }

        public static EntityDataTowerPreview Create(TowerData towerData)
        {
            EntityDataTowerPreview data = ReferencePool.Acquire<EntityDataTowerPreview>();
            data.TowerData = towerData;
            return data;
        }

        public new void Clear()
        {
            TowerData = null;
            base.Clear();
        }
    }

    public class EntityDataRadiusVisualiser : EntityData
    {
        public float Radius { get; private set; }

        public static EntityDataRadiusVisualiser Create(float radius)
        {
            EntityDataRadiusVisualiser data = ReferencePool.Acquire<EntityDataRadiusVisualiser>();
            data.Radius = radius;
            return data;
        }

        public new void Clear()
        {
            Radius = 0f;
            base.Clear();
        }
    }

    public class EntityDataProjectile : EntityData
    {
        public ProjectileData ProjectileData { get; private set; }
        public Vector3 Direction { get; set; }

        public static EntityDataProjectile Create(ProjectileData projectileData, Vector3 position, Quaternion rotation, Vector3 direction)
        {
            EntityDataProjectile data = ReferencePool.Acquire<EntityDataProjectile>();
            data.ProjectileData = projectileData;
            data.Position = position;
            data.Rotation = rotation;
            data.Direction = direction;
            return data;
        }

        public new void Clear()
        {
            ProjectileData = null;
            Direction = Vector3.Zero;
            base.Clear();
        }
    }

    /// <summary>
    /// 特效实体数据：可选跟随目标 + Show 时播放音效（移植自 Unity EntityDataFollower）。
    /// </summary>
    public class EntityDataFollower : EntityData
    {
        public Node3D Follow { get; private set; }
        public Vector3 Offset { get; private set; }
        public Vector3 Scale { get; private set; } = Vector3.One;
        public EnumSound ShowSound { get; private set; } = EnumSound.None;

        public static EntityDataFollower Create(EnumSound showSound, Vector3 position, Quaternion rotation)
        {
            EntityDataFollower data = ReferencePool.Acquire<EntityDataFollower>();
            data.ShowSound = showSound;
            data.Position = position;
            data.Rotation = rotation;
            return data;
        }

        public static EntityDataFollower Create(Node3D follow, Vector3 offset, EnumSound showSound)
        {
            EntityDataFollower data = ReferencePool.Acquire<EntityDataFollower>();
            data.Follow = follow;
            data.Offset = offset;
            data.ShowSound = showSound;
            return data;
        }

        public static EntityDataFollower Create(Node3D follow, Vector3 offset, Vector3 scale, EnumSound showSound, Vector3 position, Quaternion rotation)
        {
            EntityDataFollower data = ReferencePool.Acquire<EntityDataFollower>();
            data.Follow = follow;
            data.Offset = offset;
            data.Scale = scale;
            data.ShowSound = showSound;
            data.Position = position;
            data.Rotation = rotation;
            return data;
        }

        public new void Clear()
        {
            Follow = null;
            Offset = Vector3.Zero;
            Scale = Vector3.One;
            ShowSound = EnumSound.None;
            base.Clear();
        }
    }
}
