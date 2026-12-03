using Godot;

namespace Flower
{
    /// <summary>
    /// 弹道解算：给定起点/终点/重力，求初速度与飞行时间。
    /// </summary>
    public static class Ballistics
    {
        public const float DefaultGravity = 9.8f;

        /// <summary>
        /// 计算抛物线初速度（低弧）。失败返回 false。
        /// </summary>
        public static bool TryCalculateLaunchVelocity(
            Vector3 origin,
            Vector3 target,
            float gravity,
            BallisticFireMode mode,
            float fixedAngleDegrees,
            float lockedArcHeight,
            out Vector3 velocity,
            out float flightTime)
        {
            velocity = Vector3.Zero;
            flightTime = 0f;

            Vector3 toTarget = target - origin;
            Vector3 horizontal = new Vector3(toTarget.X, 0f, toTarget.Z);
            float distance = horizontal.Length();
            float heightDiff = toTarget.Y;

            if (distance < 0.001f && Mathf.Abs(heightDiff) < 0.001f)
            {
                return false;
            }

            gravity = Mathf.Max(0.01f, gravity);

            float angleRad;
            switch (mode)
            {
                case BallisticFireMode.FixedAngle:
                    angleRad = Mathf.DegToRad(Mathf.Clamp(fixedAngleDegrees, 1f, 89f));
                    break;

                case BallisticFireMode.LockedArcHeight:
                {
                    // 最高点相对起点高度
                    float h = Mathf.Max(0.1f, lockedArcHeight);
                    // v_y^2 = 2*g*h  =>  t_up = v_y/g = sqrt(2h/g)
                    // 总时间：上升 + 下降 (h + heightDiff)
                    float tUp = Mathf.Sqrt(2f * h / gravity);
                    float fallHeight = h + heightDiff;
                    if (fallHeight <= 0f)
                    {
                        // 目标高于或等于弧顶：退化为固定角
                        angleRad = Mathf.DegToRad(45f);
                        break;
                    }

                    float tDown = Mathf.Sqrt(2f * fallHeight / gravity);
                    flightTime = tUp + tDown;
                    if (flightTime <= 0f || distance < 0.001f)
                    {
                        return false;
                    }

                    float vx = distance / flightTime;
                    float vy = Mathf.Sqrt(2f * gravity * h);
                    Vector3 dir = distance > 0.001f ? horizontal / distance : Vector3.Forward;
                    velocity = dir * vx + Vector3.Up * vy;
                    return true;
                }

                case BallisticFireMode.AutoArc:
                default:
                {
                    // 45 度，若目标更高则略抬高
                    float tan = 1f + heightDiff / Mathf.Max(distance, 0.001f);
                    angleRad = Mathf.Atan(Mathf.Max(0.2f, tan));
                    angleRad = Mathf.Clamp(angleRad, Mathf.DegToRad(20f), Mathf.DegToRad(75f));
                    break;
                }
            }

            // 标准抛物线解：已知角度求速度
            float cos = Mathf.Cos(angleRad);
            float sin = Mathf.Sin(angleRad);
            if (cos < 0.001f)
            {
                return false;
            }

            float denom = 2f * cos * cos * (distance * Mathf.Tan(angleRad) - heightDiff);
            if (denom <= 0.001f)
            {
                // 退化：直线速度
                flightTime = distance / Mathf.Max(1f, 20f);
                Vector3 dir = distance > 0.001f ? horizontal / distance : Vector3.Forward;
                velocity = dir * 20f + Vector3.Up * (heightDiff / Mathf.Max(flightTime, 0.01f));
                return true;
            }

            float speedSq = gravity * distance * distance / denom;
            if (speedSq <= 0f)
            {
                return false;
            }

            float speed = Mathf.Sqrt(speedSq);
            flightTime = distance / (speed * cos);
            Vector3 launchDir = distance > 0.001f ? horizontal / distance : Vector3.Forward;
            velocity = launchDir * (speed * cos) + Vector3.Up * (speed * sin);
            return true;
        }

        /// <summary>
        /// 抛物线位置。
        /// </summary>
        public static Vector3 EvaluatePosition(Vector3 origin, Vector3 velocity, float gravity, float time)
        {
            return origin + velocity * time + 0.5f * Vector3.Down * gravity * time * time;
        }
    }
}
