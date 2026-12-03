#!/usr/bin/env python3
"""Extract death explosion prefab particle params (Small/BigDeathExplosionPfx).

Outputs a compact per-system table: duration / lifetime / speed / size /
color / gravity / maxParticles / rate / shape / rotation / material texture.
"""
import re
import subprocess
import os

BASE = "/Users/young40/Work/Unity/TowerDefense-GameFramework-Demo/Assets/GameMain"
TEXBASE = BASE + "/Res/Textures"


def resolve_guid(guid, kind=""):
    if guid is None:
        return None
    r = subprocess.run(
        ["grep", "-rl", guid, BASE + "/Res", "--include=*.meta"],
        capture_output=True, text=True)
    hits = [h for h in r.stdout.strip().split('\n') if h]
    return os.path.basename(hits[0]).replace('.meta', '') if hits else guid[:8]


def minmax(block, field):
    """Return ('const', v) or ('range', lo, hi) or ('curve', max_end*scalar)."""
    m = re.search(field + r":\s*\n\s*serializedVersion: \d\n\s*minMaxState: (\d)\n"
                  r"\s*scalar: ([0-9.eE+-]+)\n\s*minScalar: ([0-9.eE+-]+)", block)
    if not m:
        # some blocks may lack minScalar
        m = re.search(field + r":\s*\n\s*serializedVersion: \d\n\s*minMaxState: (\d)\n"
                      r"\s*scalar: ([0-9.eE+-]+)", block)
        if not m:
            return None
        state, scalar = int(m.group(1)), float(m.group(2))
        return ("const", scalar) if state == 0 else ("scalar-state", scalar)
    state, scalar, minsc = int(m.group(1)), float(m.group(2)), float(m.group(3))
    if state == 0:
        return ("const", scalar)
    if state == 3:  # two constants: [minScalar, scalar]
        return ("range", minsc, scalar)
    # curve modes: approximate by maxCurve end value x scalar
    mc = re.search(field + r":.*?maxCurve:.*?m_Curve:\n(?:.*?\n)*?\s+- time: 1\n\s+value: ([0-9.eE+-]+)", block)
    end = float(mc.group(1)) if mc else 1.0
    return ("curve", scalar * end)


def col_of(block, field):
    m = re.search(field + r":\s*\n\s*serializedVersion: \d\n\s*minMaxState: (\d)", block)
    if not m:
        return None
    state = int(m.group(1))
    if state == 0:
        c = re.search(field + r":.*?maxColor: \{r: ([0-9.eE+-]+), g: ([0-9.eE+-]+), b: ([0-9.eE+-]+), a: ([0-9.eE+-]+)\}", block, re.S)
        if c:
            return ("const", tuple(round(float(v), 3) for v in c.groups()))
    # gradient: report key0..keyN of maxGradientColor
    g = re.search(field + r":.*?maxGradientColor:\s*\n\s*serializedVersion: \d\n\s*key0: \{ctime: [\d.]+, atime: ([\d.]+), r: ([0-9.eE+-]+), g: ([0-9.eE+-]+), b: ([0-9.eE+-]+), a: ([0-9.eE+-]+)\}", block, re.S)
    if g:
        keys = re.findall(r"key\d+: \{ctime: [\d.]+, atime: ([\d.]+), r: ([0-9.eE+-]+), g: ([0-9.eE+-]+), b: ([0-9.eE+-]+), a: ([0-9.eE+-]+)\}", block, re.S)
        return ("gradient", [(round(float(a), 2), round(float(r), 2), round(float(g2), 2), round(float(b), 2), round(float(a2), 2)) for a, r, g2, b, a2 in keys])
    return ("state", state)


for prefab in ["SmallDeathExplosionPfx", "BigDeathExplosionPfx"]:
    print(f"########## {prefab}")
    s = open(f"{BASE}/Entity/{prefab}.prefab").read()
    blocks = s.split('--- !u!')
    gonames, mats = {}, {}
    for b in blocks:
        if b.startswith('1 &'):
            go = int(b.split('&')[1].split('\n')[0])
            nm = re.search(r"m_Name: (.*)", b)
            gonames[go] = nm.group(1).strip() if nm else '?'
        if b.startswith('199 &'):
            go = int(re.search(r"m_GameObject: \{fileID: (\d+)\}", b).group(1))
            m = re.search(r"m_Materials:\n\s*- \{fileID: \d+, guid: ([0-9a-f]+)", b)
            guid = m.group(1) if m else None
            rm = re.search(r"m_RenderMode: (\d+)", b)
            mats[go] = (resolve_guid(guid), rm.group(1) if rm else '?')
    for b in blocks:
        if not b.startswith('198 &'):
            continue
        go = int(re.search(r"m_GameObject: \{fileID: (\d+)\}", b).group(1))
        name = gonames.get(go, '?')
        en = re.search(r"InitialModule:\s*\n\s*serializedVersion: \d\n\s*enabled: (\d)", b)
        enabled = en.group(1) if en else '?'
        dur = re.search(r"lengthInSec: ([0-9.]+)", b)
        life = minmax(b, "startLifetime")
        spd = minmax(b, "startSpeed")
        size = minmax(b, "startSize")
        col = col_of(b, "startColor")
        grav = minmax(b, "gravityModifier")
        maxp = re.search(r"maxNumParticles: (\d+)", b)
        rate = re.search(r"rateOverTime:.*?scalar: ([0-9.eE+-]+)", b, re.S)
        shp = re.search(r"ShapeModule:.*?enabled: (\d).*?type: (\d+)\n\s*radius: ([0-9.]+)", b, re.S)
        scl = re.search(r"ShapeModule:.*?m_Scale: \{(.*?)\}", b, re.S)
        rot = re.search(r"startRotation: \{[^}]*scalar: ([0-9.eE+-]+)", b)
        powo = re.search(r"playOnAwake: (\d)", b)
        print(f"[{name}] enabled={enabled} playOnAwake={powo.group(1) if powo else '?'} dur={dur.group(1) if dur else '?'}")
        print(f"   life={life} spd={spd} size={size}")
        print(f"   color={col}")
        print(f"   grav={grav} maxP={maxp.group(1) if maxp else '?'} rate={rate.group(1) if rate else '?'} "
              f"shape={'en'+shp.group(1)+' type'+shp.group(2)+' r'+shp.group(3) if shp else '?'} scale={scl.group(1) if scl else '?'} rot={rot.group(1) if rot else '0'}")
        print(f"   mat={mats.get(go)}")
