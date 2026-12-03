using Godot;
using Shefu.Runtime;
using Flower;
using Flower.Data;

namespace Flower
{
    /// <summary>
    /// Parity demo driver for enemy HP bars and death effects.
    /// -- --hpbar-demo=1: 65% damage, bar semantics frames (hidden at full HP,
    ///    green+red anchored bars), wide shot with the authored camera.
    /// -- --death-demo=1: lethal damage, death-explosion frame sequence
    ///    (flash / fire+sparks / smoke trail / late smoke).
    /// Loads level 1, starts a wave, freezes enemies for stable framing.
    /// Writes user://shots/hpbar_demo/.
    /// </summary>
    public partial class HpBarDemoCapture : Node
    {
        private bool armed;
        private bool deathMode;
        private bool levelLoaded;
        private bool waveStarted;
        private bool damaged;
        private int frameIndex;
        private float timer;
        private Transform3D? savedAuthoredCamera;
        private Transform3D? frozenCameraTransform;

        public override void _Ready()
        {
            foreach (string arg in OS.GetCmdlineUserArgs())
            {
                if (arg.StartsWith("--death-demo"))
                {
                    armed = true;
                    deathMode = true;
                    SetProcess(true);
                    ProcessPriority = 100;
                    string dir = "user://shots/hpbar_demo";
                    DirAccess.MakeDirRecursiveAbsolute(dir);
                    GD.Print("[HpBarDemo] armed (death mode), dir=" + ProjectSettings.GlobalizePath(dir));
                    return;
                }

                if (arg.StartsWith("--hpbar-demo"))
                {
                    armed = true;
                    SetProcess(true);
                    // Run AFTER CameraInput in the frame so the debug camera
                    // pose asserted below wins every frame.
                    ProcessPriority = 100;
                    string dir = "user://shots/hpbar_demo";
                    DirAccess.MakeDirRecursiveAbsolute(dir);
                    GD.Print("[HpBarDemo] armed, dir=" + ProjectSettings.GlobalizePath(dir));
                    return;
                }
            }

            SetProcess(false);
        }

        public override void _Process(double delta)
        {
            if (!armed)
            {
                return;
            }

            // CameraInput re-poses the camera every frame and the level flow
            // broadcasts Resume() over one-shot pauses, so the debug reframe
            // must re-assert the pose every frame (ScreenshotDriver lesson).
            if (frameIndex >= 3 && frozenCameraTransform.HasValue)
            {
                FreezeCameraInputRecursive(GetTree().CurrentScene);
                if (GetViewport().GetCamera3D() is Camera3D cam)
                {
                    cam.GlobalTransform = frozenCameraTransform.Value;
                }
            }

            timer += (float)delta;

            if (!levelLoaded)
            {
                bool menuOpen = GameEntry.UI != null && GameEntry.UI.HasUIForm(EnumUIForm.UIMainMenuForm);
                if (!menuOpen || timer < 1.5f)
                {
                    return;
                }

                DataLevel dataLevel = GameEntry.Data.GetData<DataLevel>();
                LevelData levelData = dataLevel?.GetLevelData(1);
                if (levelData == null)
                {
                    GD.PrintErr("[HpBarDemo] FAIL: level data missing");
                    GetTree().Quit(1);
                    return;
                }

                GameEntry.Event.FireNow(this, LoadLevelEventArgs.Create(levelData));
                levelLoaded = true;
                timer = 0f;
                return;
            }

            if (!waveStarted && timer > 2.0f)
            {
                GameEntry.Event.FireNow(this, StartWaveEventArgs.Create());
                waveStarted = true;
                timer = 0f;
                return;
            }

            if (!waveStarted)
            {
                return;
            }

            // Let enemies reach the in-view road section (leaders enter the
            // frame around t≈7s), then run the damage sequence.
            if (frameIndex == 0 && timer > 6.6f)
            {
                Capture("frame_0_undamaged");
                frameIndex = 1;
                return;
            }

            if (frameIndex == 1 && timer > 7.0f)
            {
                MoveCameraToEnemies();
                int count = DamageAllEnemies(deathMode);
                if (count == 0)
                {
                    GD.PrintErr("[HpBarDemo] FAIL: no enemy found after wave start");
                    GetTree().Quit(1);
                    return;
                }

                damaged = true;
                frameIndex = 2;
                timer = 0f;
                return;
            }

            if (frameIndex == 2 && damaged && timer > (deathMode ? 0.12f : 0.3f))
            {
                if (deathMode)
                {
                    Capture("frame_1_death_flash");
                }
                else
                {
                    Capture("frame_1_damaged");
                    DumpHpBars();
                }

                frameIndex = 3;
                return;
            }

            if (frameIndex == 3 && timer > 0.5f)
            {
                Capture(deathMode ? "frame_2_death_mid" : "frame_2_damaged_later");
                frameIndex = 4;
                timer = 0f;
                return;
            }

            if (frameIndex == 4 && timer > (deathMode ? 0.8f : 0.4f))
            {
                if (deathMode)
                {
                    Capture("frame_3_death_smoke");
                    Capture("frame_4_death_late");
                    GD.Print("[HpBarDemo] done (death)");
                    GetTree().Quit(0);
                    return;
                }

                Capture("frame_3_wide_damaged");
                GD.Print("[HpBarDemo] done");
                GetTree().Quit(0);
            }
        }

        /// <summary>
        /// Debug-only reframe: translate the level camera closer to the frozen
        /// enemies (LookAt the focus) so bars/explosions fill the frame. The
        /// authored camera data is untouched — runtime-only.
        /// </summary>
        private void MoveCameraToEnemies()
        {
            Camera3D cam = GetViewport().GetCamera3D();
            EntityEnemy target = FindDamagedEnemy(GetTree().Root);
            if (cam == null || target == null)
            {
                GD.Print("[HpBarDemo] camera/enemy missing for reframe");
                return;
            }

            Vector3 focus = target.FollowPoint;
            Vector3 dir = (cam.GlobalPosition - focus).Normalized();
            savedAuthoredCamera = cam.GlobalTransform;
            cam.GlobalPosition = focus + dir * 5.0f;
            Vector3 up = cam.GlobalTransform.Basis.Y;
            cam.LookAt(focus, up);
            frozenCameraTransform = cam.GlobalTransform;
            GD.Print(string.Format(
                "[HpBarDemo] camera moved to ({0:F2},{1:F2},{2:F2}) focusing '{3}'",
                cam.GlobalPosition.X, cam.GlobalPosition.Y, cam.GlobalPosition.Z, target.Name));
        }

        private void FreezeCameraInputRecursive(Node node)
        {
            if (node is CameraInput cameraInput)
            {
                cameraInput.AutoPan = false;
                cameraInput.Pause();
                return;
            }

            foreach (Node child in node.GetChildren())
            {
                FreezeCameraInputRecursive(child);
            }
        }

        private EntityEnemy FindDamagedEnemy(Node node)
        {
            foreach (Node child in node.GetChildren())
            {
                if (child is EntityEnemy enemy && !enemy.IsDeath)
                {
                    return enemy;
                }

                EntityEnemy nested = FindDamagedEnemy(child);
                if (nested != null)
                {
                    return nested;
                }
            }

            return null;
        }

        /// <summary>
        /// Damage every living enemy; lethal in death mode (with freeze so the
        /// explosion is the only motion), 65% in hpbar mode.
        /// </summary>
        private int DamageAllEnemies(bool lethal)
        {
            int count = 0;
            DamageRecursive(GetTree().Root, ref count, lethal);
            GD.Print($"[HpBarDemo] damaged {count} enemies (lethal={lethal})");
            return count;
        }

        private void DamageRecursive(Node node, ref int count, bool lethal)
        {
            if (node is EntityEnemy enemy && !enemy.IsDeath)
            {
                if (lethal)
                {
                    enemy.ApplySlow(1.0f, 10f);
                    enemy.TakeDamage(999999f);
                }
                else
                {
                    enemy.TakeDamage(enemy.MaxHP * 0.65f);
                }

                count++;
            }

            foreach (Node child in node.GetChildren())
            {
                DamageRecursive(child, ref count, lethal);
            }
        }

        private void DumpHpBars()
        {
            Camera3D cam = GetViewport().GetCamera3D();
            if (cam != null)
            {
                GD.Print(string.Format(
                    "[HpBarDbg] camera now=({0:F2},{1:F2},{2:F2}) current={3} parent={4}",
                    cam.GlobalPosition.X, cam.GlobalPosition.Y, cam.GlobalPosition.Z,
                    cam.Current, cam.GetParent()?.Name));
            }

            DumpHpBarRecursive(GetTree().Root, 0);
        }

        private void DumpHpBarRecursive(Node node, int depth)
        {
            if (node is EntityHPBar bar)
            {
                Camera3D cam = GetViewport().GetCamera3D();
                Vector3 p = bar.GlobalPosition;
                string screenPos = "noCam";
                if (cam != null)
                {
                    Vector2 sp = cam.UnprojectPosition(p);
                    screenPos = $"({sp.X:F0},{sp.Y:F0})";
                }

                Node3D green = bar.GetNodeOrNull<Node3D>("Root/GreenAnchor");
                GD.Print(string.Format(
                    "[HpBarDbg] '{0}' barVisible={1} screen={2} greenAnchor={3}",
                    bar.Name, bar.Visible, screenPos,
                    green != null ? green.Scale.ToString() : "null"));
            }

            foreach (Node child in node.GetChildren())
            {
                DumpHpBarRecursive(child, depth + 1);
            }
        }

        private void Capture(string name)
        {
            Viewport vp = GetViewport();
            Image img = vp.GetTexture()?.GetImage();
            if (img == null)
            {
                GD.PrintErr("[HpBarDemo] no viewport image");
                return;
            }

            string path = "user://shots/hpbar_demo/" + name + ".png";
            Error err = img.SavePng(path);
            GD.Print($"[HpBarDemo] saved {name} err={err}");
        }
    }
}
