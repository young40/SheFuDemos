using Godot;
using Shefu;
using Flower.Data;

namespace Flower
{
    /// <summary>
    /// 关卡选择：居中横排大卡（可出血裁切）+ 左侧橙色返回，对标 Unity Doc/9。
    /// </summary>
    public partial class UILevelSelectForm : UGuiFormEx
    {
        private HBoxContainer levelListRoot;
        private Button backButton;

        public override void OnInit(object userData)
        {
            base.OnInit(userData);
            SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

            ColorRect backdrop = GetOrAdd<ColorRect>(this, "Backdrop");
            backdrop.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            backdrop.Color = new Color(0.48f, 0.54f, 0.62f, 0.22f);
            backdrop.MouseFilter = MouseFilterEnum.Ignore;
            MoveChild(backdrop, 0);

            backButton = GetOrAddButton(this, "BackButton", "◀");
            backButton.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterLeft);
            backButton.OffsetLeft = 12f;
            backButton.OffsetRight = 56f;
            backButton.OffsetTop = -22f;
            backButton.OffsetBottom = 22f;
            backButton.CustomMinimumSize = new Vector2(44, 44);
            backButton.AddThemeFontSizeOverride("font_size", 30);
            backButton.AddThemeColorOverride("font_color", new Color(0.95f, 0.42f, 0.10f, 1f));
            backButton.AddThemeColorOverride("font_hover_color", new Color(1f, 0.55f, 0.20f, 1f));
            StyleBoxFlat backStyle = new StyleBoxFlat();
            backStyle.BgColor = new Color(0, 0, 0, 0);
            backButton.AddThemeStyleboxOverride("normal", backStyle);
            backButton.AddThemeStyleboxOverride("hover", backStyle);
            backButton.AddThemeStyleboxOverride("pressed", backStyle);
            backButton.AddThemeStyleboxOverride("focus", backStyle);
            backButton.Pressed += OnBackButtonClick;

            HBoxContainer root = GetOrAddHBox(this, "CardRow");
            root.SetAnchorsAndOffsetsPreset(LayoutPreset.Center);
            root.CustomMinimumSize = new Vector2(1200, 380);
            root.GrowHorizontal = GrowDirection.Both;
            root.GrowVertical = GrowDirection.Both;
            root.AddThemeConstantOverride("separation", 24);
            root.Alignment = BoxContainer.AlignmentMode.Center;
            root.ClipContents = false;
            root.MouseFilter = MouseFilterEnum.Ignore;

            levelListRoot = root;
        }

        public override void OnOpen(object userData)
        {
            base.OnOpen(userData);
            Visible = true;
            levelListRoot?.SetAnchorsAndOffsetsPreset(LayoutPreset.Center);
            if (backButton != null)
            {
                backButton.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterLeft);
            }

            RefreshLevelList();
        }

        public override void OnClose(bool isShutdown, object userData)
        {
            ClearLevelList();
            Visible = false;
            base.OnClose(isShutdown, userData);
        }

        private void RefreshLevelList()
        {
            ClearLevelList();
            DataLevel dataLevel = GameEntry.Data.GetData<DataLevel>();
            if (dataLevel == null || levelListRoot == null)
            {
                return;
            }

            LevelData[] levels = dataLevel.GetAllLevelData();
            for (int i = 0; i < levels.Length; i++)
            {
                LevelData levelData = levels[i];
                if (levelData == null)
                {
                    continue;
                }

                int star = dataLevel.GetLevelStarRecord(levelData.Id);
                ItemLevelSelectionButton item = ItemExtension.CreateItem<ItemLevelSelectionButton>(
                    EnumItem.LevelSelectionButton, levelListRoot,
                    new ItemLevelSelectionButton.UserData
                    {
                        LevelData = levelData,
                        StarCount = star,
                    });
                if (item != null)
                {
                    // Large cards; 5 × 324 > 1280 so edges bleed like Unity.
                    item.CustomMinimumSize = new Vector2(300, 360);
                    item.SizeFlagsVertical = SizeFlags.ShrinkCenter;
                    item.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
                    item.Modulate = Colors.White;
                }
            }
        }

        private void ClearLevelList()
        {
            if (levelListRoot == null)
            {
                return;
            }

            foreach (Node child in levelListRoot.GetChildren())
            {
                child.QueueFree();
            }
        }

        private void OnBackButtonClick()
        {
            GameEntry.Sound?.PlaySound(EnumSound.ui_sound_back);
            GameEntry.UI.OpenUIForm(EnumUIForm.UIMainMenuForm);
            Close();
        }
    }
}
