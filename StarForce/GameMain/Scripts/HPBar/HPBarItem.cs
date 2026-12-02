//------------------------------------------------------------
// Game Framework
// Copyright (c) 2013-2021 Jiang Yin. All rights reserved.
// Homepage: https://gameframework.cn/
//------------------------------------------------------------
// Ported to Shefu (StarForce -> Godot/.NET). G8 HP bar follow item (UI side).
// MonoBehaviour/Slider + RectTransformUtility.ScreenPointToLocalPointInRectangle
// -> Godot Control + Camera3D.UnprojectPosition. The bar eases its value toward
// the target ratio, follows the owning entity in screen space, then fades out.

using Godot;
using Shefu;
using Shefu.Runtime;

namespace StarForce
{
    /// <summary>
    /// 血条项。
    /// </summary>
    public partial class HPBarItem : Control
    {
        private const float AnimationSeconds = 0.3f;
        private const float KeepSeconds = 0.4f;
        private const float FadeOutSeconds = 0.3f;

        private TextureProgressBar m_Fill = null;
        private TargetableObject m_Owner = null;
        private int m_OwnerId = 0;
        private float m_TargetRatio = 1f;
        private float m_ShownSeconds = 0f;
        private float m_Elapsed = 0f;
        private bool m_Fading = false;

        /// <summary>
        /// 获取血条项的所有者。
        /// </summary>
        public TargetableObject Target
        {
            get { return m_Owner; }
        }

        /// <summary>
        /// 淡出完成后的回调（由组件用于回收）。
        /// </summary>
        public System.Action<HPBarItem> OnReleased { get; set; }

        public override void _Ready()
        {
            m_Fill = GetNodeOrNull<TextureProgressBar>("Fill");
        }

        /// <summary>
        /// 初始化血条项。
        /// </summary>
        public void Init(TargetableObject owner, float fromHPRatio, float toHPRatio)
        {
            if (owner == null)
            {
                Log.Error("Owner is invalid.");
                return;
            }

            m_Owner = owner;
            m_OwnerId = owner.Id;
            m_TargetRatio = toHPRatio;
            m_ShownSeconds = 0f;
            m_Elapsed = 0f;
            m_Fading = false;
            if (m_Fill != null)
            {
                m_Fill.Value = fromHPRatio;
            }

            Modulate = new Color(1f, 1f, 1f, 1f);
            Visible = true;
            Refresh();
        }

        public override void _Process(double delta)
        {
            if (!Visible)
            {
                return;
            }

            if (m_Fill != null)
            {
                float target = m_TargetRatio;
                if (m_Fill.Value < target)
                {
                    m_Fill.Value = System.Math.Min(target, m_Fill.Value + (float)delta / AnimationSeconds);
                }
                else if (m_Fill.Value > target)
                {
                    m_Fill.Value = System.Math.Max(target, m_Fill.Value - (float)delta / AnimationSeconds);
                }
            }

            // 与上游一致：血条只停留一段固定时间（动画 + 保持）就自行淡出，
            // 不跟随实体存活；所有者消失或死亡时立即淡出。
            m_ShownSeconds += (float)delta;
            bool ownerGone = m_Owner == null || m_Owner.Entity == null;
            bool dead = m_Owner != null && m_Owner.IsDead;
            bool keepElapsed = m_ShownSeconds >= AnimationSeconds + KeepSeconds;
            if (!m_Fading && (ownerGone || dead || keepElapsed))
            {
                m_Fading = true;
                m_Elapsed = 0f;
            }

            if (m_Fading)
            {
                m_Elapsed += (float)delta;
                float alpha = 1f - System.Math.Min(1f, m_Elapsed / FadeOutSeconds);
                Modulate = new Color(1f, 1f, 1f, alpha);
                if (alpha <= 0f)
                {
                    Visible = false;
                    if (OnReleased != null)
                    {
                        OnReleased(this);
                    }

                    return;
                }
            }

            Refresh();
        }

        /// <summary>
        /// 刷新血条项位置（世界坐标 -> 屏幕坐标）。
        /// </summary>
        public bool Refresh()
        {
            if (!Visible)
            {
                return false;
            }

            if (m_Owner != null && m_Owner.Entity != null)
            {
                Viewport viewport = GetViewport();
                Camera3D camera = viewport != null ? viewport.GetCamera3D() : null;
                if (camera != null)
                {
                    Vector3 worldPosition = m_Owner.Entity.GlobalPosition + new Vector3(0f, 0f, 1f);
                    Vector2 screen = camera.UnprojectPosition(worldPosition);
                    Position = screen - Size * 0.5f;
                }
            }

            return true;
        }

        /// <summary>
        /// 重置血条项以便复用。
        /// </summary>
        public void Reset()
        {
            m_Owner = null;
            m_OwnerId = 0;
            m_TargetRatio = 1f;
            m_ShownSeconds = 0f;
            m_Elapsed = 0f;
            m_Fading = false;
            if (m_Fill != null)
            {
                m_Fill.Value = 1f;
            }

            Modulate = new Color(1f, 1f, 1f, 1f);
            Visible = false;
        }
    }
}
