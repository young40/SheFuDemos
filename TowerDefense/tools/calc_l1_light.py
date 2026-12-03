#!/usr/bin/env python3
"""Compute the Godot DirectionalLight3D transform for L1 from the Unity
quaternion via the project-standard M·R·M⁻¹ direction mapping
(M(x,y,z) = (-z, y, -x)), and print the .tscn row-major values."""
import math

q = (-0.38714936, -0.3261011, 0.84952205, -0.14861277)  # x,y,z,w
x, y, z, w = q


def cross(a, b):
    return (a[1] * b[2] - a[2] * b[1],
            a[2] * b[0] - a[0] * b[2],
            a[0] * b[1] - a[1] * b[0])


def qrot(q, v):
    qx, qy, qz = q[0], q[1], q[2]
    qw = q[3]
    qv = (qx, qy, qz)
    t = (qy * v[2] - qz * v[1], qz * v[0] - qx * v[2], qx * v[1] - qy * v[0])
    t = (t[0] + qw * v[0], t[1] + qw * v[1], t[2] + qw * v[2])
    c = cross(qv, t)
    return (v[0] + 2 * c[0], v[1] + 2 * c[1], v[2] + 2 * c[2])


def norm(v):
    l = math.sqrt(v[0] * v[0] + v[1] * v[1] + v[2] * v[2])
    return (v[0] / l, v[1] / l, v[2] / l)


fwd_u = qrot(q, (0.0, 0.0, 1.0))
print("Unity light forward:", tuple(round(v, 6) for v in fwd_u),
      "elev_deg:", round(math.degrees(math.asin(fwd_u[1])), 2))

# M(x,y,z) = (-z, y, -x)
fwd_g = norm((-fwd_u[2], fwd_u[1], -fwd_u[0]))
print("Godot light direction:", tuple(round(v, 6) for v in fwd_g),
      "elev_deg:", round(math.degrees(math.asin(-fwd_g[1])), 2))

zcol = (-fwd_g[0], -fwd_g[1], -fwd_g[2])
up = (0.0, 1.0, 0.0)
xcol = norm(cross(up, zcol))
ycol = cross(zcol, xcol)
print("basis x:", tuple(round(v, 6) for v in xcol))
print("basis y:", tuple(round(v, 6) for v in ycol))
print("basis z:", tuple(round(v, 6) for v in zcol))
# .tscn is row-major: r0=(x.x, y.x, z.x) ...
r0 = (xcol[0], ycol[0], zcol[0])
r1 = (xcol[1], ycol[1], zcol[1])
r2 = (xcol[2], ycol[2], zcol[2])
vals = [r0[0], r0[1], r0[2], r1[0], r1[1], r1[2], r2[0], r2[1], r2[2]]
print("Transform3D(" + ", ".join(f"{v:.6f}" for v in vals) + ", 0, 18, 0)")
