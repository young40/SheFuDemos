//------------------------------------------------------------
// Game Framework
// Copyright (c) 2013-2021 Jiang Yin. All rights reserved.
// Homepage: https://gameframework.cn/
//------------------------------------------------------------
// Ported to Shefu (StarForce -> Godot/.NET). L3 entity logic.
// Mouse input -> world point on the entity's Z plane (ScreenToWorldPoint analogue via
// Camera3D ray projection). Fires weapons while a mouse button is held.

using System.Linq;
using Godot;
using Shefu;
using Shefu.Runtime;

namespace StarForce
{
    /// <summary>
    /// 玩家飞机类。
    /// </summary>
    public partial class MyAircraft : Aircraft
    {
        private ScrollableBackground m_SceneBackground = null;
        private Vector2 m_PlayerMoveHalf = new Vector2(20f, 20f);
        private Vector3 m_PlayerMoveCenter = Vector3.Zero;

        public override void OnShow(object userData)
        {
            base.OnShow(userData);

            ApplyShipTexture();

            m_SceneBackground = FindSceneNode<ScrollableBackground>();
            if (m_SceneBackground != null)
            {
                Area3D boundary = m_SceneBackground.PlayerMoveBoundary;
                CollisionShape3D collisionShape = boundary != null ? boundary.GetNodeOrNull<CollisionShape3D>("CollisionShape3D") : null;
                BoxShape3D box = collisionShape != null ? collisionShape.Shape as BoxShape3D : null;
                if (box != null)
                {
                    m_PlayerMoveHalf = new Vector2(box.Size.X * 0.5f, box.Size.Z * 0.5f);
                    m_PlayerMoveCenter = boundary.GlobalPosition;
                }
            }
        }

        private void ApplyShipTexture()
        {
            Texture2D albedo = ResourceLoader.Load<Texture2D>("res://GameMain/Textures/vehicle_playerShip_orange_dff.png");
            if (albedo == null)
            {
                return;
            }

            MeshInstance3D mesh = FindMeshInstance(Entity);
            if (mesh == null)
            {
                return;
            }

            StandardMaterial3D material = new StandardMaterial3D();
            material.AlbedoTexture = albedo;
            Texture2D normal = ResourceLoader.Load<Texture2D>("res://GameMain/Textures/vehicle_playerShip_orange_nrm.png");
            if (normal != null)
            {
                material.NormalEnabled = true;
                material.NormalTexture = normal;
            }

            mesh.MaterialOverride = material;
        }

        public override void OnUpdate(float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(elapseSeconds, realElapseSeconds);

            if (m_AircraftData == null)
            {
                return;
            }

            Viewport viewport = GetViewport();
            Camera3D camera = viewport.GetCamera3D();
            if (camera == null)
            {
                return;
            }

            Vector2 mousePosition = viewport.GetMousePosition();
            Vector3 rayOrigin = camera.ProjectRayOrigin(mousePosition);
            Vector3 rayNormal = camera.ProjectRayNormal(mousePosition);
            float planeY = Entity.GlobalPosition.Y;
            if (Mathf.Abs(rayNormal.Y) < 1e-6f)
            {
                return;
            }

            float t = (planeY - rayOrigin.Y) / rayNormal.Y;
            Vector3 target = rayOrigin + rayNormal * t;
            target.Y = planeY;

            float speed = m_AircraftData.Speed;
            Vector3 current = Entity.GlobalPosition;
            Vector3 toTarget = target - current;
            float distance = toTarget.Length();
            float maxStep = speed * elapseSeconds;
            if (distance > maxStep && distance > 1e-6f)
            {
                toTarget = toTarget / distance * maxStep;
            }

            Vector3 next = current + toTarget;
            next.X = Mathf.Clamp(next.X, m_PlayerMoveCenter.X - m_PlayerMoveHalf.X, m_PlayerMoveCenter.X + m_PlayerMoveHalf.X);
            next.Z = Mathf.Clamp(next.Z, m_PlayerMoveCenter.Z - m_PlayerMoveHalf.Y, m_PlayerMoveCenter.Z + m_PlayerMoveHalf.Y);
            Entity.GlobalPosition = next;

            if (Input.IsMouseButtonPressed(MouseButton.Left) || Input.IsMouseButtonPressed(MouseButton.Right)
                || OS.GetCmdlineUserArgs().Contains("--autofire"))
            {
                TryAttack();
            }
        }

        private static T FindSceneNode<T>() where T : Node
        {
            SceneTree tree = Engine.GetMainLoop() as SceneTree;
            if (tree == null || tree.Root == null)
            {
                return null;
            }

            return FindChildOfType<T>(tree.Root);
        }

        private static T FindChildOfType<T>(Node node) where T : class
        {
            if (node == null)
            {
                return null;
            }

            if (node is T t)
            {
                return t;
            }

            foreach (Node child in node.GetChildren())
            {
                T found = FindChildOfType<T>(child);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }
    }
}
