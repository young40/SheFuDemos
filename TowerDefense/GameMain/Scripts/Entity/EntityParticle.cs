using Godot;

namespace Flower
{
    /// <summary>
    /// 粒子/特效实体：显示并可选择自动隐藏。
    /// 场景可含 GpuParticles3D / CpuParticles3D / CpuParticles2D 等。
    /// </summary>
    public partial class EntityParticle : Entity
    {
        [Export] public bool AutoRestart { get; set; } = true;

        private Node3D followTarget;
        private Vector3 followOffset;
        private bool following;

        public override void OnShow(object userData)
        {
            base.OnShow(userData);
            following = false;
            followTarget = null;

            if (userData is EntityData entityData)
            {
                GlobalPosition = entityData.Position;
                Quaternion = entityData.Rotation;
            }

            if (userData is EntityDataFollower followerData)
            {
                if (followerData.Follow != null)
                {
                    Follow(followerData.Follow, followerData.Offset);
                }

                if (followerData.ShowSound != EnumSound.None)
                {
                    GameEntry.Sound?.PlaySound(followerData.ShowSound, this);
                }
            }

            if (AutoRestart)
            {
                RestartParticles();
            }
        }

        public override void OnHide(bool isShutdown, object userData)
        {
            following = false;
            followTarget = null;
            StopParticles();
            base.OnHide(isShutdown, userData);
        }

        /// <summary>
        /// 跟随目标节点。
        /// </summary>
        public void Follow(Node3D target, Vector3 offset)
        {
            followTarget = target;
            followOffset = offset;
            following = target != null;
        }

        public override void OnUpdate(float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(elapseSeconds, realElapseSeconds);

            if (following && followTarget != null && GodotObject.IsInstanceValid(followTarget))
            {
                GlobalPosition = followTarget.GlobalPosition + followOffset;
            }
        }

        public void RestartParticles()
        {
            foreach (Node child in GetChildren())
            {
                switch (child)
                {
                    case GpuParticles3D gpu:
                        gpu.Restart();
                        break;
                    case CpuParticles3D cpu:
                        cpu.Restart();
                        break;
                }
            }
        }

        public void StopParticles()
        {
            foreach (Node child in GetChildren())
            {
                switch (child)
                {
                    case GpuParticles3D gpu:
                        gpu.Emitting = false;
                        break;
                    case CpuParticles3D cpu:
                        cpu.Emitting = false;
                        break;
                }
            }
        }
    }
}
