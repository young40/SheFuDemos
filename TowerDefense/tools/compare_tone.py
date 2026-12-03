#!/usr/bin/env python3
# -------------------------------------------------------
# L1-L5 并排视觉验收：Unity 运行基准 vs Godot 当前状态。
#
# 用法（需 Pillow，经 uv 提供依赖）：
#   uv run --with pillow python3 tools/compare_tone.py tone   # 分位数签名对比
#   uv run --with pillow python3 tools/compare_tone.py side   # 生成并排拼图
#
# 方法（复刻 PARITY §2.28 流程）：
# - 两侧均为 1920x1080；UI 布局已对齐同位置，用同一组横条 mask
#   剔除 HUD/建塔面板等 UI 亮像素大头，只统计场景区域。
# - 指标：灰度直方图 → p5/p25/p50/p75/p95 + mean（分位数签名）。
# - 拼图：左 Unity | 右 Godot，4px 黑色分隔线，docs/shots/compare_levelN_side.png。
# -------------------------------------------------------
import sys
from pathlib import Path

from PIL import Image

SHOTS = Path(__file__).resolve().parent.parent / "docs" / "shots"

# Godot 侧 parity 截图命名（L1 无数字后缀，沿用历史命名）
GODOT_NAME = {
    1: "parity_level_after.png",
    2: "parity_level2_after.png",
    3: "parity_level3_after.png",
    4: "parity_level4_after.png",
    5: "parity_level5_after.png",
}
UNITY_NAME = {n: f"unity_play_level{n}_full.png" for n in range(1, 6)}

# UI 剔除横条（y 起，y 止，场景 x 起，场景 x 止）——保守剔除四角 UI：
# 左上 HP/能量芯片（y<190 全排除）、右上开始/暂停按钮（x>=1180）、
# 左下 +1000 芯片（x<300）、右下建塔面板（x>=1000 且 y>=830）。
SCAN_BANDS = [
    (0, 190, 300, 1180),
    (190, 830, 0, 1920),
    (830, 950, 0, 1000),
    (950, 1080, 300, 1000),
]


def gray(path):
    im = Image.open(path)
    if im.size != (1920, 1080):
        raise SystemExit(f"{path.name}: 非预期尺寸 {im.size}（期望 1920x1080）")
    return im.convert("L")


def scene_histogram(g):
    """合并各场景横条的直方图（UI 横条区域不参与统计）。"""
    hist = [0] * 256
    for y0, y1, x0, x1 in SCAN_BANDS:
        band = g.crop((x0, y0, x1, y1))
        for b, c in enumerate(band.histogram()):
            hist[b] += c
    return hist


def quantiles(hist):
    total = sum(hist)
    mean = sum(b * c for b, c in enumerate(hist)) / total
    out, acc = {"mean": mean}, 0
    targets = {5: "p5", 25: "p25", 50: "p50", 75: "p75", 95: "p95"}
    ti = sorted(targets)
    for b, c in enumerate(hist):
        acc += c
        while ti and acc >= total * ti[0] / 100.0:
            out[targets[ti[0]]] = b
            ti.pop(0)
    return out


def tone():
    print(f"{'lvl':<4}{'side':<7}{'mean':>7}{'p5':>6}{'p25':>6}{'p50':>6}{'p75':>6}{'p95':>6}")
    rows = []
    for n in range(1, 6):
        for side, path in (
            ("Unity", SHOTS / UNITY_NAME[n]),
            ("Godot", SHOTS / GODOT_NAME[n]),
        ):
            q = quantiles(scene_histogram(gray(path)))
            rows.append((n, side, q))
            print(f"L{n:<3}{side:<7}{q['mean']:>7.1f}{q['p5']:>6}{q['p25']:>6}"
                  f"{q['p50']:>6}{q['p75']:>6}{q['p95']:>6}")
    print("\n差值（Godot - Unity）:")
    print(f"{'lvl':<4}{'Δmean':>8}{'Δp50':>7}{'Δp75':>7}")
    for n in range(1, 6):
        u = next(q for lv, s, q in rows if lv == n and s == "Unity")
        g = next(q for lv, s, q in rows if lv == n and s == "Godot")
        print(f"L{n:<3}{g['mean'] - u['mean']:>8.1f}{g['p50'] - u['p50']:>7}"
              f"{g['p75'] - u['p75']:>7}")


def side():
    for n in range(1, 6):
        u = Image.open(SHOTS / UNITY_NAME[n]).convert("RGB")
        g = Image.open(SHOTS / GODOT_NAME[n]).convert("RGB")
        canvas = Image.new("RGB", (1920 * 2 + 4, 1080), (0, 0, 0))
        canvas.paste(u, (0, 0))
        canvas.paste(g, (1920 + 4, 0))
        out = SHOTS / f"compare_level{n}_side.png"
        canvas.save(out)
        print(f"saved {out}")


if __name__ == "__main__":
    cmd = sys.argv[1] if len(sys.argv) > 1 else "tone"
    {"tone": tone, "side": side}[cmd]()
