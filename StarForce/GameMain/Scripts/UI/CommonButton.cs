//------------------------------------------------------------
// Game Framework
// Copyright (c) 2013-2021 Jiang Yin. All rights reserved.
// Homepage: https://gameframework.cn/
//------------------------------------------------------------
// Ported to Shefu (StarForce -> Godot/.NET). G4 CommonButton.
// Unity IPointer*Handler + CanvasGroup alpha -> Godot Control mouse signals and a
// Modulate alpha tween. Exposes Hover/Click signals for parent UI forms to subscribe.

using Godot;
using Shefu;
using Shefu.Runtime;

namespace StarForce
{
    /// <summary>
    /// 通用按钮。
    /// </summary>
    public partial class CommonButton : Control
    {
        private const float FadeTime = 0.3f;
        private const float OnHoverAlpha = 0.7f;
        private const float OnClickAlpha = 0.6f;

        /// <summary>
        /// 鼠标进入按钮时触发。
        /// </summary>
        [Signal]
        public delegate void HoverEventHandler();

        /// <summary>
        /// 鼠标点击按钮时触发。
        /// </summary>
        [Signal]
        public delegate void ClickEventHandler();

        private Tween m_Tween = null;

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Stop;
            MouseEntered += OnMouseEntered;
            MouseExited += OnMouseExited;
            GuiInput += OnGuiInput;
        }

        private void OnMouseEntered()
        {
            FadeToAlpha(OnHoverAlpha);
            EmitSignal("Hover");
        }

        private void OnMouseExited()
        {
            FadeToAlpha(1f);
        }

        private void OnGuiInput(InputEvent @event)
        {
            if (@event is InputEventMouseButton mouseButton)
            {
                if (mouseButton.ButtonIndex != MouseButton.Left)
                {
                    return;
                }

                if (mouseButton.Pressed)
                {
                    Modulate = new Color(1f, 1f, 1f, OnClickAlpha);
                    EmitSignal("Click");
                }
                else
                {
                    Modulate = new Color(1f, 1f, 1f, OnHoverAlpha);
                }
            }
        }

        private void FadeToAlpha(float alpha)
        {
            if (m_Tween != null)
            {
                m_Tween.Kill();
            }

            m_Tween = CreateTween();
            m_Tween.TweenProperty(this, "modulate", new Color(1f, 1f, 1f, alpha), FadeTime);
        }
    }
}
