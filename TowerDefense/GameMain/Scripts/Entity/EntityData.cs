using Godot;
using Shefu;

namespace Flower
{
    /// <summary>
    /// 实体 userData：位置/朝向。
    /// </summary>
    public class EntityData : IReference
    {
        public Vector3 Position { get; set; }
        public Quaternion Rotation { get; set; }

        public static EntityData Create(Vector3 position, Quaternion rotation)
        {
            EntityData data = ReferencePool.Acquire<EntityData>();
            data.Position = position;
            data.Rotation = rotation;
            return data;
        }

        public void Clear()
        {
            Position = Vector3.Zero;
            Rotation = Quaternion.Identity;
        }
    }
}
