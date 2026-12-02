//------------------------------------------------------------
// Game Framework
// Copyright (c) 2013-2021 Jiang Yin. All rights reserved.
// Homepage: https://gameframework.cn/
//------------------------------------------------------------
// Ported to Shefu (StarForce -> Godot/.NET). G6 gameplay base.
// MonoBehaviour-coupled singleton -> plain C# game object driven by ProcedureMain.
// Entity spawn events arrive via the L2 EventComponent bus; the player aircraft logic
// is resolved from the spawned entity's node tree.

using Godot;
using Shefu;
using Shefu.Event;
using Shefu.Runtime;
using System;

namespace StarForce
{
    /// <summary>
    /// 游戏基类（玩法基类）。
    /// </summary>
    public abstract class GameBase
    {
        public abstract GameMode GameMode
        {
            get;
        }

        protected ScrollableBackground SceneBackground
        {
            get;
            private set;
        }

        public bool GameOver
        {
            get;
            protected set;
        }

        private MyAircraft m_MyAircraft = null;

        public virtual void Initialize()
        {
            EventComponent eventComponent = Shefu.Runtime.GameEntry.GetComponent<EventComponent>();
            eventComponent.Subscribe(Shefu.Runtime.ShowEntitySuccessEventArgs.EventId, OnShowEntitySuccess);
            eventComponent.Subscribe(Shefu.Runtime.ShowEntityFailureEventArgs.EventId, OnShowEntityFailure);

            SceneBackground = FindSceneNode<ScrollableBackground>();
            if (SceneBackground == null)
            {
                Log.Warning("Can not find scene background.");
                return;
            }

            // HideByBoundary is wired onto the VisibleBoundary Area3D inside the
            // ScrollableBackground scene, so no GetOrAddComponent step is needed here.

            EntityComponent entityComponent = Shefu.Runtime.GameEntry.GetComponent<EntityComponent>();
            entityComponent.ShowMyAircraft(new MyAircraftData(entityComponent.GenerateSerialId(), 10000)
            {
                Name = "My Aircraft",
                Position = Vector3.Zero,
            });

            GameOver = false;
            m_MyAircraft = null;
        }

        public virtual void Shutdown()
        {
            EventComponent eventComponent = Shefu.Runtime.GameEntry.GetComponent<EventComponent>();
            eventComponent.Unsubscribe(Shefu.Runtime.ShowEntitySuccessEventArgs.EventId, OnShowEntitySuccess);
            eventComponent.Unsubscribe(Shefu.Runtime.ShowEntityFailureEventArgs.EventId, OnShowEntityFailure);
        }

        public virtual void Update(float elapseSeconds, float realElapseSeconds)
        {
            if (m_MyAircraft != null && m_MyAircraft.IsDead)
            {
                GameOver = true;
                return;
            }
        }

        protected virtual void OnShowEntitySuccess(object sender, GameEventArgs e)
        {
            if (e is Shefu.Runtime.ShowEntitySuccessEventArgs ne)
            {
                Node entityNode = ne.Entity != null ? ne.Entity.Handle as Node : null;
                MyAircraft myAircraft = FindChildOfType<MyAircraft>(entityNode);
                if (myAircraft != null)
                {
                    m_MyAircraft = myAircraft;
                }
            }
        }

        protected virtual void OnShowEntityFailure(object sender, GameEventArgs e)
        {
            if (e is Shefu.Runtime.ShowEntityFailureEventArgs ne)
            {
                Log.Warning("Show entity failure with error message '{0}'.", ne.ErrorMessage);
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
