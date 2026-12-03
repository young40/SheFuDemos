using System.Collections.Generic;
using Shefu;
using Flower.Data;

namespace Flower.Data
{
    /// <summary>
    /// 运行时敌人波次。内部维护相对剩余生成时间。
    /// </summary>
    public class Wave : IReference
    {
        private WaveData waveData;
        private readonly Queue<float> remainingTimes = new Queue<float>();
        private readonly Queue<int> enemyIds = new Queue<int>();
        private int total;
        private float finishWaitTimer;

        public float NextWaveTime => waveData?.FinishWaitTime ?? 0f;

        public float Progress
        {
            get
            {
                if (total <= 0)
                {
                    return 1f;
                }

                return 1f - (float)enemyIds.Count / total;
            }
        }

        /// <summary>
        /// Unity parity: a wave completes only after every enemy has spawned
        /// AND FinishWaitTime has elapsed — otherwise empty waves cascade.
        /// </summary>
        public bool Finish => enemyIds.Count <= 0 && finishWaitTimer >= (waveData?.FinishWaitTime ?? 0f);

        public static Wave Create(WaveData waveData)
        {
            Wave wave = ReferencePool.Acquire<Wave>();
            wave.waveData = waveData;
            wave.remainingTimes.Clear();
            wave.enemyIds.Clear();
            wave.total = 0;
            wave.finishWaitTimer = 0f;

            if (waveData?.WaveElements != null)
            {
                float previous = 0f;
                foreach (WaveElementData element in waveData.WaveElements)
                {
                    // SpawnTime is absolute from wave start; convert to delta.
                    float delta = element.SpawnTime - previous;
                    if (delta < 0f)
                    {
                        delta = 0f;
                    }

                    previous = element.SpawnTime;
                    wave.remainingTimes.Enqueue(delta);
                    wave.enemyIds.Enqueue(element.EnemyId);
                    wave.total++;
                }
            }

            return wave;
        }

        public void ProcessWave(float elapseSeconds, float realElapseSeconds)
        {
            if (enemyIds.Count <= 0)
            {
                // All spawned: run down FinishWaitTime before the wave counts as done.
                finishWaitTimer += elapseSeconds;
                return;
            }

            // Consume elapsed time against the front of the queue.
            float remainingElapsed = elapseSeconds;
            while (enemyIds.Count > 0)
            {
                float front = remainingTimes.Peek();
                if (front > remainingElapsed)
                {
                    // Keep reduced timer at the front; Queue has no in-place update.
                    remainingTimes.Dequeue();
                    List<float> times = new List<float>(remainingTimes.Count + 1)
                    {
                        front - remainingElapsed
                    };
                    times.AddRange(remainingTimes);
                    remainingTimes.Clear();
                    foreach (float t in times)
                    {
                        remainingTimes.Enqueue(t);
                    }

                    break;
                }

                remainingElapsed -= front;
                remainingTimes.Dequeue();
                int enemyId = enemyIds.Dequeue();
                GameEntry.Event.FireNow(this, SpawnEnemyEventArgs.Create(enemyId));
            }
        }

        public void Clear()
        {
            remainingTimes.Clear();
            enemyIds.Clear();
            waveData = null;
            total = 0;
            finishWaitTimer = 0f;
        }
    }
}
