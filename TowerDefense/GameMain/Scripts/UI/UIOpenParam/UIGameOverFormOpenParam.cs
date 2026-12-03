using Shefu;
using Flower.Data;

namespace Flower
{
    public class UIGameOverFormOpenParam : IReference
    {
        public LevelData LevelData { get; private set; }
        public EnumGameOverType EnumGameOverType { get; private set; }
        public int StarCount { get; private set; }

        public static UIGameOverFormOpenParam Create(LevelData levelData, EnumGameOverType enumGameOverType, int starCount)
        {
            UIGameOverFormOpenParam param = ReferencePool.Acquire<UIGameOverFormOpenParam>();
            param.LevelData = levelData;
            param.EnumGameOverType = enumGameOverType;
            param.StarCount = starCount;
            return param;
        }

        public void Clear()
        {
            LevelData = null;
            EnumGameOverType = EnumGameOverType.Undefined;
            StarCount = 0;
        }
    }
}
