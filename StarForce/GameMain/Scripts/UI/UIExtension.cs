//------------------------------------------------------------
// Game Framework
// Copyright (c) 2013-2021 Jiang Yin. All rights reserved.
// Homepage: https://gameframework.cn/
//------------------------------------------------------------
// Ported to Shefu (StarForce -> Godot/.NET). G4 UI extension helpers.
// Coroutine-based fades become Godot Tween-based helpers; the form-id overloads
// resolve the asset name from DRUIForm and forward to UIComponent.

using Godot;
using Shefu;
using Shefu.DataTable;
using Shefu.Runtime;
using Shefu.UI;
using System;
using System.Collections.Generic;

namespace StarForce
{
    /// <summary>
    /// 界面扩展。
    /// </summary>
    public static class UIExtension
    {
        // 直载模式下 L1 以 “<dev>” 作为界面资源名，无法按名判重；这里按界面编号记录最近
        // 一次打开的序列号，用于 AllowMultiInstance=false 的界面判重与查询。
        private static readonly Dictionary<int, int> s_OpenUIFormSerialIds = new Dictionary<int, int>();

        /// <summary>
        /// 平滑淡入淡出控件透明度（替代上游 CanvasGroup 协程）。
        /// </summary>
        public static void FadeToAlpha(this Control control, float alpha, float duration)
        {
            if (control == null || duration <= 0f)
            {
                if (control != null)
                {
                    Color modulate = control.Modulate;
                    modulate.A = alpha;
                    control.Modulate = modulate;
                }

                return;
            }

            SceneTree tree = control.GetTree();
            if (tree == null)
            {
                return;
            }

            Tween tween = tree.CreateTween();
            tween.TweenProperty(control, "modulate:a", alpha, duration);
        }

        /// <summary>
        /// 平滑设置滑块数值（替代上游 Slider 协程）。
        /// </summary>
        public static void SmoothValue(this Slider slider, float value, float duration)
        {
            if (slider == null || duration <= 0f)
            {
                if (slider != null)
                {
                    slider.Value = value;
                }

                return;
            }

            SceneTree tree = slider.GetTree();
            if (tree == null)
            {
                return;
            }

            Tween tween = tree.CreateTween();
            tween.TweenProperty(slider, "value", value, duration);
        }

        private static DRUIForm GetDRUIForm(int uiFormId)
        {
            IDataTable<DRUIForm> dtUIForm = Shefu.Runtime.GameEntry.GetComponent<DataTableComponent>().GetDataTable<DRUIForm>();
            return dtUIForm.GetDataRow(uiFormId);
        }

        public static bool HasUIForm(this UIComponent uiComponent, UIFormId uiFormId, string uiGroupName = null)
        {
            return uiComponent.HasUIForm((int)uiFormId, uiGroupName);
        }

        public static bool HasUIForm(this UIComponent uiComponent, int uiFormId, string uiGroupName = null)
        {
            // 开发者直载模式下界面不以资源名登记（见 OpenUIForm），故按序列号判存。
            if (!string.IsNullOrEmpty(uiGroupName))
            {
                IUIGroup group = uiComponent.GetUIGroup(uiGroupName);
                if (group == null)
                {
                    return false;
                }
            }

            if (s_OpenUIFormSerialIds.TryGetValue(uiFormId, out int serialId))
            {
                if (uiComponent.HasUIForm(serialId))
                {
                    return true;
                }

                s_OpenUIFormSerialIds.Remove(uiFormId);
            }

            return false;
        }

        public static IUIForm GetUIForm(this UIComponent uiComponent, UIFormId uiFormId, string uiGroupName = null)
        {
            return uiComponent.GetUIForm((int)uiFormId, uiGroupName);
        }

        public static IUIForm GetUIForm(this UIComponent uiComponent, int uiFormId, string uiGroupName = null)
        {
            if (!uiComponent.HasUIForm(uiFormId, uiGroupName))
            {
                return null;
            }

            return uiComponent.GetUIForm(s_OpenUIFormSerialIds[uiFormId]);
        }

        public static void CloseUIForm(this UIComponent uiComponent, IUIForm uiForm)
        {
            uiComponent.CloseUIForm(uiForm);
        }

        public static int? OpenUIForm(this UIComponent uiComponent, UIFormId uiFormId, object userData = null)
        {
            return uiComponent.OpenUIForm((int)uiFormId, userData);
        }

        public static int? OpenUIForm(this UIComponent uiComponent, int uiFormId, object userData = null)
        {
            DRUIForm drUIForm = GetDRUIForm(uiFormId);
            if (drUIForm == null)
            {
                Log.Warning("Can not load UI form '{0}' from data table.", uiFormId.ToString());
                return null;
            }

            // 单实例界面：已经打开时不再重复打开（上游靠资源名判重，直载模式改用序列号）。
            if (!drUIForm.AllowMultiInstance && uiComponent.HasUIForm(uiFormId, drUIForm.UIGroupName))
            {
                return null;
            }

            // 资源清单就绪前按 res:// 路径直载 PackedScene（与 ProcedureMenu 打开主菜单一致）。
            PackedScene uiFormScene = GD.Load<PackedScene>(AssetUtility.GetUIFormAsset(drUIForm.AssetName));
            if (uiFormScene == null)
            {
                Log.Warning("Can not load UI form asset '{0}'.", drUIForm.AssetName);
                return null;
            }

            int serialId = uiComponent.OpenUIForm(uiFormScene, drUIForm.UIGroupName, drUIForm.PauseCoveredUIForm, userData);
            s_OpenUIFormSerialIds[uiFormId] = serialId;
            return serialId;
        }

        /// <summary>
        /// 关闭按界面编号打开的界面。
        /// </summary>
        public static void CloseUIForm(this UIComponent uiComponent, UIFormId uiFormId)
        {
            uiComponent.CloseUIForm((int)uiFormId);
        }

        public static void CloseUIForm(this UIComponent uiComponent, int uiFormId)
        {
            if (!s_OpenUIFormSerialIds.TryGetValue(uiFormId, out int serialId))
            {
                return;
            }

            s_OpenUIFormSerialIds.Remove(uiFormId);
            if (uiComponent.HasUIForm(serialId))
            {
                uiComponent.CloseUIForm(serialId);
            }
        }

        /// <summary>
        /// 打开对话框。按 D2 本地化策略不走原生对话框，直接打开 DialogForm 界面。
        /// </summary>
        public static void OpenDialog(this UIComponent uiComponent, DialogParams dialogParams)
        {
            uiComponent.OpenUIForm(UIFormId.DialogForm, dialogParams);
        }

        /// <summary>
        /// 播放界面点击音效（UISound 表：10001 = click）。
        /// </summary>
        public static void PlayClickSound()
        {
            SoundComponent soundComponent = Shefu.Runtime.GameEntry.GetComponent<SoundComponent>();
            if (soundComponent != null)
            {
                SoundExtension.PlayUISound(soundComponent, Constant.UISoundId.Click);
            }
        }
    }
}
