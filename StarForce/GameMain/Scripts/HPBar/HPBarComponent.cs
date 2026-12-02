//------------------------------------------------------------
// Game Framework
// Copyright (c) 2013-2021 Jiang Yin. All rights reserved.
// Homepage: https://gameframework.cn/
//------------------------------------------------------------
// Ported to Shefu (StarForce -> Godot/.NET). G8 HP bar component (manager side).
// Mirrors upstream GameEntry.HPBar.ShowHPBar: spawns a pooled HPBarItem that follows
// the owning entity in screen space and fades out when the entity dies/leaves.

using Godot;
using Shefu;
using Shefu.Runtime;
using System.Collections.Generic;

namespace StarForce
{
    /// <summary>
    /// 血条组件。
    /// </summary>
    public sealed partial class HPBarComponent : GameFrameworkComponent
    {
        private const string HPBarItemScenePath = "res://GameMain/UI/HPBarItem.tscn";
        private const int HPBarLayer = 128;

        private CanvasLayer m_HPBarLayer = null;
        private PackedScene m_HPBarItemScene = null;
        private readonly Dictionary<int, HPBarItem> m_ActiveHPBars = new Dictionary<int, HPBarItem>();
        private readonly Queue<HPBarItem> m_FreeHPBars = new Queue<HPBarItem>();

        /// <summary>
        /// 显示指定实体的血条变化。
        /// </summary>
        public void ShowHPBar(TargetableObject targetableObject, float fromHPRatio, float toHPRatio)
        {
            if (targetableObject == null)
            {
                return;
            }

            int id = targetableObject.Id;
            HPBarItem item = null;
            if (!m_ActiveHPBars.TryGetValue(id, out item) || item == null)
            {
                item = AcquireItem();
                if (item == null)
                {
                    return;
                }

                m_ActiveHPBars[id] = item;
            }

            item.Init(targetableObject, fromHPRatio, toHPRatio);
        }

        private HPBarItem AcquireItem()
        {
            EnsureLayer();

            HPBarItem item = null;
            if (m_FreeHPBars.Count > 0)
            {
                item = m_FreeHPBars.Dequeue();
                item.Reset();
            }
            else
            {
                if (m_HPBarItemScene == null)
                {
                    m_HPBarItemScene = GD.Load<PackedScene>(HPBarItemScenePath);
                }

                if (m_HPBarItemScene == null)
                {
                    Log.Error(string.Format("HPBar item scene '{0}' is invalid.", HPBarItemScenePath));
                    return null;
                }

                item = (HPBarItem)m_HPBarItemScene.Instantiate();
                m_HPBarLayer.AddChild(item);
            }

            item.OnReleased = (released) => ReleaseItem(released);
            return item;
        }

        private void ReleaseItem(HPBarItem item)
        {
            if (item == null)
            {
                return;
            }

            // 从活动表移除（按所有者 Id）。
            int foundId = -1;
            foreach (KeyValuePair<int, HPBarItem> pair in m_ActiveHPBars)
            {
                if (pair.Value == item)
                {
                    foundId = pair.Key;
                    break;
                }
            }

            if (foundId >= 0)
            {
                m_ActiveHPBars.Remove(foundId);
            }

            item.OnReleased = null;
            item.Reset();
            m_FreeHPBars.Enqueue(item);
        }

        private void EnsureLayer()
        {
            if (m_HPBarLayer != null)
            {
                return;
            }

            SceneTree tree = GetTree();
            if (tree == null || tree.Root == null)
            {
                return;
            }

            m_HPBarLayer = new CanvasLayer();
            m_HPBarLayer.Name = "HPBarLayer";
            m_HPBarLayer.Layer = HPBarLayer;
            tree.Root.AddChild(m_HPBarLayer);
        }
    }
}
