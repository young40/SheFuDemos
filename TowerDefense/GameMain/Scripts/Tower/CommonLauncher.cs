using Godot;

namespace Flower
{
    /// <summary>
    /// 通用发射器：按弹道类型选择直线/抛物线。
    /// </summary>
    public class CommonLauncher : Launcher
    {
        [System.NonSerialized] public BallisticFireMode FireMode = BallisticFireMode.AutoArc;
        [System.NonSerialized] public float ArcHeight = 5f;
        [System.NonSerialized] public bool ForceBallistic;

        public override void Launch(Attacker attacker, EntityTargetable target)
        {
            if (attacker == null || target == null || attacker.Data == null)
            {
                return;
            }

            Node3D muzzle = attacker.GetEffectPoint();
            Vector3 origin = muzzle != null ? muzzle.GlobalPosition : attacker.GlobalPosition;
            Vector3 dir = target.TargetPosition - origin;
            if (dir.LengthSquared() > 0.0001f)
            {
                dir = dir.Normalized();
            }
            else
            {
                dir = Vector3.Forward;
            }

            string projectileType = attacker.Data.ProjectileType;
            bool ballistic = ForceBallistic
                || projectileType == "Ballistic"
                || projectileType == "EntityProjectileBallistic";
            LaunchProjectile(attacker, target, attacker.Data.ProjectileEntityId, attacker.Data.ProjectileDataId, dir, ballistic, FireMode, ArcHeight);
        }
    }
}
