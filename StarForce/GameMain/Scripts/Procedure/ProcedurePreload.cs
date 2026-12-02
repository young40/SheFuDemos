//------------------------------------------------------------
// Shefu L3 demo. Port of StarForce's ProcedurePreload.
//
// Upstream preloads config + 11 data tables (event-driven, via the resource
// manager). This port reads the .txt assets directly from res:// in dev mode
// (UTF-8, converted from upstream UTF-16LE) and parses them through the L1
// managers' ParseData(string). The package-version-list async path (ADR-0005)
// is the production formalization; for the demo the direct read is faithful
// enough and keeps the boot synchronous and observable.
//------------------------------------------------------------

using Godot;
using Shefu;
using Shefu.Fsm;
using Shefu.Procedure;
using Shefu.Runtime;
using System.Collections.Generic;

namespace StarForce.Procedure
{
    /// <summary>
    /// 预加载流程：加载全局配置与全部数据表，完成后进入改变场景流程加载菜单场景。
    /// </summary>
    public class ProcedurePreload : ProcedureBase
    {
        private static readonly string[] DataTableNames = new string[]
        {
            "Aircraft",
            "Armor",
            "Asteroid",
            "Entity",
            "Music",
            "Scene",
            "Sound",
            "Thruster",
            "UIForm",
            "UISound",
            "Weapon",
        };

        private readonly Dictionary<string, bool> m_LoadedFlag = new Dictionary<string, bool>();

        protected internal override void OnEnter(IFsm<IProcedureManager> procedureOwner)
        {
            base.OnEnter(procedureOwner);
            m_LoadedFlag.Clear();

            GD.Print("[Shefu Demo] ProcedurePreload.OnEnter — loading config + data tables");

            PreloadResources();
        }

        protected internal override void OnUpdate(IFsm<IProcedureManager> procedureOwner, float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(procedureOwner, elapseSeconds, realElapseSeconds);

            foreach (KeyValuePair<string, bool> loadedFlag in m_LoadedFlag)
            {
                if (!loadedFlag.Value)
                {
                    return;
                }
            }

            int nextSceneId = Shefu.Runtime.GameEntry.GetComponent<ConfigComponent>().GetInt("Scene.Menu");
            GD.Print(string.Format("[Shefu Demo] ProcedurePreload — config + {0} data tables loaded; NextSceneId (from config Scene.Menu) = {1}", DataTableNames.Length, nextSceneId));
            procedureOwner.SetData("NextSceneId", new VarInt32() { Value = nextSceneId });
            ChangeState<ProcedureChangeScene>(procedureOwner);
        }

        private void PreloadResources()
        {
            LoadConfig("DefaultConfig");

            foreach (string dataTableName in DataTableNames)
            {
                LoadDataTable(dataTableName);
            }
        }

        private void LoadConfig(string configName)
        {
            m_LoadedFlag[configName] = false;
            string text = ReadAllText("res://" + AssetUtility.GetConfigAsset(configName));
            if (text != null)
            {
                Shefu.Runtime.GameEntry.GetComponent<ConfigComponent>().ParseData(text);
                GD.Print(string.Format("[Shefu Demo]   loaded config '{0}'", configName));
            }

            m_LoadedFlag[configName] = true;
        }

        private void LoadDataTable(string dataTableName)
        {
            m_LoadedFlag[dataTableName] = false;
            string text = ReadAllText("res://" + AssetUtility.GetDataTableAsset(dataTableName));
            if (text != null)
            {
                LoadDataTableRows(dataTableName, text);
                GD.Print(string.Format("[Shefu Demo]   loaded data table '{0}'", dataTableName));
            }

            m_LoadedFlag[dataTableName] = true;
        }

        // Dispatch to the concrete DR type so the L1 DataTableManager can build the
        // typed table. CreateDataTable(Type) returns the DataTableBase concrete which
        // exposes ParseData(string) for a direct res:// text load.
        private void LoadDataTableRows(string dataTableName, string text)
        {
            DataTableComponent dataTableComponent = Shefu.Runtime.GameEntry.GetComponent<DataTableComponent>();
            System.Type rowType = dataTableName switch
            {
                "Aircraft" => typeof(DRAircraft),
                "Armor" => typeof(DRArmor),
                "Asteroid" => typeof(DRAsteroid),
                "Entity" => typeof(DREntity),
                "Music" => typeof(DRMusic),
                "Scene" => typeof(DRScene),
                "Sound" => typeof(DRSound),
                "Thruster" => typeof(DRThruster),
                "UIForm" => typeof(DRUIForm),
                "UISound" => typeof(DRUISound),
                "Weapon" => typeof(DRWeapon),
                _ => null,
            };

            if (rowType != null)
            {
                dataTableComponent.CreateDataTable(rowType).ParseData(text);
            }
        }

        private static string ReadAllText(string resPath)
        {
            using (FileAccess file = FileAccess.Open(resPath, FileAccess.ModeFlags.Read))
            {
                if (file == null)
                {
                    Log.Error("Can not open '{0}'.", resPath);
                    return null;
                }

                return file.GetAsText();
            }
        }
    }
}
