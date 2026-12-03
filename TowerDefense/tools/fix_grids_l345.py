#!/usr/bin/env python3
# -------------------------------------------------------
# K11 修复：按 Unity 场景权威数据重摆 L3/L4/L5 的 PlacementGrid。
#
# Unity 语义（TowerPlacementGrid.cs）：
# - Grid 原点 = 第一格(0,0)中心，格子向 +x/+z 铺 dims*gridSize 米；
# - 运行时逐格 Instantiate PlacementTile（+0.01y）作为视觉；
# - SingleTowerPlacementArea = 单格摆件（SinglePlacementTile 六边形贴图）。
# 换算到 Godot：
# - 世界中心 U_c = U_pos + ((dims.x-1)/2, 0, (dims.y-1)/2)（rotY 全 0，已 dump 确认）
# - 映射 G(x,y,z) = (-U.z, y, -U.x)（PARITY §2.2 公式，y 直接用）
# - Godot Area 原点 = 网格中心；CellSize=2 面积等效（GW = round(dims/2)），
#   奇数 dims 误差 ≤1m（诚实记录）。
# -------------------------------------------------------
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent

# (name, gx, gy, gz, gw, gh) — Grid 区（PlacementTile.png 方格底 + 亮绿线框）
# (name, gx, gy, gz, 1, 1, hex) — Single（SinglePlacementTile.png 六边形）
LEVELS = {
    3: [  # Unity: 3 GRID，无 Single
        ("AreaA", -16.44, 4.00, -5.06, 5, 3, None),
        ("AreaB", -20.36, 2.00, -16.98, 4, 7, None),
        ("AreaC", -13.47, 0.04, -2.98, 5, 8, None),
    ],
    4: [
        ("AreaA", 12.05, 2.63, 6.32, 3, 3, None),
        ("AreaB", 18.78, 2.23, 26.12, 2, 5, None),
        ("AreaC", 17.75, 1.88, 3.54, 6, 2, None),
        ("AreaD", 25.72, 1.71, -13.18, 6, 2, None),
        ("AreaE", 9.27, 2.73, -12.48, 2, 2, None),
        ("AreaF", 2.86, 2.65, 9.27, 2, 4, None),
        ("AreaG", 3.38, 0.79, 12.25, 2, 5, None),
        ("AreaH", 23.00, 2.13, -31.47, 5, 2, None),
        ("AreaI", 17.76, 0.13, -16.47, 2, 1, None),
        ("AreaJ", 25.75, 3.72, 9.07, 3, 1, None),
        ("AreaK", 12.26, 2.23, 23.10, 3, 1, None),
        ("AreaS1", -5.92, 3.73, 16.72, 1, 1, "hex"),
        ("AreaS2", 5.51, 1.90, 25.80, 1, 1, "hex"),
        ("AreaS3", 27.50, 2.88, 24.76, 1, 1, "hex"),
        ("AreaS4", 21.99, 1.88, 7.55, 1, 1, "hex"),
        ("AreaS5", 7.44, 1.88, -4.72, 1, 1, "hex"),
        ("AreaS6", 0.93, 2.22, -2.36, 1, 1, "hex"),
        ("AreaS7", -5.06, 2.77, -1.96, 1, 1, "hex"),
        ("AreaS8", -8.64, 1.27, 2.21, 1, 1, "hex"),
        ("AreaS9", 16.76, 1.04, 11.48, 1, 1, "hex"),
    ],
    5: [
        ("AreaA", -19.5, -1.0, 18.5, 6, 10, None),
        ("AreaB", -19.5, -1.0, -17.5, 6, 10, None),
        ("AreaC", -1.5, 0.0, 4.5, 2, 8, None),
        ("AreaD", -19.5, 3.0, 1.0, 4, 3, None),
        ("AreaE", -1.5, 0.0, -4.5, 2, 8, None),
        ("AreaF", -17.5, 0.0, -30.5, 4, 7, None),
        ("AreaG", -17.5, -2.0, 31.5, 4, 7, None),
        ("AreaH", -34.5, 2.0, -4.5, 1, 5, None),
        ("AreaI", -34.5, 2.0, 5.5, 1, 5, None),
        ("AreaS1", -20.00, 4.00, -8.07, 1, 1, "hex"),
        ("AreaS2", -20.00, 4.00, 8.00, 1, 1, "hex"),
    ],
}

HEX_TEX = "res://GameMain/Textures/UI/SinglePlacementTile.png"


def fmt(v):
    s = f"{v:.2f}".rstrip("0").rstrip(".")
    return s if s else "0"


def block(name, gx, gy, gz, gw, gh, kind):
    lines = [
        f'[node name="{name}" type="StaticBody3D" parent="PlacementGrid"]',
        f"transform = Transform3D(1, 0, 0, 0, 1, 0, 0, 0, 1, {fmt(gx)}, {fmt(gy)}, {fmt(gz)})",
        'script = ExtResource("5")',
        f"GridWidth = {gw}",
        f"GridHeight = {gh}",
        "CellSize = 2.0",
    ]
    if kind == "hex":
        lines.append(f'TileTexturePath = "{HEX_TEX}"')
        lines.append("UnshadedTile = true")
    return "\n".join(lines) + "\n"


def patch(level):
    path = ROOT / "GameMain" / "Scenes" / f"Level{level}.tscn"
    text = path.read_text(encoding="utf-8")
    lines = text.splitlines(keepends=True)

    start = next(i for i, l in enumerate(lines)
                 if l.startswith('[node name="PlacementGrid"'))
    end = next(i for i in range(start + 1, len(lines))
               if lines[i].startswith("[node name=") and "parent=\"PlacementGrid\"]" not in lines[i])
    head, tail = lines[:start + 1], lines[end:]

    body = "".join(block(*e) for e in LEVELS[level]) + "\n"
    path.write_text("".join(head) + body + "".join(tail), encoding="utf-8")
    n_grid = sum(1 for e in LEVELS[level] if e[6] is None)
    n_hex = len(LEVELS[level]) - n_grid
    print(f"Level{level}: {path.name} now {n_grid} grid + {n_hex} single areas")


for lv in (3, 4, 5):
    patch(lv)
print("done")
