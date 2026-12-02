//------------------------------------------------------------
// Game Framework
// Copyright © 2013-2021 Jiang Yin. All rights reserved.
// Homepage: https://gameframework.cn/
// Feedback: mailto:ellan@gameframework.cn
//------------------------------------------------------------
// Ported to Shefu (StarForce -> Godot/.NET). G1 BuiltinDataComponent.
// Godot 版移植为 Node。按 D2（热更链延后）：BuildInfo 仅保留占位，提供默认字典名
// 与更新表单模板路径占位；不做重逻辑装配（资源加载走 res:// 直读）。

using Godot;
using Shefu;

namespace StarForce
{
    /// <summary>
    /// 内置数据组件。
    /// </summary>
    public partial class BuiltinDataComponent : Node
    {
        /// <summary>
        /// 构建信息（D2 下仅占位）。
        /// </summary>
        public class BuildInfo
        {
            public string GameVersion = "1.0.0";
            public int InternalResourceVersion = 0;
            public string ApplicableGameVersion = "1.0.0";
            public string LatestGameVersion = "1.0.0";
            public int LatestInternalResourceVersion = 0;
            public string UpdatePrefixUri = string.Empty;
            public string[] UpdateFileList = null;
            public const string DefaultDictionaryName = "DefaultLanguage";
            public const string UpdateFormAssetName = "UpdateResourceForm";
        }

        /// <summary>
        /// 构建信息。
        /// </summary>
        public BuildInfo BuildInfoData
        {
            get;
        } = new BuildInfo();

        public override void _EnterTree()
        {
            base._EnterTree();
            GD.Print("[Shefu Demo] BuiltinData: BuildInfo initialized (game version {0}).", BuildInfoData.GameVersion);
        }
    }
}
