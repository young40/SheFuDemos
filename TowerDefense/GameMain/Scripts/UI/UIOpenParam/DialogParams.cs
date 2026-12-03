using Godot;
using Shefu;

namespace Flower
{
    /// <summary>
    /// 对话框打开参数（通用占位，供后续带确认/取消回调的对话框复用）。
    /// </summary>
    public class DialogParams : IReference
    {
        public string Title { get; private set; }
        public string Message { get; private set; }
        public string ConfirmText { get; private set; }
        public string CancelText { get; private set; }
        public System.Action OnConfirm { get; private set; }
        public System.Action OnCancel { get; private set; }

        public static DialogParams Create(
            string title,
            string message,
            string confirmText = "OK",
            string cancelText = "Cancel",
            System.Action onConfirm = null,
            System.Action onCancel = null)
        {
            DialogParams dialogParams = ReferencePool.Acquire<DialogParams>();
            dialogParams.Title = title;
            dialogParams.Message = message;
            dialogParams.ConfirmText = confirmText;
            dialogParams.CancelText = cancelText;
            dialogParams.OnConfirm = onConfirm;
            dialogParams.OnCancel = onCancel;
            return dialogParams;
        }

        public void Clear()
        {
            Title = null;
            Message = null;
            ConfirmText = null;
            CancelText = null;
            OnConfirm = null;
            OnCancel = null;
        }
    }
}
