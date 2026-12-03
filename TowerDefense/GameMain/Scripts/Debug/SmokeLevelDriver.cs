using Godot;
using Shefu.Runtime;
using Shefu.UI;
using Flower;
using Flower.Data;

namespace Flower
{
    /// <summary>
    /// Headless smoke driver. Enabled with `-- --smoke-level=N`.
    /// After menu form opens, loads level N and starts a wave; exits with code 1 on fatal gaps.
    /// </summary>
    public partial class SmokeLevelDriver : Node
    {
        private bool triggered;
        private float timer;
        private int targetLevel = 1;

        public override void _Ready()
        {
            string[] args = OS.GetCmdlineUserArgs();
            foreach (string arg in args)
            {
                if (arg.StartsWith("--smoke-level="))
                {
                    string value = arg.Substring("--smoke-level=".Length);
                    if (int.TryParse(value, out int level))
                    {
                        targetLevel = level;
                    }

                    SetProcess(true);
                    GD.Print(string.Format("[Smoke] armed for Level{0}", targetLevel));
                    return;
                }
            }

            SetProcess(false);
        }

        public override void _Process(double delta)
        {
            if (triggered)
            {
                return;
            }

            timer += (float)delta;

            // Wait until any menu-like UI control is actually open.
            bool menuOpen = GameEntry.UI != null
                && (GameEntry.UI.HasUIForm(EnumUIForm.UIMainMenuForm)
                    || GameEntry.UI.GetAllLoadedUIForms().Length > 0);
            if (!menuOpen && timer < 5f)
            {
                return;
            }

            if (!menuOpen)
            {
                GD.PrintErr("[Smoke] FAIL: main menu never opened");
                GetTree().Quit(1);
                return;
            }

            triggered = true;
            DumpUiTree("menu");

            DataLevel dataLevel = GameEntry.Data.GetData<DataLevel>();
            LevelData levelData = dataLevel?.GetLevelData(targetLevel);
            if (levelData == null)
            {
                GD.PrintErr(string.Format("[Smoke] FAIL: level data {0} missing", targetLevel));
                GetTree().Quit(1);
                return;
            }

            GD.Print(string.Format("[Smoke] loading level {0} ({1})", targetLevel, levelData.SceneData?.AssetPath));
            GameEntry.Event.FireNow(this, LoadLevelEventArgs.Create(levelData));

            SceneTree tree = GetTree();
            tree.CreateTimer(2.0).Timeout += () =>
            {
                GD.Print("[Smoke] firing StartWave");
                GameEntry.Event.FireNow(this, StartWaveEventArgs.Create());
            };

            tree.CreateTimer(6.0).Timeout += () =>
            {
                DumpUiTree("level");
                DataLevel current = GameEntry.Data.GetData<DataLevel>();
                string sceneName = ((SceneTree)Engine.GetMainLoop())?.CurrentScene?.Name ?? "null";
                bool hasLevelUi = GameEntry.UI != null && GameEntry.UI.HasUIForm(EnumUIForm.UILevelMainInfoForm);
                GD.Print(string.Format(
                    "[Smoke] scene={0} state={1} levelUi={2} currentLevel={3}",
                    sceneName,
                    current?.LevelState.ToString() ?? "null",
                    hasLevelUi,
                    current?.CurrentLevel?.Id ?? 0));

                bool ok = sceneName.Contains("Level") && hasLevelUi;
                if (!ok)
                {
                    GD.PrintErr("[Smoke] FAIL: did not reach playable level state");
                    tree.Quit(1);
                    return;
                }

                GD.Print("[Smoke] OK: level scene + HUD present");
                tree.Quit(0);
            };
        }

        private static void DumpUiTree(string tag)
        {
            UIComponent ui = GameEntry.UI;
            if (ui == null)
            {
                GD.Print(string.Format("[Smoke][UI:{0}] UIComponent null", tag));
                return;
            }

            int count = 0;
            foreach (Node child in ui.GetChildren())
            {
                if (child is not CanvasLayer && child.Name.ToString().Contains("Helper") == false && child is not Control)
                {
                    continue;
                }

                DescribeNode(child, "  ", 0);
                count++;
            }

            GD.Print(string.Format("[Smoke][UI:{0}] children={1}", tag, ui.GetChildCount()));
            IUIForm[] forms = ui.GetAllLoadedUIForms();
            foreach (IUIForm form in forms)
            {
                if (form is Control control)
                {
                    GD.Print(string.Format(
                        "[Smoke][UI:{0}] form={1} visible={2} size={3} parent={4}",
                        tag,
                        control.Name,
                        control.Visible,
                        control.Size,
                        control.GetParent()?.Name ?? "null"));
                }
            }

            _ = count;
        }

        private static void DescribeNode(Node node, string indent, int depth)
        {
            if (depth > 4 || node == null)
            {
                return;
            }

            if (node is Control control)
            {
                GD.Print(string.Format(
                    "{0}{1} Control vis={2} size={3} pos={4} mod={5}",
                    indent, control.Name, control.Visible, control.Size, control.Position, control.Modulate));
            }
            else if (node is CanvasLayer layer)
            {
                GD.Print(string.Format("{0}{1} CanvasLayer layer={2}", indent, layer.Name, layer.Layer));
            }
            else
            {
                GD.Print(string.Format("{0}{1} {2}", indent, node.Name, node.GetType().Name));
            }

            foreach (Node child in node.GetChildren())
            {
                DescribeNode(child, indent + "  ", depth + 1);
            }
        }
    }
}
