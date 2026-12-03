using Godot;
using Shefu;
using Flower.Data;

namespace Flower.Data
{
    public sealed class LevelData
    {
        private DRLevel dRLevel;
        private WaveData[] waveData;
        private SceneData sceneData;

        public int Id => dRLevel.Id;
        public string NameId => dRLevel.NameId;
        public string DescriptionId => dRLevel.DescriptionId;
        public string Name => dRLevel.NameId;
        public string Description => dRLevel.DescriptionId;
        public string ResourceGroupName => dRLevel.ResourceGroupName;
        public int InitEnergy => dRLevel.InitEnergy;
        public Vector3 PlayerPosition => dRLevel.PlayerPosition;

        public Quaternion PlayerQuaternion
        {
            get
            {
                Vector3 eulerDeg = dRLevel.PlayerQuaternion;
                return Quaternion.FromEuler(new Vector3(
                    Mathf.DegToRad(eulerDeg.X),
                    Mathf.DegToRad(eulerDeg.Y),
                    Mathf.DegToRad(eulerDeg.Z)));
            }
        }

        public WaveData[] WaveDatas => waveData;
        public int[] AllowTowers => dRLevel.AllowTowers;
        public SceneData SceneData => sceneData;

        public LevelData(DRLevel dRLevel, WaveData[] waveData, SceneData sceneData)
        {
            this.dRLevel = dRLevel;
            this.waveData = waveData;
            this.sceneData = sceneData;
        }
    }
}
