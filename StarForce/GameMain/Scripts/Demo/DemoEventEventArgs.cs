//------------------------------------------------------------
// Shefu L3 demo — custom game event args.
//
// Small, self-contained example of defining and firing a custom event through
// the Shefu EventComponent bus. It needs no asset or resource-version-list layer,
// so it runs headless today and proves the L2 event bus is wired end-to-end.
//------------------------------------------------------------

using Shefu.Event;

namespace StarForce.Demo
{
    /// <summary>
    /// 演示用自定义事件参数：通过 Shefu 的 EventComponent 事件总线派发，
    /// 用于验证 L2 事件总线在无任何资源/资源清单层的情况下即可在无头模式工作。
    /// </summary>
    public sealed class DemoEventEventArgs : GameEventArgs
    {
        /// <summary>
        /// 演示事件编号。
        /// </summary>
        public static readonly int EventId = typeof(DemoEventEventArgs).GetHashCode();

        /// <summary>
        /// 获取演示消息。
        /// </summary>
        public string Message
        {
            get;
            private set;
        }

        /// <summary>
        /// 获取演示事件编号。
        /// </summary>
        public override int Id
        {
            get
            {
                return EventId;
            }
        }

        /// <summary>
        /// 创建演示事件。
        /// </summary>
        /// <param name="message">演示消息。</param>
        /// <returns>创建的演示事件。</returns>
        public static DemoEventEventArgs Create(string message)
        {
            DemoEventEventArgs args = new DemoEventEventArgs();
            args.Message = message;
            return args;
        }

        /// <summary>
        /// 清理演示事件。
        /// </summary>
        public override void Clear()
        {
            Message = string.Empty;
        }
    }
}
