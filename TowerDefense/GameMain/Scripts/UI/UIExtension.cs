using Godot;
using Shefu;
using Shefu.DataTable;
using Shefu.Runtime;
using Shefu.UI;
using Flower.Data;
using System.Linq;

namespace Flower
{
    /// <summary>
    /// 界面扩展：按 UIFormId 打开/查询表单。
    /// </summary>
    public static class UIExtension
    {
        private static int? downloadFormId = null;

        public static void FadeToAlpha(this Control control, float alpha, float duration)
        {
            if (control == null)
            {
                return;
            }

            if (duration <= 0f)
            {
                Color modulate = control.Modulate;
                modulate.A = alpha;
                control.Modulate = modulate;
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

        public static void SmoothValue(this Slider slider, float value, float duration)
        {
            if (slider == null)
            {
                return;
            }

            if (duration <= 0f)
            {
                slider.Value = value;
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

        public static bool HasUIForm(this UIComponent uiComponent, EnumUIForm uiFormId, string uiGroupName = null)
        {
            return uiComponent.HasUIForm((int)uiFormId, uiGroupName);
        }

        public static bool HasUIForm(this UIComponent uiComponent, int uiFormId, string uiGroupName = null)
        {
            if (GetUIForm(uiComponent, uiFormId, uiGroupName) != null)
            {
                return true;
            }

            // Fallback: scan loaded forms by scene filename / partial path.
            UIData uiData = GameEntry.Data.GetData<DataUI>().GetUIData(uiFormId);
            if (uiData == null)
            {
                return false;
            }

            string assetName = NormalizeAsset(uiData.AssetPath);
            IUIForm[] loaded = uiComponent.GetAllLoadedUIForms();
            foreach (IUIForm form in loaded)
            {
                if (form == null || string.IsNullOrEmpty(form.UIFormAssetName))
                {
                    continue;
                }

                if (form.UIFormAssetName == assetName
                    || form.UIFormAssetName.EndsWith("/" + System.IO.Path.GetFileName(assetName)))
                {
                    return true;
                }
            }

            return false;
        }

        public static UIFormLogic GetUIForm(this UIComponent uiComponent, EnumUIForm uiFormId, string uiGroupName = null)
        {
            return uiComponent.GetUIForm((int)uiFormId, uiGroupName);
        }

        public static UIFormLogic GetUIForm(this UIComponent uiComponent, int uiFormId, string uiGroupName = null)
        {
            UIData uiData = GameEntry.Data.GetData<DataUI>().GetUIData(uiFormId);
            if (uiData == null)
            {
                return null;
            }

            string assetName = NormalizeAsset(uiData.AssetPath);
            IUIForm uiForm = null;

            if (!string.IsNullOrEmpty(uiGroupName))
            {
                IUIGroup uiGroup = uiComponent.GetUIGroup(uiGroupName);
                if (uiGroup != null)
                {
                    uiForm = uiGroup.GetUIForm(assetName);
                }
            }
            else
            {
                uiForm = uiComponent.GetUIForm(assetName);
            }

            if (uiForm is UIFormLogic formLogic)
            {
                return formLogic;
            }

            // Fallback scan by asset name / filename among loaded forms.
            string fileName = System.IO.Path.GetFileName(assetName);
            foreach (IUIForm form in uiComponent.GetAllLoadedUIForms())
            {
                if (form == null || string.IsNullOrEmpty(form.UIFormAssetName))
                {
                    continue;
                }

                if (form.UIFormAssetName == assetName
                    || form.UIFormAssetName.EndsWith("/" + fileName)
                    || form.UIFormAssetName == fileName)
                {
                    return form as UIFormLogic
                        ?? (form.Handle as Node)?.FindChildren("*", "Control", true, false).OfType<UIFormLogic>().FirstOrDefault()
                        ?? (form.Handle as Control)?.FindChild("*", true, false) as UIFormLogic;
                }
            }

            return null;
        }

        public static void OpenDownloadForm(this UIComponent uiComponent, object userData = null)
        {
            if (downloadFormId == null)
            {
                downloadFormId = uiComponent.OpenUIForm((int)EnumUIForm.UIDownloadForm, userData);
            }
        }

        /// <summary>
        /// 获取已打开的下载速度界面实例（未打开时返回 null）。
        /// </summary>
        public static UIDownloadForm GetDownloadForm(this UIComponent uiComponent)
        {
            if (downloadFormId == null)
            {
                return null;
            }

            return uiComponent.GetUIForm(downloadFormId.Value) as UIDownloadForm;
        }

        private static int? updateFormId = null;

        /// <summary>
        /// 打开（或更新文案）资源更新提示界面。
        /// </summary>
        public static void OpenUpdateForm(this UIComponent uiComponent, string message)
        {
            if (updateFormId == null)
            {
                updateFormId = uiComponent.OpenUIForm((int)EnumUIForm.UIUpdateResourceForm, message);
                return;
            }

            UIUpdateResourceForm form = uiComponent.GetUIForm(updateFormId.Value) as UIUpdateResourceForm;
            if (form != null)
            {
                form.SetMessage(message);
            }
            else
            {
                updateFormId = uiComponent.OpenUIForm((int)EnumUIForm.UIUpdateResourceForm, message);
            }
        }

        public static void CloseUpdateForm(this UIComponent uiComponent)
        {
            if (updateFormId == null)
            {
                return;
            }

            IUIForm uiForm = uiComponent.GetUIForm(updateFormId.Value);
            if (uiForm != null)
            {
                uiComponent.CloseUIForm(uiForm);
            }

            updateFormId = null;
        }

        public static void CloseDownloadForm(this UIComponent uiComponent)
        {
            if (downloadFormId != null)
            {
                IUIForm uiForm = uiComponent.GetUIForm(downloadFormId.Value);
                if (uiForm != null)
                {
                    uiComponent.CloseUIForm(uiForm);
                }

                downloadFormId = null;
            }
        }

        public static void CloseUIForm(this UIComponent uiComponent, UIFormLogic uiFormLogic)
        {
            if (uiFormLogic is UIFormLogic formLogic && formLogic.UIForm != null)
            {
                uiComponent.CloseUIForm(formLogic.UIForm);
            }
        }

        public static int? OpenUIForm(this UIComponent uiComponent, EnumUIForm uiFormId, object userData = null)
        {
            return uiComponent.OpenUIForm((int)uiFormId, userData);
        }

        public static int? OpenUIForm(this UIComponent uiComponent, int uiFormId, object userData = null)
        {
            UIData uiData = GameEntry.Data.GetData<DataUI>().GetUIData(uiFormId);
            if (uiData == null)
            {
                Log.Warning("Can not load UI form '{0}' from data table.", uiFormId.ToString());
                return null;
            }

            string assetName = NormalizeAsset(uiData.AssetPath);
            string groupName = uiData.UIGroupData.Name;

            if (!uiComponent.HasUIGroup(groupName))
            {
                uiComponent.AddUIGroup(groupName, uiData.UIGroupData.Depth);
            }

            if (!uiData.AllowMultiInstance)
            {
                if (uiComponent.IsLoadingUIForm(assetName))
                {
                    return null;
                }

                if (uiComponent.HasUIForm(assetName))
                {
                    return null;
                }
            }

            // Prefer direct PackedScene open (StarForce path) — more reliable than
            // ResourceManager name loads when resource groups are not initialized.
            if (ResourceLoader.Exists(assetName))
            {
                PackedScene packedScene = GD.Load<PackedScene>(assetName);
                if (packedScene != null)
                {
                    int serialId = uiComponent.OpenUIForm(packedScene, groupName, userData);
                    return serialId;
                }
            }

            return uiComponent.OpenUIForm(assetName, groupName, Constant.AssetPriority.UIFormAsset, uiData.PauseCoveredUIForm, userData);
        }

        private static string NormalizeAsset(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath))
            {
                return assetPath;
            }

            if (assetPath.StartsWith("res://") || assetPath.StartsWith("user://"))
            {
                return assetPath;
            }

            return "res://" + assetPath;
        }
    }
}
