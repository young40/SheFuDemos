using Godot;
using Shefu.Runtime;

namespace Flower
{
    /// <summary>
    /// UIFormLogic 轻量扩展：节点解析与常用控件工厂。
    /// 场景可预先摆好同名子节点；缺失时在代码中兜底创建，便于占位 .tscn 与后续美术场景并存。
    /// </summary>
    public abstract partial class UGuiFormEx : UIFormLogic
    {
        private static Font uiFont;
        private static Font latinFont;

        /// <summary>
        /// UI 主字体：CJK（含拉丁），保证中文关卡名/描述可显示。
        /// </summary>
        protected static Font UiFont
        {
            get
            {
                if (uiFont != null)
                {
                    return uiFont;
                }

                string cjkTtc = "res://GameMain/Fonts/CJK.ttc";
                string cjkTtf = "res://GameMain/Fonts/CJK.ttf";
                string latinPath = "res://GameMain/Fonts/Roboto-Regular.ttf";
                if (ResourceLoader.Exists(cjkTtc))
                {
                    uiFont = GD.Load<Font>(cjkTtc);
                }
                else if (ResourceLoader.Exists(cjkTtf))
                {
                    uiFont = GD.Load<Font>(cjkTtf);
                }
                else if (ResourceLoader.Exists(latinPath))
                {
                    uiFont = GD.Load<Font>(latinPath);
                }

                return uiFont;
            }
        }

        /// <summary>
        /// 拉丁字体（PLAY 等），对齐 Unity Roboto。
        /// </summary>
        protected static Font LatinFont
        {
            get
            {
                if (latinFont != null)
                {
                    return latinFont;
                }

                string latinPath = "res://GameMain/Fonts/Roboto-Regular.ttf";
                if (ResourceLoader.Exists(latinPath))
                {
                    latinFont = GD.Load<Font>(latinPath);
                }
                else
                {
                    latinFont = UiFont;
                }

                return latinFont;
            }
        }

        public override void _Ready()
        {
            base._Ready();
            ApplyRobotoFont(this);
        }

        /// <summary>
        /// 递归给 Label/Button 应用 UI 字体。
        /// </summary>
        protected static void ApplyRobotoFont(Node node)
        {
            Font font = UiFont;
            if (font == null || node == null)
            {
                return;
            }

            switch (node)
            {
                case Label label:
                    label.AddThemeFontOverride("font", font);
                    break;
                case Button button:
                    button.AddThemeFontOverride("font", font);
                    break;
            }

            foreach (Node child in node.GetChildren())
            {
                ApplyRobotoFont(child);
            }
        }

        /// <summary>
        /// 按名称取子节点，找不到则创建并挂到 parent 下。
        /// </summary>
        protected static T GetOrAdd<T>(Node parent, string name) where T : Control, new()
        {
            if (parent == null)
            {
                return null;
            }

            T node = parent.FindChild(name, true, false) as T;
            if (node != null)
            {
                return node;
            }

            node = new T();
            node.Name = name;
            parent.AddChild(node);
            return node;
        }

        protected static Button GetOrAddButton(Node parent, string name, string text)
        {
            Button button = GetOrAdd<Button>(parent, name);
            if (button != null && string.IsNullOrEmpty(button.Text))
            {
                button.Text = text;
            }

            return button;
        }

        protected static Label GetOrAddLabel(Node parent, string name, string text)
        {
            Label label = GetOrAdd<Label>(parent, name);
            if (label != null)
            {
                label.Text = text;
            }

            return label;
        }

        protected static VBoxContainer GetOrAddVBox(Node parent, string name)
        {
            return GetOrAdd<VBoxContainer>(parent, name);
        }

        protected static HBoxContainer GetOrAddHBox(Node parent, string name)
        {
            return GetOrAdd<HBoxContainer>(parent, name);
        }

        /// <summary>
        /// 取场景菜单场景 Id（用于返回主菜单）。
        /// </summary>
        protected static int GetMenuSceneId()
        {
            return GameEntry.Config != null
                ? GameEntry.Config.GetInt(Constant.Config.SceneMenu, 2)
                : 2;
        }
    }
}
