using Shefu;
using Shefu.Event;

namespace Flower
{
    /// <summary>
    /// 热更新失败界面上的「重试」按钮事件：由 UIUpdateResourceForm 发出，
    /// 当前失败步骤的流程订阅后重新发起该步骤。
    /// </summary>
    public class HotUpdateRetryEventArgs : GameEventArgs
    {
        public static readonly int EventId = typeof(HotUpdateRetryEventArgs).GetHashCode();

        public HotUpdateRetryEventArgs()
        {
        }

        public override int Id
        {
            get
            {
                return EventId;
            }
        }

        public static HotUpdateRetryEventArgs Create()
        {
            return ReferencePool.Acquire<HotUpdateRetryEventArgs>();
        }

        public override void Clear()
        {
        }
    }
}
