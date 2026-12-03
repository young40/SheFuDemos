#!/usr/bin/env python3
"""Patch Level1.tscn for K9 environment tone parity:
1. Env material overrides (Unity Level01_Environment.mat / Level01_Road.mat
   sRGB values, same method as PARITY 2.17 for L3/L4/L5)
2. DirectionalLight from Unity Level1.unity quaternion (M*R*M^-1 mapping),
   color (1, 0.9777, 0.8456), energy 1.3
3. WorldEnvironment: color ambient (0.28,0.28,0.28) linear (PARITY 2.19)
"""
import re

P = "GameMain/Scenes/Level1.tscn"
s = open(P).read()

# --- 1. Env1: color ambient + linear tonemap (align PARITY 2.19) ----------
old_env = """ambient_light_source = 3
ambient_light_color = Color(0.72, 0.78, 0.86, 1)
ambient_light_energy = 1.15
tonemap_mode = 2"""
new_env = """ambient_light_source = 2
ambient_light_color = Color(0.28, 0.28, 0.28, 1)
tonemap_mode = 0"""
assert old_env in s, "Env1 block anchor missing"
s = s.replace(old_env, new_env)

# --- 2. materials: insert MatEnv1/MatRoad1 before the Env1 sub_resource ----
mat_block = (
    '[sub_resource type="StandardMaterial3D" id="MatEnv1"]\n'
    "albedo_color = Color(0.45882353, 0.52156866, 0.59607846, 1)\n"
    "\n"
    '[sub_resource type="StandardMaterial3D" id="MatRoad1"]\n'
    "albedo_color = Color(0.22745098, 0.23921569, 0.29411766, 1)\n"
    "\n"
)
anchor = '[sub_resource type="Environment" id="Env1"]'
assert anchor in s
s = s.replace(anchor, mat_block + anchor, 1)

# fix load_steps: +2 resources
m = re.search(r"load_steps=(\d+)", s)
s = s.replace(f"load_steps={m.group(1)}", f"load_steps={int(m.group(1)) + 2}", 1)

# --- 3. light: Unity quaternion mapped + color/energy ----------------------
old_light = (
    "transform = Transform3D(0.866025, -0.353553, 0.353553, 0, 0.707107, "
    "0.707107, -0.5, -0.612372, 0.612372, 0, 18, 0)\n"
    "light_energy = 1.4"
)
new_light = (
    "transform = Transform3D(-0.754709, -0.438989, 0.487547, 0, 0.743145, "
    "0.669131, -0.656059, 0.504999, -0.560858, 0, 18, 0)\n"
    "light_color = Color(1, 0.9777408, 0.8455882, 1)\n"
    "light_energy = 1.3"
)
assert old_light in s, "light anchor missing"
s = s.replace(old_light, new_light)

# --- 4. editable env instance + per-node overrides -------------------------
enviros = [f"Level04_Pt{i}_Enviro" for i in range(1, 7)]
roads = [f"Level04_Pt{i}_Road" for i in range(1, 5)]
overrides = "\n"
for n in enviros:
    overrides += (
        f'[node name="{n}" parent="Environment"]\n'
        "surface_material_override/0 = SubResource(\"MatEnv1\")\n\n"
    )
for n in roads:
    overrides += (
        f'[node name="{n}" parent="Environment"]\n'
        "surface_material_override/0 = SubResource(\"MatRoad1\")\n\n"
    )
overrides += '[editable path="Environment"]\n'

assert "[editable path=" not in s, "editable already present"
s = s.rstrip("\n") + "\n" + overrides

open(P, "w").write(s)
print("patched Level1.tscn:")
print(" - env ambient -> color (0.28,0.28,0.28) linear")
print(" - light -> Unity quaternion mapping, warm 1.3")
print(" -", len(enviros), "enviro overrides +", len(roads), "road overrides; editable instance on")
