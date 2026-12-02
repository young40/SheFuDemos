//------------------------------------------------------------
// Game Framework
// Copyright (c) 2013-2021 Jiang Yin. All rights reserved.
// Homepage: https://gameframework.cn/
//------------------------------------------------------------
// Ported to Shefu (StarForce -> Godot/.NET). G6 survival game mode.
// Spawns one asteroid roughly every second at a random point inside the enemy-spawn
// boundary supplied by ScrollableBackground.

using Godot;
using Shefu;
using Shefu.DataTable;
using Shefu.Runtime;

namespace StarForce
{
    /// <summary>
    /// 生存模式。
    /// </summary>
    public class SurvivalGame : GameBase
    {
        private float m_ElapseSeconds = 0f;

        public override GameMode GameMode
        {
            get
            {
                return GameMode.Survival;
            }
        }

        public override void Update(float elapseSeconds, float realElapseSeconds)
        {
            base.Update(elapseSeconds, realElapseSeconds);

            m_ElapseSeconds += elapseSeconds;
            if (m_ElapseSeconds >= 1f)
            {
                m_ElapseSeconds = 0f;

                EntityComponent entityComponent = Shefu.Runtime.GameEntry.GetComponent<EntityComponent>();
                IDataTable<DRAsteroid> dtAsteroid = Shefu.Runtime.GameEntry.GetComponent<DataTableComponent>().GetDataTable<DRAsteroid>();
                if (dtAsteroid == null || dtAsteroid.Count <= 0)
                {
                    return;
                }

                Vector3 randomPosition = SceneBackground != null
                    ? SceneBackground.GetRandomEnemySpawnPosition()
                    : new Vector3(0f, 0f, 0f);
                int typeId = 60000 + (int)(GD.Randf() * dtAsteroid.Count);

                entityComponent.ShowAsteroid(new AsteroidData(entityComponent.GenerateSerialId(), typeId)
                {
                    Position = randomPosition,
                });
            }
        }
    }
}
