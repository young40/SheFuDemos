#!/usr/bin/env python3
"""Generic Unity->Godot directional light transform calculator.

Usage: python3 calc_light.py <qx> <qy> <qz> <qw> [posY]
Maps the Unity light forward through the project position mapping
M(x,y,z) = (-z, y, -x) and prints the .tscn row-major Transform3D.
"""
import math
import sys

q = tuple(float(v) for v in sys.argv[1:5])
posy = sys.argv[5] if len(sys.argv) > 5 else "18"


def cross(a, b):
    return (a[1] * b[2] - a[2] * b[1],
            a[2] * b[0] - a[0] * b[2],
            a[0] * b[1] - a[1] * b[0])


def qrot(q, v):
    qv = q[:3]
    qw = q[3]
    t = (qy * v[2] - qz * v[1] if False else 0,)  # placeholder, replaced below
    # full formula: t = qv x v + w*v ; out = v + 2*(qv x t)
    t = cross(qv, v)
    t = (t[0] + qw * v[0], t[1] + qw * v[1], t[2] + qw * v[2])
    c = cross(qv, t)
    return (v[0] + 2 * c[0], v[1] + 2 * c[1], v[2] + 2 * c[2])


def norm(v):
    l = math.sqrt(sum(a * a for a in v))
    return tuple(a / l for a in v)


fwd_u = qrot(q, (0.0, 0.0, 1.0))
elev_u = math.degrees(math.asin(fwd_u[1]))
fwd_g = norm((-fwd_u[2], fwd_u[1], -fwd_u[0]))
elev_g = math.degrees(math.asin(-fwd_g[1]))
print(f"Unity forward: ({fwd_u[0]:.6f}, {fwd_u[1]:.6f}, {fwd_u[2]:.6f}) elev {elev_u:.1f}")
print(f"Godot dir:     ({fwd_g[0]:.6f}, {fwd_g[1]:.6f}, {fwd_g[2]:.6f}) elev {elev_g:.1f}")

zcol = (-fwd_g[0], -fwd_g[1], -fwd_g[2])
up = (0.0, 1.0, 0.0)
xcol = norm(cross(up, zcol))
ycol = cross(zcol, xcol)
r0 = (xcol[0], ycol[0], zcol[0])
r1 = (xcol[1], ycol[1], zcol[1])
r2 = (xcol[2], ycol[2], zcol[2])
vals = [r0[0], r0[1], r0[2], r1[0], r1[1], r1[2], r2[0], r2[1], r2[2]]
print("Transform3D(" + ", ".join(f"{v:.6f}" for v in vals) + f", 0, {posy}, 0)")
