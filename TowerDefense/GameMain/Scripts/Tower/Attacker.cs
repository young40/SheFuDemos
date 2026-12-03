using Godot;
using Shefu.Runtime;
using System.Collections.Generic;

namespace Flower
{
    /// <summary>
    /// 攻击者：冷却 + 目标跟踪 + 调用 Launcher 发射。
    /// 场景中作为 Node3D 子节点；可挂 Targetter 与若干炮口挂点。
    /// </summary>
    public partial class Attacker : Node3D
    {
        [Export] public NodePath TargetterPath { get; set; } = new NodePath("../Targetter");
        [Export] public NodePath[] EffectPointPaths { get; set; } = System.Array.Empty<NodePath>();
        [Export] public float DefaultFireRate { get; set; } = 1f;
        [Export] public float DefaultRange { get; set; } = 6f;
        [Export] public float RotateSpeed { get; set; } = 8f;

        private AttackerData data;
        private Targetter targetter;
        private ILauncher launcher;
        private EntityTargetable target;
        private RandomSound randomSound;
        private float cooldown;
        private bool firing;
        private readonly List<Node3D> effectPoints = new List<Node3D>();
        private readonly List<EntityTargetable> multiBuffer = new List<EntityTargetable>();
        private Node3D yawPivot;

        public AttackerData Data => data;
        public EntityTargetable Target => target;
        public bool IsFiring => firing;
        public IReadOnlyList<Node3D> EffectPoints => effectPoints;
        public Node3D YawPivot => yawPivot;

        public float FireRate => data?.FireRate > 0f ? data.FireRate : DefaultFireRate;
        public float Range => data?.Range > 0f ? data.Range : DefaultRange;
        public bool IsMultiAttack => data?.IsMultiAttack ?? false;

        public override void _Ready()
        {
            targetter = GetNodeOrNull<Targetter>(TargetterPath);
            if (targetter == null)
            {
                targetter = EntityLogicEx.FindChildOfType<Targetter>(GetParent() ?? this);
            }

            effectPoints.Clear();
            if (EffectPointPaths != null)
            {
                foreach (NodePath path in EffectPointPaths)
                {
                    Node3D point = GetNodeOrNull<Node3D>(path);
                    if (point != null)
                    {
                        effectPoints.Add(point);
                    }
                }
            }

            if (effectPoints.Count == 0)
            {
                Node3D fallback = GetNodeOrNull<Node3D>("EffectPoint") ?? EntityLogicEx.FindChildOfType<Node3D>(this);
                if (fallback != null)
                {
                    effectPoints.Add(fallback);
                }
            }

            // 默认炮口：自身
            if (effectPoints.Count == 0)
            {
                effectPoints.Add(this);
            }

            yawPivot = GetNodeOrNull<Node3D>("../Visual") ?? GetNodeOrNull<Node3D>("Visual") ?? this;
        }

        /// <summary>
        /// 动态创建 Attacker 时补齐依赖（占位场景无 Targetter/EffectPoint）。
        /// </summary>
        public void EnsureInitialized(Node3D owner)
        {
            if (targetter == null)
            {
                targetter = GetNodeOrNull<Targetter>(TargetterPath)
                    ?? EntityLogicEx.FindChildOfType<Targetter>(owner ?? this)
                    ?? owner?.GetNodeOrNull<Targetter>("Targetter");
            }

            if (effectPoints.Count == 0)
            {
                effectPoints.Add(this);
            }

            if (yawPivot == null)
            {
                yawPivot = owner ?? this;
            }

            if (launcher == null)
            {
                launcher = new CommonLauncher();
            }
        }

        public void Configure(AttackerData attackerData, ILauncher customLauncher = null)
        {
            data = attackerData;
            if (customLauncher != null)
            {
                launcher = customLauncher;
            }
            else if (launcher == null)
            {
                launcher = new CommonLauncher();
            }
        }

        public void SetLauncher(ILauncher customLauncher)
        {
            launcher = customLauncher;
        }

        public void SetRandomSound(RandomSound sound)
        {
            randomSound = sound;
        }

        public void ConfigureFireSounds(System.Collections.Generic.IEnumerable<EnumSound> sounds)
        {
            if (randomSound == null)
            {
                randomSound = new RandomSound();
                randomSound.Name = "RandomSound";
                AddChild(randomSound);
            }

            randomSound.Configure(sounds);
        }

        public void SetTarget(EntityTargetable newTarget)
        {
            target = newTarget;
        }

        public void StartFire()
        {
            firing = true;
        }

        public void StopFire()
        {
            firing = false;
            cooldown = 0f;
        }

        public Node3D GetEffectPoint(int index = 0)
        {
            if (effectPoints.Count == 0)
            {
                return this;
            }

            return effectPoints[Mathf.Clamp(index, 0, effectPoints.Count - 1)];
        }

        public override void _Process(double delta)
        {
            if (!firing)
            {
                return;
            }

            float dt = (float)delta;

            // 目标失效时自动再索敌
            if (target == null || !target.IsTargetable)
            {
                target = targetter?.FindClosest(Range);
                if (target == null)
                {
                    return;
                }
            }

            // 旋转朝向
            LookAtTarget(dt);

            cooldown -= dt;
            if (cooldown > 0f)
            {
                return;
            }

            cooldown = FireRate > 0f ? 1f / FireRate : 1f;
            FireOnce();
        }

        private void LookAtTarget(float dt)
        {
            if (target == null || yawPivot == null)
            {
                return;
            }

            Vector3 desired = EntityLogicEx.LookRotationY(yawPivot.GlobalPosition, target.TargetPosition);
            yawPivot.GlobalRotation = yawPivot.GlobalRotation.Slerp(desired, Mathf.Clamp(RotateSpeed * dt, 0f, 1f));
        }

        private void FireOnce()
        {
            if (launcher == null)
            {
                launcher = new CommonLauncher();
            }

            if (randomSound == null)
            {
                randomSound = GetNodeOrNull<RandomSound>("RandomSound")
                    ?? EntityLogicEx.FindChildOfType<RandomSound>(GetParent() ?? this);
            }

            EnumSound fireSound = randomSound?.GetRandomSound() ?? EnumSound.None;
            if (fireSound != EnumSound.None)
            {
                GameEntry.Sound?.PlaySound(fireSound, GetParent() as Node3D ?? this);
            }

            if (IsMultiAttack && targetter != null)
            {
                targetter.FindAll(Range, multiBuffer);
                int fired = 0;
                foreach (EntityTargetable t in multiBuffer)
                {
                    if (t == null || !t.IsTargetable)
                    {
                        continue;
                    }

                    launcher.Launch(this, t);
                    fired++;
                    if (fired >= 4)
                    {
                        break;
                    }
                }

                if (fired == 0 && target != null)
                {
                    launcher.Launch(this, target);
                }
            }
            else if (target != null)
            {
                launcher.Launch(this, target);
            }
        }
    }
}
