#!/usr/bin/env python3
"""Extract remaining death-prefab details: burst count ranges, color
gradients, material blend keywords. One prefab at a time to avoid
state bleed (both prefabs share identical GO fileIDs)."""
import re
import os
import subprocess

BASE = "/Users/young40/Work/Unity/TowerDefense-GameFramework-Demo/Assets/GameMain/Entity"
RES = "/Users/young40/Work/Unity/TowerDefense-GameFramework-Demo/Assets"


def parse_prefab(prefab):
    s = open(f"{BASE}/{prefab}.prefab").read()
    blocks = s.split("--- !u!")
    gonames = {}
    ps_by_go = {}
    for b in blocks:
        if b.startswith("1 &"):
            go = int(b.split("&")[1].split("\n")[0])
            nm = re.search(r"m_Name: (.*)", b)
            gonames[go] = nm.group(1).strip() if nm else "?"
        if b.startswith("198 &"):
            go = int(re.search(r"m_GameObject: \{fileID: (\d+)\}", b).group(1))
            ps_by_go[go] = b
    return gonames, ps_by_go


def report(prefab, wanted):
    gonames, ps_by_go = parse_prefab(prefab)
    print(f"### {prefab}")
    for go, name in gonames.items():
        if name not in wanted or go not in ps_by_go:
            continue
        b = ps_by_go[go]
        i = b.find("m_Bursts:")
        chunk = b[i:i + 500]
        scal = re.search(r"countCurve:\s*\n\s*serializedVersion: \d+\n\s*minMaxState: (\d)\n\s*scalar: ([0-9.]+)\n\s*minScalar: ([0-9.]+)", chunk)
        print(f"[{name}] burst count state={scal.group(1) if scal else '?'} "
              f"max={scal.group(2) if scal else '?'} min={scal.group(3) if scal else '?'}")
        j = b.find("ColorModule:")
        seg = b[j:j + 3000]
        en = re.search(r"ColorModule:\s*\n\s*serializedVersion: \d\n\s*enabled: (\d)", seg)
        ckeys = re.findall(r"key(\d): \{r: ([0-9.eE+-]+), g: ([0-9.eE+-]+), b: ([0-9.eE+-]+), a: ([0-9.eE+-]+)\}", seg)
        ct = dict(re.findall(r"ctime(\d): (\d+)", seg))
        at = dict(re.findall(r"atime(\d): (\d+)", seg))
        rows = []
        for k, r, g, b2, a in ckeys:
            r, g, b2, a = float(r), float(g), float(b2), float(a)
            if r or g or b2 or a:
                rows.append((round(float(ct.get(k, 0)) / 65535, 2),
                             round(r, 2), round(g, 2), round(b2, 2), round(a, 2)))
        print(f"   colorOL en={en.group(1) if en else '?'} (ctime, rgba): {rows}")
        # shape details
        sh = re.search(r"ShapeModule:\s*\n\s*serializedVersion: \d+\n\s*enabled: (\d)\n\s*type: (\d+)\n\s*radius: ([0-9.]+)\n\s+angle: ([0-9.]+)", b)
        arc = re.search(r"m_Arc: (\d+)", b)
        rnd = re.search(r"m_RandomDirection: (\d)", b)
        print(f"   shape en={sh.group(1) if sh else '?'} type={sh.group(2) if sh else '?'} "
              f"radius={sh.group(3) if sh else '?'} angle={sh.group(4) if sh else '?'} "
              f"arc={int(arc.group(1))/65535 if arc else '?'} randomDir={rnd.group(1) if rnd else '?'}")


def report_mats():
    print("### materials")
    for guid, n in [("b5e0b398", "Flare"), ("f672b73d", "explosion_Flame"),
                    ("53864897", "explosion_Smoke_1"), ("9eeda62a", "explosion_Spark_1"),
                    ("f870bad7", "explosion_Flame_2")]:
        # guid prefixes may be ambiguous; search full guid via meta content
        r = subprocess.run(["grep", "-rl", n, RES + "/Res", "--include=*.mat.meta"],
                           capture_output=True, text=True)
        hits = [h for h in r.stdout.strip().split("\n") if h and n in h]
        if not hits:
            print(f"  mat {n}: not found")
            continue
        ms = open(hits[0].replace(".meta", "")).read()
        sh = re.search(r"m_Shader: \{fileID: (\d+)", ms)
        kw = re.search(r"m_ShaderKeywords: (.*)", ms)
        tex = re.search(r"_MainTex:\s*\n\s+m_Texture: \{fileID: \d+, guid: ([0-9a-f]+)", ms)
        texf = "-"
        if tex and set(tex.group(1)) != {"0"}:
            r2 = subprocess.run(["grep", "-rl", tex.group(1), RES + "/Res", "--include=*.meta"],
                                capture_output=True, text=True)
            hh = [h for h in r2.stdout.strip().split("\n") if h]
            texf = os.path.basename(hh[0]).replace(".meta", "") if hh else "?"
        print(f"  mat {n}: shader={sh.group(1) if sh else '?'} kw=\"{kw.group(1).strip() if kw else ''}\" tex={texf}")


report("SmallDeathExplosionPfx", ["Sparks", "Smoke", "Trail", "Fire"])
report("BigDeathExplosionPfx", ["Sparks", "Smoke"])
report_mats()
