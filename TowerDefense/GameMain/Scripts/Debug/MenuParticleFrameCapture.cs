using Godot;
using System.IO;

namespace Flower
{
    /// <summary>
    /// Captures a burst of menu frames to prove the K8 tower particle
    /// effect flashes (on/off across the 4s interval) rather than being
    /// static. Usage: godot -- --particle-frames=1
    /// Writes user://shots/particle_frames/frame_NN.png (one per 0.25s).
    /// </summary>
    public partial class MenuParticleFrameCapture : Node
    {
        private bool armed;
        private float timer;
        private int frameIndex;
        private int menuSeen;

        public override void _Ready()
        {
            foreach (string arg in OS.GetCmdlineUserArgs())
            {
                if (arg.StartsWith("--particle-frames"))
                {
                    armed = true;
                    SetProcess(true);
                    string dir = "user://shots/particle_frames";
                    DirAccess.MakeDirRecursiveAbsolute(dir);
                    GD.Print("[PfxShots] armed, dir=" + ProjectSettings.GlobalizePath(dir));
                }
            }

            if (!armed)
            {
                SetProcess(false);
            }
        }

        public override void _Process(double delta)
        {
            if (!armed)
            {
                return;
            }

            timer += (float)delta;

            // Wait for the menu scene (id=2) to be current before capturing.
            var menuNode = GetTree().CurrentScene?.GetNodeOrNull("TowerLeft");
            if (menuNode == null)
            {
                if (timer > 15.0f)
                {
                    GD.Print("[PfxShots] menu never appeared; giving up");
                    GetTree().Quit(1);
                }
                return;
            }

            // Capture ~30 frames across two 4s intervals (t=0..7.5s).
            if (frameIndex < 30 && timer >= frameIndex * 0.25f + 0.5f)
            {
                Capture($"frame_{frameIndex:00}");
                frameIndex++;
            }

            if (frameIndex >= 30)
            {
                GD.Print("[PfxShots] done, captured " + frameIndex + " frames");
                GetTree().Quit(0);
            }
        }

        private void Capture(string name)
        {
            Viewport vp = GetViewport();
            Image img = vp.GetTexture()?.GetImage();
            if (img == null)
            {
                GD.PrintErr("[PfxShots] no viewport image");
                return;
            }

            string path = "user://shots/particle_frames/" + name + ".png";
            Error err = img.SavePng(path);
            GD.Print($"[PfxShots] saved {name} err={err}");
        }
    }
}
