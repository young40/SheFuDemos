using Godot;

namespace Flower
{
    /// <summary>
    /// 关卡相机：挂在 GameCamera 节点上，子节点为 Camera3D。
    /// 边缘/键盘平移 + 阻尼跟随；滚轮缩放 + 越界弹性回弹。
    /// </summary>
    public partial class CameraInput : Node3D, IPause
    {
        [Export] public float ScreenPanThreshold { get; set; } = 40f;
        [Export] public float PanSpeed { get; set; } = 28f;
        [Export] public float MovementDamp { get; set; } = 10f;
        [Export] public float ZoomSpeed { get; set; } = 4f;
        [Export] public float MinZoom { get; set; } = 12f;
        [Export] public float MaxZoom { get; set; } = 40f;
        [Export] public float ZoomSpringMax { get; set; } = 55f;
        [Export] public float ZoomLogFactor { get; set; } = 8f;
        [Export] public float ZoomRecoverSpeed { get; set; } = 6f;
        [Export] public float MinPitchDeg { get; set; } = 62f;
        [Export] public float MaxPitchDeg { get; set; } = 78f;
        [Export] public float Fov { get; set; } = 55f;
        /// <summary>World yaw applied to camera forward (levels rebuilt on the
        /// Unity-mapped frame look along -X).</summary>
        [Export] public float YawDeg { get; set; } = 90f;
        /// <summary>Master switch for edge/keyboard panning. Screenshot and
        /// smoke drivers turn this off so the authored pose stays put.</summary>
        [Export] public bool AutoPan { get; set; } = true;
        /// <summary>Authored camera offset relative to this node (the look
        /// pivot), mapped from the Unity camera pose. When set, the initial
        /// frame reproduces the Unity baseline exactly (yaw/pitch/zoom start
        /// are all derived from it); user zoom/pan then takes over as usual.</summary>
        [Export] public Vector3 AuthoredCameraOffset { get; set; } = Vector3.Zero;
        [Export] public float MinX { get; set; } = -5f;
        [Export] public float MaxX { get; set; } = 40f;
        [Export] public float MinZ { get; set; } = -5f;
        [Export] public float MaxZ { get; set; } = 30f;

        private bool pause;
        private Camera3D camera;
        private float targetZoom = 22f;
        private float rawZoom = 22f;
        private float currentZoom = 22f;
        private Vector3 targetPosition;

        public override void _Ready()
        {
            camera = GetNodeOrNull<Camera3D>("Camera3D");
            if (camera == null)
            {
                foreach (Node child in GetChildren())
                {
                    if (child is Camera3D cam)
                    {
                        camera = cam;
                        break;
                    }
                }
            }

            if (camera == null)
            {
                camera = new Camera3D();
                camera.Name = "Camera3D";
                AddChild(camera);
            }

            camera.Current = true;
            if (Fov > 0f)
            {
                camera.Fov = Fov;
            }
            targetPosition = Position;
            if (AuthoredCameraOffset != Vector3.Zero)
            {
                // Start the zoom interaction from the authored distance.
                float authoredDist = AuthoredCameraOffset.Length();
                targetZoom = authoredDist;
                rawZoom = authoredDist;
                currentZoom = authoredDist;
            }
            ApplyCameraTransform();
            if (AuthoredCameraOffset != Vector3.Zero)
            {
                // Reproduce the Unity baseline pose: derive yaw/pitch from the
                // offset geometry (camera looks back at the pivot).
                Vector3 o = AuthoredCameraOffset;
                float dist = o.Length();
                float pitchRad = Mathf.Asin(Mathf.Clamp(o.Y / dist, -1f, 1f));
                float yawRad = Mathf.Atan2(o.X, o.Z);
                camera.Position = o;
                camera.Rotation = new Vector3(-pitchRad, yawRad, 0f);
            }
        }

        public override void _Process(double delta)
        {
            if (pause || !AutoPan)
            {
                return;
            }

            float dt = (float)delta;
            Vector2 mousePos = GetViewport()?.GetMousePosition() ?? Vector2.Zero;
            Vector2 viewportSize = GetViewport()?.GetVisibleRect().Size ?? new Vector2(1920, 1080);

            // Pan directions follow the camera yaw (screen-up = forward on ground).
            float yawRadPan = Mathf.DegToRad(YawDeg);
            Vector3 panFwd = new Vector3(-Mathf.Sin(yawRadPan), 0f, -Mathf.Cos(yawRadPan));
            Vector3 panRight = new Vector3(Mathf.Cos(yawRadPan), 0f, -Mathf.Sin(yawRadPan));

            Vector3 move = Vector3.Zero;

            if (Input.IsPhysicalKeyPressed(Key.Left) || Input.IsPhysicalKeyPressed(Key.A))
            {
                move += -panRight;
            }

            if (Input.IsPhysicalKeyPressed(Key.Right) || Input.IsPhysicalKeyPressed(Key.D))
            {
                move += panRight;
            }

            if (Input.IsPhysicalKeyPressed(Key.Up) || Input.IsPhysicalKeyPressed(Key.W))
            {
                move += panFwd;
            }

            if (Input.IsPhysicalKeyPressed(Key.Down) || Input.IsPhysicalKeyPressed(Key.S))
            {
                move += -panFwd;
            }

            if (mousePos.X >= 0 && mousePos.X < ScreenPanThreshold)
            {
                move += -panRight;
            }
            else if (mousePos.X > viewportSize.X - ScreenPanThreshold && mousePos.X <= viewportSize.X)
            {
                move += panRight;
            }

            if (mousePos.Y >= 0 && mousePos.Y < ScreenPanThreshold)
            {
                move += panFwd;
            }
            else if (mousePos.Y > viewportSize.Y - ScreenPanThreshold && mousePos.Y <= viewportSize.Y)
            {
                move += -panFwd;
            }

            // Do not pan while the cursor is over GUI (HUD / tower bar / panels).
            if (move != Vector3.Zero)
            {
                Viewport vp = GetViewport();
                Control hovered = vp?.GuiGetHoveredControl();
                if (hovered != null)
                {
                    move = Vector3.Zero;
                }
            }

            if (move != Vector3.Zero)
            {
                Vector3 next = targetPosition + move.Normalized() * PanSpeed * dt;
                next.X = Mathf.Clamp(next.X, MinX, MaxX);
                next.Z = Mathf.Clamp(next.Z, MinZ, MaxZ);
                next.Y = 0f;
                targetPosition = next;
            }

            // Damped follow toward the pan target.
            Position = Position.Lerp(targetPosition, Mathf.Clamp(MovementDamp * dt, 0f, 1f));

            RecoverZoom(dt);
            currentZoom = Mathf.Lerp(currentZoom, ResolveZoomDist(), Mathf.Clamp(12f * dt, 0f, 1f));
            ApplyCameraTransform();
        }

        public override void _UnhandledInput(InputEvent @event)
        {
            if (pause)
            {
                return;
            }

            if (@event is InputEventMouseButton mouseButton && mouseButton.Pressed)
            {
                if (mouseButton.ButtonIndex == MouseButton.WheelUp)
                {
                    rawZoom = Mathf.Clamp(rawZoom - ZoomSpeed, MinZoom - 4f, ZoomSpringMax);
                }
                else if (mouseButton.ButtonIndex == MouseButton.WheelDown)
                {
                    rawZoom = Mathf.Clamp(rawZoom + ZoomSpeed, MinZoom - 4f, ZoomSpringMax);
                }
            }
        }

        /// <summary>
        /// Springy zoom: allow overshoot past soft limits, log-compressed at the edges.
        /// </summary>
        private float ResolveZoomDist()
        {
            float logBase = Mathf.Max(ZoomLogFactor, 1.01f);
            if (rawZoom > MaxZoom)
            {
                float over = Mathf.Min(rawZoom, ZoomSpringMax) - MaxZoom;
                return MaxZoom + LogBase(over + 1f, logBase);
            }

            if (rawZoom < MinZoom)
            {
                float under = MinZoom - rawZoom;
                return MinZoom - LogBase(under + 1f, logBase);
            }

            return rawZoom;
        }

        private static float LogBase(float value, float logBase)
        {
            return Mathf.Log(value) / Mathf.Log(logBase);
        }

        private void RecoverZoom(float dt)
        {
            if (rawZoom > MaxZoom)
            {
                float recover = rawZoom - MaxZoom;
                rawZoom = Mathf.Max(MaxZoom, rawZoom - recover * ZoomRecoverSpeed * dt);
            }
            else if (rawZoom < MinZoom)
            {
                float recover = MinZoom - rawZoom;
                rawZoom = Mathf.Min(MinZoom, rawZoom + recover * ZoomRecoverSpeed * dt);
            }

            targetZoom = ResolveZoomDist();
        }

        private void ApplyCameraTransform()
        {
            if (camera == null)
            {
                return;
            }

            float t = Mathf.InverseLerp(MinZoom, MaxZoom, currentZoom);
            // Ease-in so pitch change is more noticeable when zoomed out.
            t = 1f - ((1f - t) * (1f - t));
            float pitchDeg = Mathf.Lerp(MinPitchDeg, MaxPitchDeg, t);

            float height = currentZoom * 0.85f;
            float back = currentZoom * 0.28f;
            float yawRad = Mathf.DegToRad(YawDeg);
            // Offset behind the look target along the yaw'd backward axis (sin, cos).
            camera.Position = new Vector3(Mathf.Sin(yawRad) * back, height, Mathf.Cos(yawRad) * back);
            camera.Rotation = new Vector3(-Mathf.DegToRad(pitchDeg), yawRad, 0f);
        }

        public void Pause()
        {
            pause = true;
        }

        public void Resume()
        {
            pause = false;
        }
    }
}
