//------------------------------------------------------------
// Game Framework
// Copyright © 2013-2021 Jiang Yin. All rights reserved.
// Homepage: https://gameframework.cn/
//------------------------------------------------------------
// Ported to Shefu (StarForce -> Godot/.NET). G8 HP bar object pool wrapper.
// MonoBehaviour ObjectBase -> Shefu.ObjectPool.ObjectBase. The target is the
// Godot HPBarItem Control; release frees it back to the scene tree.

using Godot;
using Shefu;
using Shefu.ObjectPool;

namespace StarForce
{
    /// <summary>
    /// 血条项对象。
    /// </summary>
    public class HPBarItemObject : ObjectBase
    {
        /// <summary>
        /// 创建血条项对象。
        /// </summary>
        public static HPBarItemObject Create(object target)
        {
            HPBarItemObject hpBarItemObject = ReferencePool.Acquire<HPBarItemObject>();
            hpBarItemObject.Initialize(target);
            return hpBarItemObject;
        }

        protected internal override void Release(bool isShutdown)
        {
            HPBarItem hpBarItem = Target as HPBarItem;
            if (hpBarItem == null)
            {
                return;
            }

            hpBarItem.Reset();
            hpBarItem.QueueFree();
        }
    }
}
