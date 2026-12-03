using Godot;
using Flower.Data;

namespace Flower
{
    /// <summary>
    /// Capture viewport PNGs for visual parity checks.
    /// Usage: godot -- --capture-shots=1
    /// Writes user://shots/menu.png then user://shots/level.png after auto LoadLevel.
    /// Debug-only: --pylon-shot=1 loads level 1, builds an Energy Pylon at grid
    /// (0,0) and captures its in-battle particle burst (user://shots/pylon_battle.png).
    /// </summary>
    public partial class ScreenshotDriver : Node
    {
        private bool armed;
        private bool pylonShot;
        private int captureLevel = 1;
        private bool menuShot;
        private bool levelShot;
        private bool levelRequested;
        private float timer;
        private bool pylonLevelRequested;
        private bool pylonBuilt;
        private float pylonBuiltAt = -1f;
        private float pylonLevelRequestedAt = -1f;
        private bool pylonFramed;
        private int pylonCaptureCount;

        public override void _Ready()
        {
            foreach (string arg in OS.GetCmdlineUserArgs())
            {
                if (arg.StartsWith("--capture-shots"))
                {
                    armed = true;
                    SetProcess(true);
                    string dir = "user://shots";
                    DirAccess.MakeDirRecursiveAbsolute(dir);
                    GD.Print("[Shots] armed, dir=" + ProjectSettings.GlobalizePath(dir));
                }
                else if (arg.StartsWith("--pylon-shot"))
                {
                    armed = true;
                    pylonShot = true;
                    SetProcess(true);
                    string dir = "user://shots";
                    DirAccess.MakeDirRecursiveAbsolute(dir);
                    GD.Print("[Shots] pylon-shot armed");
                }
                else if (arg.StartsWith("--capture-level="))
                {
                    int.TryParse(arg.Substring("--capture-level=".Length), out captureLevel);
                }
            }

            if (!armed)
            {
                SetProcess(false);
                return;
            }

            // Lock the window to the canonical parity resolution. macOS clamps
            // the INITIAL window size to the visible frame (menu bar/dock), so
            // the lock is re-applied in _Process until the first shot lands,
            // guaranteeing a 1920x1080 viewport texture.
            ApplyResolutionLock();
        }

        private static void ApplyResolutionLock()
        {
            // Park the window fully offscreen (mirrors mcp_bridge.gd background
            // mode): macOS clamps window SIZE to the visible frame while the
            // window overlaps it, which would shrink 1920x1080 to ~1830x1018.
            // Fully offscreen windows accept the exact requested size. The
            // occlusion that stops the render loop is handled per-capture via
            // RenderingServer.ForceDraw (see Capture).
            if (DisplayServer.WindowGetSize() != new Vector2I(1920, 1080))
            {
                DisplayServer.WindowSetFlag(DisplayServer.WindowFlags.NoFocus, true);
                DisplayServer.WindowSetFlag(DisplayServer.WindowFlags.Borderless, true);
                DisplayServer.WindowSetPosition(new Vector2I(-9999, -9999));
                DisplayServer.WindowSetSize(new Vector2I(1920, 1080));
            }
        }

        public override void _Process(double delta)
        {
            if (!armed)
            {
                return;
            }

            timer += (float)delta;

            // Keep level cameras pinned to their authored pose: the offscreen
            // mouse cursor would otherwise keep triggering edge-pan.
            FreezeCameras();

            // Keep enforcing the resolution lock until the first capture.
            if (!menuShot)
            {
                ApplyResolutionLock();
            }

            if (pylonShot)
            {
                PylonShotProcess();
                return;
            }

            if (!menuShot && timer > 2.5f)
            {
                Capture("menu");
                menuShot = true;

                // Options parity shot (menu form closes itself on real flow).
                GameEntry.UI?.CloseAllLoadedUIForms();
                GameEntry.UI?.OpenUIForm(EnumUIForm.UIOptionsForm);
                GetTree().CreateTimer(1.0).Timeout += () =>
                {
                    Capture("options_panel");
                    GameEntry.UI?.CloseAllLoadedUIForms();
                    GameEntry.UI?.OpenUIForm(EnumUIForm.UILevelSelectForm);
                };
                return;
            }

            if (menuShot && !levelRequested && timer > 4.0f)
            {
                Capture("level_select");
                GameEntry.UI?.CloseAllLoadedUIForms();

                DataLevel dataLevel = GameEntry.Data.GetData<DataLevel>();
                LevelData levelData = dataLevel?.GetLevelData(captureLevel);
                if (levelData != null)
                {
                    levelRequested = true;
                    GD.Print("[Shots] requesting Level1");
                    GameEntry.Event.FireNow(this, LoadLevelEventArgs.Create(levelData));
                }

                return;
            }

            if (menuShot && levelRequested && !levelShot && timer > 7.5f)
            {
                Capture("level");
                levelShot = true;
                CapturePauseSequence();
            }
        }

        /// <summary>
        /// Debug: load level 1, build an Energy Pylon, capture its battle PFX
        /// ~2.3s later (the pylon raises energy every 1s, each raising a burst).
        /// </summary>
        private void PylonShotProcess()
        {
            DataLevel dataLevel = GameEntry.Data.GetData<DataLevel>();

            if (!pylonLevelRequested && timer > 2.0f)
            {
                LevelData levelData = dataLevel?.GetLevelData(captureLevel);
                if (levelData != null)
                {
                    pylonLevelRequested = true;
                    pylonLevelRequestedAt = timer;
                    GD.Print("[Shots] pylon: requesting Level" + captureLevel);
                    GameEntry.Event.FireNow(this, LoadLevelEventArgs.Create(levelData));
                }
                return;
            }

            // Wait until LevelControl is fully ready (it logs "level control
            // ready" shortly after the level scene appears), otherwise the
            // BuildTower event is swallowed by a null levelControl.
            if (!pylonBuilt && dataLevel?.CurrentLevel != null
                && timer > pylonLevelRequestedAt + 3.0f)
            {
                IPlacementArea area = FindPlacementArea(GetTree().CurrentScene);
                DataTower dataTower = GameEntry.Data.GetData<DataTower>();
                TowerData towerData = null;
                foreach (TowerData candidate in dataTower.GetAllTowerData())
                {
                    if (candidate?.Name == "Energy Pylon")
                    {
                        towerData = candidate;
                        break;
                    }
                }

                // Level scene / data tables may still be instantiating: wait.
                if (area == null || towerData == null)
                {
                    if (timer > (pylonBuiltAt == -1f ? 12f : pylonBuiltAt + 12f))
                    {
                        GD.PrintErr("[Shots] pylon: area=" + (area != null)
                            + " tower=" + (towerData != null) + " timed out");
                        GetTree().Quit(1);
                    }
                    return;
                }

                var grid = new IntVector2(0, 0);
                var size = new IntVector2(towerData.Dimensions[0], towerData.Dimensions[1]);
                Vector3 position = area.GridToWorldPosition(grid, size);
                GameEntry.Event.FireNow(this, BuildTowerEventArgs.Create(
                    towerData, area, grid, position, Godot.Quaternion.Identity));
                pylonBuilt = true;
                pylonBuiltAt = timer;
                GD.Print("[Shots] pylon built at grid " + grid);
                return;
            }

            // Frame the pylon once its entity appears (debug framing only).
            if (pylonBuilt && !pylonFramed && timer > pylonBuiltAt + 1.0f)
            {
                EntityTowerBase towerEarly = FindTowerEntity(GetTree().Root);
                Camera3D camEarly = GetViewport()?.GetCamera3D();
                if (towerEarly != null && camEarly != null)
                {
                    Vector3 p = towerEarly.GlobalPosition;
                    camEarly.GlobalPosition = p + new Vector3(4.5f, 5.2f, 4.5f);
                    camEarly.LookAt(p + new Vector3(0f, 1.4f, 0f), Vector3.Up);
                    pylonFramed = true;
                    GD.Print("[Shots] pylon framed at " + p);
                }
            }

            // L1 raises energy every 10s: burst starts at built+10s. Capture
            // 10 frames at 0.2s spacing across the burst (lightning lives 1.25s).
            if (pylonBuilt && pylonFramed)
            {
                const float burstStart = 9.4f;
                const int frameCount = 10;
                const float frameSpacing = 0.2f;
                float since = timer - pylonBuiltAt;
                int wanted = Mathf.Clamp((int)((since - burstStart) / frameSpacing) + 1, 0, frameCount);
                while (pylonCaptureCount < wanted)
                {
                    Capture("pylon_battle_" + pylonCaptureCount.ToString("00"));
                    pylonCaptureCount++;
                }

                if (pylonCaptureCount >= frameCount && since > burstStart + frameCount * frameSpacing + 0.3f)
                {
                    GD.Print("[Shots] pylon shot done");
                    GetTree().Quit(0);
                }
            }
            else if (pylonBuilt && timer > pylonBuiltAt + 13f)
            {
                GD.PrintErr("[Shots] pylon: entity never appeared, abort");
                GetTree().Quit(1);
            }
        }

        /// <summary>
        /// Parity: pause panel over the live level scene (open → shot → resume).
        /// </summary>
        private void CapturePauseSequence()
        {
            DataLevel dataLevel = GameEntry.Data.GetData<DataLevel>();
            if (dataLevel?.CurrentLevel == null)
            {
                // Fall through to the wave sequence even without level data.
                GameEntry.Event.FireNow(this, StartWaveEventArgs.Create());
                GetTree().CreateTimer(5.0).Timeout += () =>
                {
                    Capture("level_wave");
                    CaptureGameOverSequence();
                };
                return;
            }

            GameEntry.UI?.OpenUIForm(EnumUIForm.UIPausePanelForm);
            GetTree().CreateTimer(1.0).Timeout += () =>
            {
                Capture("pause_panel");

                var pauseForm = GameEntry.UI?.GetUIForm(EnumUIForm.UIPausePanelForm);
                if (pauseForm != null)
                {
                    GameEntry.UI.CloseUIForm(pauseForm);
                }

                if (dataLevel.LevelState == EnumLevelState.Pause)
                {
                    dataLevel.LevelState = EnumLevelState.Normal;
                    GameEntry.Event.FireNow(this, LevelStateChangeEventArgs.Create(
                        dataLevel.CurrentLevel, EnumLevelState.Pause, EnumLevelState.Normal));
                }

                // Fire a wave so enemies/towers may appear if any are placed.
                GameEntry.Event.FireNow(this, StartWaveEventArgs.Create());
                GetTree().CreateTimer(5.0).Timeout += () =>
                {
                    Capture("level_wave");
                    CaptureGameOverSequence();
                };
            };
        }

        /// <summary>
        /// Parity: fail + win game-over panels over the live level scene
        /// (fail matches the Unity baseline shot; win shows stars + NEXT LEVEL).
        /// </summary>
        private void CaptureGameOverSequence()
        {
            DataLevel dataLevel = GameEntry.Data.GetData<DataLevel>();
            LevelData levelData = dataLevel?.CurrentLevel ?? dataLevel?.GetLevelData(captureLevel);
            if (levelData == null)
            {
                GD.Print("[Shots] no level data for gameover shots");
                GetTree().Quit(0);
                return;
            }

            GameEntry.UI?.OpenUIForm(EnumUIForm.UIGameOverForm,
                UIGameOverFormOpenParam.Create(levelData, EnumGameOverType.Fail, 0));
            GetTree().CreateTimer(1.0).Timeout += () =>
            {
                Capture("gameover_fail");

                // Same-id forms are deduplicated by the framework: close first.
                var opened = GameEntry.UI?.GetUIForm(EnumUIForm.UIGameOverForm);
                if (opened != null)
                {
                    GameEntry.UI.CloseUIForm(opened);
                }

                GameEntry.UI?.OpenUIForm(EnumUIForm.UIGameOverForm,
                    UIGameOverFormOpenParam.Create(levelData, EnumGameOverType.Win, 3));
                GetTree().CreateTimer(1.0).Timeout += () =>
                {
                    Capture("gameover_win");
                    CaptureTowerControllerSequence();
                };
            };
        }

        /// <summary>
        /// Parity: build a tower programmatically, then open its controller panel.
        /// </summary>
        private void CaptureTowerControllerSequence()
        {
            DataLevel dataLevel = GameEntry.Data.GetData<DataLevel>();
            if (dataLevel?.CurrentLevel == null)
            {
                GD.Print("[Shots] no level for tower-controller shot");
                GetTree().Quit(0);
                return;
            }

            var opened = GameEntry.UI?.GetUIForm(EnumUIForm.UIGameOverForm);
            if (opened != null)
            {
                GameEntry.UI.CloseUIForm(opened);
            }

            IPlacementArea area = FindPlacementArea(GetTree().CurrentScene);
            DataTower dataTower = GameEntry.Data.GetData<DataTower>();
            TowerData towerData = null;
            foreach (TowerData candidate in dataTower.GetAllTowerData())
            {
                TowerLevelData levelData = candidate?.GetTowerLevelData(0);
                if (levelData != null && levelData.BuildEnergy <= 10)
                {
                    towerData = candidate;
                    break;
                }
            }

            if (area == null || towerData == null)
            {
                GD.Print("[Shots] no placement area / tower data for tower-controller shot");
                GetTree().Quit(0);
                return;
            }

            var grid = new IntVector2(0, 0);
            var size = new IntVector2(towerData.Dimensions[0], towerData.Dimensions[1]);
            Vector3 position = area.GridToWorldPosition(grid, size);
            GameEntry.Event.FireNow(this, BuildTowerEventArgs.Create(
                towerData, area, grid, position, Godot.Quaternion.Identity));
            GD.Print("[Shots] built tower '" + towerData.Name + "' at grid " + grid);

            GetTree().CreateTimer(1.5).Timeout += () =>
            {
                // Tower entities live under the GameMain entity root, not the level scene.
                EntityTowerBase towerEntity = FindTowerEntity(GetTree().Root);
                if (towerEntity == null)
                {
                    GD.Print("[Shots] no tower entity found for controller shot");
                    GetTree().Quit(0);
                    return;
                }

                GameEntry.UI?.OpenUIForm(EnumUIForm.UITowerControllerForm, towerEntity);
                GetTree().CreateTimer(1.0).Timeout += () =>
                {
                    Capture("tower_controller");
                    GD.Print("[Shots] done");
                    GetTree().Quit(0);
                };
            };
        }

        private static IPlacementArea FindPlacementArea(Node node)
        {
            if (node is IPlacementArea area)
            {
                return area;
            }

            foreach (Node child in node.GetChildren())
            {
                IPlacementArea result = FindPlacementArea(child);
                if (result != null)
                {
                    return result;
                }
            }

            return null;
        }

        private static EntityTowerBase FindTowerEntity(Node node)
        {
            if (node is EntityTowerBase entity)
            {
                return entity;
            }

            foreach (Node child in node.GetChildren())
            {
                EntityTowerBase result = FindTowerEntity(child);
                if (result != null)
                {
                    return result;
                }
            }

            return null;
        }

        private void FreezeCameras()
        {
            // Every frame: a newly loaded level scene gets frozen before its
            // camera script can edge-pan even once.
            Node scene = GetTree().CurrentScene;
            if (scene != null)
            {
                FreezeRecursive(scene);
            }
        }

        private static void FreezeRecursive(Node node)
        {
            if (node is CameraInput cameraInput)
            {
                cameraInput.AutoPan = false;
                cameraInput.Pause();
                return;
            }

            foreach (Node child in node.GetChildren())
            {
                FreezeRecursive(child);
            }
        }

        private void Capture(string name)
        {
            Viewport vp = GetViewport();
            if (vp == null)
            {
                return;
            }

            var cam = vp.GetCamera3D();
            if (cam != null)
            {
                var fwd = -cam.GlobalTransform.Basis.Z;
                GD.Print(string.Format(
                    "[Shots] cam '{0}' pos=({1:F1},{2:F1},{3:F1}) fwd=({4:F2},{5:F2},{6:F2})",
                    name, cam.GlobalPosition.X, cam.GlobalPosition.Y, cam.GlobalPosition.Z,
                    fwd.X, fwd.Y, fwd.Z));
            }

            // Occluded offscreen window: the engine skips normal drawing, so
            // drive one render manually before grabbing the texture (same
            // workaround as mcp_bridge.gd _ensure_frame_rendered).
            if (!DisplayServer.WindowCanDraw())
            {
                RenderingServer.ForceDraw(false, 0.0);
            }
            Image img = vp.GetTexture()?.GetImage();
            if (img == null)
            {
                GD.PrintErr("[Shots] no viewport image for " + name);
                return;
            }

            string path = "user://shots/" + name + ".png";
            Error err = img.SavePng(path);
            GD.Print(string.Format("[Shots] saved {0} err={1} size={2}", path, err, img.GetSize()));
        }
    }
}
