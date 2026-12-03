using Godot;
using Shefu.Runtime;

namespace Flower
{
    /// <summary>
    /// 超级塔（导弹阵列）发射器：对多目标齐射。
    /// </summary>
    public class SuperTowerLauncher : Launcher
    {
        [System.NonSerialized] public int MaxMissiles = 4;
        [System.NonSerialized] public BallisticFireMode FireMode = BallisticFireMode.LockedArcHeight;
        [System.NonSerialized] public float ArcHeight = 8f;

        private readonly System.Collections.Generic.List<EntityTargetable> buffer = new System.Collections.Generic.List<EntityTargetable>();

        public override void Launch(Attacker attacker, EntityTargetable target)
        {
            if (attacker == null || attacker.Data == null)
            {
                return;
            }

            Targetter targetter = EntityLogicEx.FindChildOfType<Targetter>(attacker.GetParent() ?? attacker);
            buffer.Clear();
            if (targetter != null)
            {
                targetter.FindAll(attacker.Range, buffer);
            }

            if (buffer.Count == 0 && target != null)
            {
                buffer.Add(target);
            }

            int count = 0;
            Node3D muzzle = attacker.GetEffectPoint();
            Vector3 origin = muzzle != null ? muzzle.GlobalPosition : attacker.GlobalPosition;

            foreach (EntityTargetable t in buffer)
            {
                if (t == null || !t.IsTargetable)
                {
                    continue;
                }

                Vector3 dir = t.TargetPosition - origin;
                if (dir.LengthSquared() > 0.0001f)
                {
                    dir = dir.Normalized();
                }
                else
                {
                    dir = Vector3.Forward;
                }

                LaunchProjectile(attacker, t, attacker.Data.ProjectileEntityId, attacker.Data.ProjectileDataId, dir, true, FireMode, ArcHeight);
                count++;
                if (count >= MaxMissiles)
                {
                    break;
                }
            }
        }
    }
}
