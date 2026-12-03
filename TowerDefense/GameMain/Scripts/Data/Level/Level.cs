using System.Collections.Generic;
using Godot;
using Shefu;
using Flower.Data;

namespace Flower.Data
{
    /// <summary>
    /// 运行时关卡：驱动波次生成。
    /// </summary>
    public class Level : IReference
    {
        private Queue<Wave> waves;
        private float updateWaveInfoTimer = 0f;
        private const float UpdateWaveInfoRate = 0.5f;
        private bool startWave;

        public Wave CurrentWave => waves != null && waves.Count > 0 ? waves.Peek() : null;
        public int CurrentWaveIndex { get; private set; }
        public int WaveCount => LevelData?.WaveDatas?.Length ?? 0;
        public bool Finish { get; private set; }
        public LevelData LevelData { get; private set; }
        public int Id => LevelData.Id;
        public string Name => LevelData.Name;
        public string Description => LevelData.Description;
        public int InitEnergy => LevelData.InitEnergy;
        public Vector3 PlayerPosition => LevelData.PlayerPosition;
        public Quaternion PlayerQuaternion => LevelData.PlayerQuaternion;
        public WaveData[] WaveDatas => LevelData.WaveDatas;
        public int[] AllowTowers => LevelData.AllowTowers;
        public SceneData SceneData => LevelData.SceneData;

        public Level()
        {
            waves = new Queue<Wave>();
            LevelData = null;
            CurrentWaveIndex = 1;
            Finish = false;
            startWave = false;
        }

        public static Level Create(LevelData levelData)
        {
            Level level = ReferencePool.Acquire<Level>();
            level.LevelData = levelData;
            level.CurrentWaveIndex = 1;
            level.Finish = false;
            level.startWave = false;
            level.updateWaveInfoTimer = 0f;
            level.waves.Clear();

            if (levelData?.WaveDatas != null)
            {
                foreach (WaveData waveData in levelData.WaveDatas)
                {
                    level.waves.Enqueue(Wave.Create(waveData));
                }
            }

            return level;
        }

        public void StartWave()
        {
            startWave = true;
        }

        public void ProcessLevel(float elapseSeconds, float realElapseSeconds)
        {
            if (!startWave || Finish)
            {
                return;
            }

            updateWaveInfoTimer += elapseSeconds;

            if (waves.Count > 0)
            {
                Wave wave = waves.Peek();

                if (updateWaveInfoTimer >= UpdateWaveInfoRate)
                {
                    GameEntry.Event.Fire(this, WaveInfoUpdateEventArgs.Create(CurrentWaveIndex, WaveCount, wave.Progress));
                    updateWaveInfoTimer -= UpdateWaveInfoRate;
                }

                wave.ProcessWave(elapseSeconds, realElapseSeconds);
                if (wave.Finish)
                {
                    wave = waves.Dequeue();
                    if (waves.Count > 0)
                    {
                        CurrentWaveIndex++;
                    }

                    GameEntry.Event.Fire(this, WaveInfoUpdateEventArgs.Create(CurrentWaveIndex, WaveCount, wave.Progress));
                    ReferencePool.Release(wave);
                }
            }
            else
            {
                Finish = true;
            }
        }

        public void Clear()
        {
            while (waves.Count > 0)
            {
                Wave wave = waves.Dequeue();
                ReferencePool.Release(wave);
            }

            waves.Clear();
            LevelData = null;
            CurrentWaveIndex = 1;
            Finish = false;
            startWave = false;
            updateWaveInfoTimer = 0f;
        }
    }
}
