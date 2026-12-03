#!/usr/bin/env python3
"""Apply Unity prefab Visuals pos+scale to Godot enemy entity scenes.

Unity enemies wrap the raw FBX model in a 'Visuals' child with a per-enemy
uniform scale (see Menu.unity-era dump: Hoverbuggy 0.306, Hovertank 0.375,
Hoverboss 0.321, ...). The Godot scenes instantiated the GLBs at scale 1,
making enemies ~3x too large (which also buried their HP bars inside the
vehicle bodies). This script injects the Unity-authored transforms.
"""
import re

# scene -> (mesh node names, Visuals pos y, Visuals uniform scale)
FIXES = {
    "Hoverbuggy":      (["Mesh"], 0.0, 0.30601686),
    "SuperHoverbuggy": (["Mesh"], 0.0, 0.30602),
    "Hovertank":       (["Base", "Turret"], 0.246, 0.37529016),
    "SuperHovertank":  (["Base", "Turret"], 0.246, 0.39185607),
    "Hoverboss":       (["Base", "Turret"], 0.327, 0.3205244),
    "SuperHoverboss":  (["Base", "Turret"], 0.327, 0.32051998),
}

for scene, (nodes, posy, s) in FIXES.items():
    p = f"GameMain/Entities/{scene}.tscn"
    text = open(p).read()
    for n in nodes:
        marker = f'[node name="{n}" parent="." instance='
        idx = text.index(marker)
        line_end = text.index("\n", idx)
        header_end = line_end + 1
        # does an existing transform line directly follow?
        next_line_end = text.index("\n", header_end)
        next_line = text[header_end:next_line_end]
        tr = (
            f"transform = Transform3D({s}, 0, 0, 0, {s}, 0, 0, 0, {s}, 0, {posy}, 0)\n"
        )
        if next_line.startswith("transform = "):
            text = text[:header_end] + tr + text[next_line_end + 1:]
        else:
            text = text[:header_end] + tr + text[header_end:]
    open(p, "w").write(text)
    print(f"{scene}: applied scale {s} pos_y {posy} on {nodes}")
