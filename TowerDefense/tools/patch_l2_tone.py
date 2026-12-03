#!/usr/bin/env python3
"""Patch Level2.tscn for lighting/env parity (mirror of patch_l1_tone.py):
1. Env material overrides with Unity Level02_Environment/Road.mat values
   (env _SpecColor is black -> plain diffuse, no spec treatment)
2. DirectionalLight from Unity Level2.unity quaternion (M*R*M^-1):
   cool blue (0.817, 0.906, 0.993), energy 1.45, grazing 15.7 deg
3. WorldEnvironment: color ambient scaled from Unity 0.8 skybox intensity,
   tonemap linear
"""
import re

P = "GameMain/Scenes/Level2.tscn"
s = open(P).read()

# --- 1. Env1 ---------------------------------------------------------------
old_env = """ambient_light_source = 3
ambient_light_color = Color(0.72, 0.78, 0.86, 1)
ambient_light_energy = 1.15
tonemap_mode = 2"""
new_env = """ambient_light_source = 2
ambient_light_color = Color(0.12, 0.125, 0.135, 1)
tonemap_mode = 0"""
assert old_env in s, "Env1 anchor missing"
s = s.replace(old_env, new_env)

# --- 2. materials ----------------------------------------------------------
mat_block = (
    '[sub_resource type="StandardMaterial3D" id="MatEnv2"]\n'
    "albedo_color = Color(0.44317612, 0.49699998, 0.436366, 1)\n"
    "\n"
    '[sub_resource type="StandardMaterial3D" id="MatRoad2"]\n'
    "albedo_color = Color(0.26180634, 0.303, 0.256641, 1)\n"
    "\n"
)
anchor = '[sub_resource type="Environment" id="Env1"]'
assert anchor in s
s = s.replace(anchor, mat_block + anchor, 1)

m = re.search(r"load_steps=(\d+)", s)
s = s.replace(f"load_steps={m.group(1)}", f"load_steps={int(m.group(1)) + 2}", 1)

# --- 3. light --------------------------------------------------------------
old_light = (
    "transform = Transform3D(0.866025, -0.353553, 0.353553, 0, 0.707107, "
    "0.707107, -0.5, -0.612372, 0.612372, 0, 18, 0)\n"
    "light_energy = 1.4"
)
new_light = (
    "transform = Transform3D(0.917361, -0.107873, 0.383161, 0, 0.962579, "
    "0.271, -0.398057, -0.248605, 0.883032, 0, 18, 0)\n"
    "light_color = Color(0.81747407, 0.90566456, 0.99264705, 1)\n"
    "light_energy = 1.45"
)
assert old_light in s, "light anchor missing"
s = s.replace(old_light, new_light)

# --- 4. editable instance + overrides --------------------------------------
enviros = [f"Level02_Enviro_Part{i:02d}" for i in range(1, 5)]
roads = [f"Level02_Road_part{i:02d}" for i in range(1, 5)]
overrides = "\n"
for n in enviros:
    overrides += (
        f'[node name="{n}" parent="Environment"]\n'
        "surface_material_override/0 = SubResource(\"MatEnv2\")\n\n"
    )
for n in roads:
    overrides += (
        f'[node name="{n}" parent="Environment"]\n'
        "surface_material_override/0 = SubResource(\"MatRoad2\")\n\n"
    )
overrides += '[editable path="Environment"]\n'

assert "[editable path=" not in s, "editable already present"
s = s.rstrip("\n") + "\n" + overrides

open(P, "w").write(s)
print("patched Level2.tscn: materials, light (grazing 15.7deg cool), ambient, editable overrides")
