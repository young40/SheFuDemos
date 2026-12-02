//------------------------------------------------------------
// Game Framework
// Copyright (c) 2013-2021 Jiang Yin. All rights reserved.
// Homepage: https://gameframework.cn/
//------------------------------------------------------------
// Ported to Shefu (StarForce -> Godot/.NET). G6 out-of-bounds recycler.
// OnTriggerExit -> Area3D.AreaExited. Walks up from the exiting area to find the
// owning entity and hides it through EntityComponent; unknown nodes are logged and
// left alone (non-destructive fallback).

using Godot;
using Shefu;
using Shefu.Entity;
using Shefu.Runtime;

namespace StarForce
{
    /// <summary>
    /// 出界回收。挂在背景的 VisibleBoundary 区域上。
    /// </summary>
    [GlobalClass]
    public partial class HideByBoundary : Node
    {
        private Area3D m_Area;

        public override void _Ready()
        {
            m_Area = GetParent() as Area3D;
            if (m_Area != null)
            {
                m_Area.AreaExited += OnAreaExited;
            }
            else
            {
                Log.Warning("HideByBoundary must be a child of an Area3D.");
            }
        }

        private void OnAreaExited(Area3D area)
        {
            if (area == null)
            {
                return;
            }

            Node node = area;
            while (node != null)
            {
                if (node is IEntity entity)
                {
                    EntityComponent entityComponent = Shefu.Runtime.GameEntry.GetComponent<EntityComponent>();
                    if (entityComponent != null && entityComponent.HasEntity(entity.Id))
                    {
                        entityComponent.HideEntity(entity);
                    }

                    return;
                }

                node = node.GetParent();
            }

            Log.Warning("Unknown area '{0}' exited the boundary; expected an entity.", area.Name);
        }
    }
}
