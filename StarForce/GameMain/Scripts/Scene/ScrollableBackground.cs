//------------------------------------------------------------
// Game Framework
// Copyright (c) 2013-2021 Jiang Yin. All rights reserved.
// Homepage: https://gameframework.cn/
//------------------------------------------------------------
// Ported to Shefu (StarForce -> Godot/.NET). G6 scrollable background + boundaries.
// MonoBehaviour -> Godot Node3D; BoxCollider boundaries -> Area3D + CollisionShape3D.
// The VisibleBoundary hosts a HideByBoundary child (wired in the scene) that recycles
// entities that leave the play area.

using Godot;
using System;

namespace StarForce
{
    /// <summary>
    /// 可滚动背景，含 3 个边界区域：可见/玩家移动/敌人生成。
    /// </summary>
    [GlobalClass]
    public partial class ScrollableBackground : Node3D
    {
        [Export]
        private float m_ScrollSpeed = -0.25f;

        [Export]
        private float m_TileSize = 30f;

        private float m_Elapsed = 0f;
        private Node3D m_Background;
        private Vector3 m_StartPosition;
        private Area3D m_VisibleBoundary;
        private Area3D m_PlayerMoveBoundary;
        private Area3D m_EnemySpawnBoundary;

        public Area3D VisibleBoundary
        {
            get { return m_VisibleBoundary; }
        }

        public Area3D PlayerMoveBoundary
        {
            get { return m_PlayerMoveBoundary; }
        }

        public Area3D EnemySpawnBoundary
        {
            get { return m_EnemySpawnBoundary; }
        }

        public override void _Ready()
        {
            m_Background = GetNodeOrNull<Node3D>("Background");
            m_StartPosition = m_Background != null ? m_Background.GlobalPosition : GlobalPosition;

            m_VisibleBoundary = GetNodeOrNull<Area3D>("VisibleBoundary");
            m_PlayerMoveBoundary = GetNodeOrNull<Area3D>("PlayerMoveBoundary");
            m_EnemySpawnBoundary = GetNodeOrNull<Area3D>("EnemySpawnBoundary");
        }

        public override void _Process(double delta)
        {
            if (m_Background == null)
            {
                return;
            }

            // Accumulate real elapsed time. Using Engine.GetProcessFrames() * delta is wrong:
            // a frame-time spike (GC, first spawn, asset stream) multiplies the spike by the
            // frame count, teleporting the background for one frame and snapping back — a visible
            // single "shake". Accumulating delta keeps the scroll framerate-independent and
            // hitch-resistant (a hitch just advances the scroll by the correct amount).
            m_Elapsed += (float)delta;
            float time = m_Elapsed;
            float t = time * m_ScrollSpeed;
            float newPosition = t - Mathf.Floor(t / m_TileSize) * m_TileSize;
            Vector3 position = m_Background.GlobalPosition;
            position.Z = m_StartPosition.Z + newPosition;
            m_Background.GlobalPosition = position;
        }

        /// <summary>
        /// 在敌人生成边界盒内取一个随机世界坐标。
        /// </summary>
        public Vector3 GetRandomEnemySpawnPosition()
        {
            if (m_EnemySpawnBoundary == null)
            {
                return GlobalPosition;
            }

            CollisionShape3D collisionShape = m_EnemySpawnBoundary.GetNodeOrNull<CollisionShape3D>("CollisionShape3D");
            if (collisionShape == null)
            {
                return m_EnemySpawnBoundary.GlobalPosition;
            }

            BoxShape3D box = collisionShape.Shape as BoxShape3D;
            if (box == null)
            {
                return m_EnemySpawnBoundary.GlobalPosition;
            }

            Vector3 extents = box.Size * 0.5f;
            Vector3 center = m_EnemySpawnBoundary.GlobalPosition;
            float x = center.X + (float)(GD.Randf() * 2.0 - 1.0) * extents.X;
            float z = center.Z + (float)(GD.Randf() * 2.0 - 1.0) * extents.Z;
            return new Vector3(x, 0f, z);
        }
    }
}
