using Godot;
using Shefu;
using Flower.Data;

namespace Flower
{
    public partial class LevelControl
    {
        public class TowerInfo : IReference
        {
            public Tower Tower { get; private set; }
            public EntityTowerBase EntityTower { get; private set; }
            public IPlacementArea PlacementArea { get; private set; }
            public IntVector2 PlaceGrid { get; private set; }

            public static TowerInfo Create(Tower tower, EntityTowerBase entityTower, IPlacementArea placementArea, IntVector2 placeGrid)
            {
                TowerInfo info = ReferencePool.Acquire<TowerInfo>();
                info.Tower = tower;
                info.EntityTower = entityTower;
                info.PlacementArea = placementArea;
                info.PlaceGrid = placeGrid;
                return info;
            }

            public void Clear()
            {
                Tower = null;
                EntityTower = null;
                PlacementArea = null;
                PlaceGrid = IntVector2.zero;
            }
        }
    }
}
