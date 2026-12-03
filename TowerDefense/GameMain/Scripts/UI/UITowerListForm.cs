using Godot;
using Shefu;
using Shefu.Event;
using Flower.Data;

namespace Flower
{
    /// <summary>
    /// 炮塔列表：按关卡 AllowTowers 生成建造按钮，点击后 ShowPreviewTowerEventArgs。
    /// </summary>
    public partial class UITowerListForm : UGuiFormEx
    {
        private Control towerListRoot;
        private PanelContainer buildInfoPanel;
        private Label buildInfoName;
        private Label buildInfoDps;
        private Label buildInfoDes;
        private EventSubscriber eventSubscriber;
        private DataPlayer dataPlayer;
        private float buildInfoSlide;
        private bool showBuildInfo;
        private const float BuildInfoFadeSpeed = 8f;

        public override void OnInit(object userData)
        {
            base.OnInit(userData);

            SetAnchorsPreset(LayoutPreset.FullRect);
            MouseFilter = MouseFilterEnum.Ignore;

            HBoxContainer bar = GetOrAddHBox(this, "TowerBar");
            bar.SetAnchorsPreset(LayoutPreset.BottomWide);
            bar.OffsetTop = -108f;
            bar.OffsetBottom = -10f;
            bar.OffsetLeft = 24f;
            bar.OffsetRight = -18f;
            bar.AddThemeConstantOverride("separation", 14);
            // Unity parity: tower buttons hug the bottom-right corner.
            bar.Alignment = BoxContainer.AlignmentMode.End;

            towerListRoot = bar;
            EnsureBuildInfoPanel();
        }

        public override void OnOpen(object userData)
        {
            base.OnOpen(userData);
            Visible = true;

            dataPlayer = GameEntry.Data.GetData<DataPlayer>();
            showBuildInfo = false;
            buildInfoSlide = 0f;
            ApplyBuildInfoSlide();
            RefreshTowerList();

            eventSubscriber = EventSubscriber.Create(this);
            eventSubscriber.Subscribe(PlayerEnergyChangeEventArgs.EventId, OnPlayerEnergyChange);
            eventSubscriber.Subscribe(HidePreviewTowerEventArgs.EventId, OnHidePreviewTower);
            eventSubscriber.Subscribe(ShowPreviewTowerEventArgs.EventId, OnShowPreviewTower);
        }

        public override void OnClose(bool isShutdown, object userData)
        {
            eventSubscriber?.UnSubscribeAll();
            if (eventSubscriber != null)
            {
                ReferencePool.Release(eventSubscriber);
                eventSubscriber = null;
            }

            ClearTowerList();
            dataPlayer = null;
            showBuildInfo = false;
            Visible = false;
            base.OnClose(isShutdown, userData);
        }

        public override void OnUpdate(float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(elapseSeconds, realElapseSeconds);

            float target = showBuildInfo ? 1f : 0f;
            if (Mathf.IsEqualApprox(buildInfoSlide, target))
            {
                return;
            }

            buildInfoSlide = Mathf.MoveToward(buildInfoSlide, target, (float)realElapseSeconds * BuildInfoFadeSpeed);
            ApplyBuildInfoSlide();
        }

        private void EnsureBuildInfoPanel()
        {
            buildInfoPanel = GetOrAdd<PanelContainer>(this, "BuildInfo");
            if (buildInfoPanel == null)
            {
                buildInfoPanel = new PanelContainer();
                buildInfoPanel.Name = "BuildInfo";
                AddChild(buildInfoPanel);
            }

            buildInfoPanel.SetAnchorsPreset(LayoutPreset.BottomWide);
            buildInfoPanel.OffsetTop = -196f;
            buildInfoPanel.OffsetBottom = -104f;
            buildInfoPanel.OffsetLeft = 24f;
            buildInfoPanel.OffsetRight = -24f;

            VBoxContainer infoBox = GetOrAddVBox(buildInfoPanel, "Info");
            infoBox.AddThemeConstantOverride("separation", 4);

            buildInfoName = GetOrAddLabel(infoBox, "BuildInfoName", "");
            buildInfoDps = GetOrAddLabel(infoBox, "BuildInfoDps", "");
            buildInfoDes = GetOrAddLabel(infoBox, "BuildInfoDes", "");
            buildInfoDes.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        }

        private void ApplyBuildInfoSlide()
        {
            if (buildInfoPanel == null)
            {
                return;
            }

            // slide 0 = hidden above tower bar, 1 = fully visible
            float hideOffset = 80f;
            buildInfoPanel.OffsetTop = -196f + hideOffset * (1f - buildInfoSlide);
            buildInfoPanel.OffsetBottom = -104f + hideOffset * (1f - buildInfoSlide);
            Color modulate = buildInfoPanel.Modulate;
            modulate.A = buildInfoSlide;
            buildInfoPanel.Modulate = modulate;
            buildInfoPanel.Visible = buildInfoSlide > 0.01f;
        }

        public void ShowBuildInfo(TowerData towerData)
        {
            if (towerData == null)
            {
                return;
            }

            TowerLevelData level0 = towerData.GetTowerLevelData(0);
            if (level0 == null)
            {
                return;
            }

            if (buildInfoName != null)
            {
                buildInfoName.Text = LocalizationExtension.GetString(towerData.Name);
            }

            if (buildInfoDps != null)
            {
                float damage = 0f;
                ProjectileData projectileData = GameEntry.Data.GetData<DataProjectile>()
                    ?.GetProjectileData(level0.ProjectileData);
                if (projectileData != null)
                {
                    damage = projectileData.Damage;
                }

                float dps = level0.FireRate * damage;
                buildInfoDps.Text = string.Format("DPS {0:0.#}  |  Range {1:0.#}  |  ⚡ {2}", dps, level0.Range, level0.BuildEnergy);
            }

            if (buildInfoDes != null)
            {
                buildInfoDes.Text = LocalizationExtension.GetString(level0.DesId);
            }

            showBuildInfo = true;
        }

        private void HideBuildInfo()
        {
            showBuildInfo = false;
        }

        private void RefreshTowerList()
        {
            ClearTowerList();

            if (towerListRoot == null)
            {
                return;
            }

            DataLevel dataLevel = GameEntry.Data.GetData<DataLevel>();
            DataTower dataTower = GameEntry.Data.GetData<DataTower>();
            if (dataLevel == null || dataTower == null)
            {
                return;
            }

            LevelData levelData = dataLevel.CurrentLevel;
            int[] allowTowers = levelData?.AllowTowers;
            if (allowTowers == null)
            {
                return;
            }

            for (int i = 0; i < allowTowers.Length; i++)
            {
                TowerData towerData = dataTower.GetTowerData(allowTowers[i]);
                if (towerData == null)
                {
                    continue;
                }

                ItemTowerBuildButton item = ItemExtension.CreateItem<ItemTowerBuildButton>(
                    EnumItem.TowerBuildButton, towerListRoot,
                    new ItemTowerBuildButton.UserData
                    {
                        TowerData = towerData,
                        CurrentEnergy = dataPlayer?.Energy ?? 0,
                    });
                if (item == null)
                {
                    continue;
                }
            }
        }

        private void ClearTowerList()
        {
            if (towerListRoot == null)
            {
                return;
            }

            foreach (Node child in towerListRoot.GetChildren())
            {
                child.QueueFree();
            }
        }

        private void OnPlayerEnergyChange(object sender, GameEventArgs e)
        {
            if (e is not PlayerEnergyChangeEventArgs ne)
            {
                return;
            }

            if (towerListRoot == null)
            {
                return;
            }

            foreach (Node child in towerListRoot.GetChildren())
            {
                if (child is ItemTowerBuildButton buildButton)
                {
                    buildButton.RefreshAffordability((int)ne.CurrentEnergy);
                }
            }
        }

        private void OnHidePreviewTower(object sender, GameEventArgs e)
        {
            HideBuildInfo();
        }

        private void OnShowPreviewTower(object sender, GameEventArgs e)
        {
            if (e is ShowPreviewTowerEventArgs ne)
            {
                ShowBuildInfo(ne.TowerData);
            }
        }
    }
}
