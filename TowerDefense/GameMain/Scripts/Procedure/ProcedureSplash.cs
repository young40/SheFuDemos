using Shefu.Fsm;
using Shefu.Procedure;
using Shefu.Resource;

namespace Flower.Procedure
{
    /// <summary>
    /// Splash 流程：按资源模式分流。Package（编辑器默认）直通 Preload；
    /// Updatable（导出包或 --hot-update）先应用本地图分片 PCK（美术通道），再进入热更检查链。
    /// </summary>
    public class ProcedureSplash : ProcedureBase
    {
        protected internal override void OnEnter(IFsm<IProcedureManager> procedureOwner)
        {
            base.OnEnter(procedureOwner);

            if (GameEntry.Resource.ResourceMode == ResourceMode.Package)
            {
                ChangeState<ProcedurePreload>(procedureOwner);
                return;
            }

            // 美术二进制（.glb/.png/.wav）无法逐资源热更，走 ADR-0009 PCK 分片通道（dev 态自动跳过）。
            GameEntry.HotUpdate?.ApplyLocalShards();

            ChangeState<ProcedureCheckVersion>(procedureOwner);
        }
    }
}
