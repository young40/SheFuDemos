#!/usr/bin/env python3
"""Dump the Unity ParticleSystem hierarchy under a named scene/prefab node.

Usage: dump_unity_ps.py <Menu.unity|foo.prefab> [NodeName] [--full]

Without NodeName it prints every ParticleSystem-bearing node in the file.
"""
import re
import sys
import yaml

MINMAX = ("scalar", "minScalar", "minMaxState")
# minMaxState: 0 = constant(scalar), 1 = twoConstants(scalar/minScalar),
#               2 = curve, 3 = twoCurves
STATE = {0: "const", 1: "twoConst", 2: "curve", 3: "twoCurves"}


def curve(v):
    if not isinstance(v, dict):
        return v
    st = v.get("minMaxState")
    label = STATE.get(st, str(st))
    out = [f"{v.get('scalar')}"]
    if st == 1:
        out.append(f"min={v.get('minScalar')}")
    if st in (2, 3):
        for name in ("maxCurve", "minCurve"):
            c = v.get(name) or {}
            keys = c.get("m_Curve") or []
            frag = ",".join(
                f"{k.get('time'):.2f}:{k.get('value')}" for k in keys[:6])
            out.append(f"{name}[{len(keys)}]={{{frag}}}")
    return f"{label}({' '.join(out)})"


def color(v):
    if isinstance(v, dict):
        return (f"({v.get('r'):.3g},{v.get('g'):.3g},{v.get('b'):.3g},"
                f"{v.get('a'):.3g})")
    return v


def gradient(v, indent=""):
    if not isinstance(v, dict):
        return str(v)
    gk = v.get("maxColor") or v.get("key")
    ks = v.get("key") or []
    parts = []
    if gk and "r" in gk and not ks:
        parts.append(f"c={color(gk)}")
    for k in ks:
        parts.append(f"{k.get('time'):.3f}->a{k.get('alpha'):.3f}"
                     f"c({k.get('r'):.2f},{k.get('g'):.2f},{k.get('b'):.2f})")
    return "grad[" + " ".join(parts) + "]"


def load(path):
    text = open(path, encoding="utf-8").read()
    docs = []
    for part in re.split(r"^--- ", text, flags=re.M):
        if not part.strip():
            continue
        lines = part.splitlines()
        m = re.match(r"!u!(\d+) &(\d+)", lines[0])
        if not m:
            continue
        try:
            data = yaml.safe_load("\n".join(lines[1:]))
        except Exception as exc:  # noqa: BLE001
            print(f"  ! parse fail {m.group(1)}&{m.group(2)}: {exc}")
            continue
        if isinstance(data, dict):
            # Unity wraps each object under a single class-named key
            if len(data) == 1:
                inner = next(iter(data.values()))
                if isinstance(inner, dict):
                    data = inner
            docs.append((m.group(1), int(m.group(2)), data))
    return docs


def build(docs):
    go_name, go_of_comp = {}, {}
    tr_of_go, go_of_tr, kids_of, comps = {}, {}, {}, {}
    for cid, fid, d in docs:
        comps[fid] = (cid, d)
        if cid == "1":
            go_name[fid] = d.get("m_Name", "")
            for c in d.get("m_Component") or []:
                ref = c.get("component") if isinstance(c, dict) else None
                if isinstance(ref, dict):
                    go_of_comp[ref["fileID"]] = fid
        elif cid in ("4", "224"):
            g = (d.get("m_GameObject") or {}).get("fileID")
            if g:
                tr_of_go[g] = fid
                go_of_tr[fid] = g
            for k in d.get("m_Children") or []:
                ref = k.get("fileID") if isinstance(k, dict) else None
                if ref is not None:
                    kids_of.setdefault(fid, []).append(ref)
    return go_name, go_of_comp, tr_of_go, go_of_tr, kids_of, comps


def ps_summary(ps, renderer):
    ini = ps.get("InitialModule") or {}
    shp = ps.get("ShapeModule") or {}
    emi = ps.get("EmissionModule") or {}
    L = []
    L.append(f"loop={ps.get('looping')} awake={ps.get('playOnAwake')} "
             f"len={ps.get('lengthInSec')} delay={curve(ps.get('startDelay'))} "
             f"simSpace={ini.get('m_UseLocalSpace')} scaling={ps.get('scalingMode')} "
             f"cull={ps.get('cullingMode')}")
    L.append(f"life={curve(ini.get('startLifetime'))} spd={curve(ini.get('startSpeed'))} "
             f"maxP={ini.get('maxNumParticles')} grav={curve(ini.get('gravityModifier'))}")
    if ini.get("startSize3D"):
        L.append(f"size3D X={curve(ini.get('startSizeX'))} Y={curve(ini.get('startSizeY'))} "
                 f"Z={curve(ini.get('startSizeZ'))}")
    else:
        L.append(f"size={curve(ini.get('startSize'))}")
    if ini.get("startColor") or ini.get("minColor"):
        L.append(f"colMin={color(ini.get('minColor'))} colMax={color(ini.get('maxColor'))}")
    if ini.get("startRotation3D"):
        L.append(f"rot3D Z={curve(ini.get('startRotationZ'))}")
    if shp.get("enabled"):
        L.append(f"SHAPE type={shp.get('type')} r={shp.get('radius')} "
                 f"rThick={shp.get('radiusThickness')} arc={shp.get('arc')} "
                 f"angle={shp.get('angle')} scale={shp.get('shapeScale')} "
                 f"pos={shp.get('shapePosition')} rot={shp.get('shapeRotation')} "
                 f"rndPos={shp.get('randomPositionAmount')} "
                 f"dirType={shp.get('direction')} align={shp.get('alignToDirection')}")
    if emi.get("enabled"):
        L.append(f"EMIT rateT={curve(emi.get('rateOverTime'))} "
                 f"rateD={curve(emi.get('rateOverDistance'))} bursts={emi.get('m_BurstCount')}")
        for b in emi.get("m_Bursts") or []:
            L.append(f"  burst t={b.get('time')} count={curve(b.get('countCurve'))} "
                     f"cycle={b.get('cycleCount')} prob={b.get('probability')}")
    mods = [("SizeBySpeedModule", "SIZEbySpd"), ("RotationOverLifetimeModule", "ROT"),
            ("VelocityModule", "VEL"), "InheritVelocityModule", ("NoiseModule", "NOISE"),
            ("ForceModule", "FORCE"), ("SubModule", "SUB"), ("TrailModule", "TRAIL"),
            ("ClampVelocityModule", "LIMITVEL"), ("ColliderModule", "COLLIDE"),
            ("LightsModule", "LIGHT")]
    names = {"SizeBySpeedModule": "SIZEbySpd", "RotationOverLifetimeModule": "ROT",
             "VelocityModule": "VEL", "InheritVelocityModule": "INHERITVEL",
             "NoiseModule": "NOISE", "ForceModule": "FORCE", "SubModule": "SUB",
             "TrailModule": "TRAIL", "ClampVelocityModule": "LIMITVEL",
             "ColliderModule": "COLLIDE", "LightsModule": "LIGHT"}
    for key in list(names):
        mv = ps.get(key)
        if isinstance(mv, dict) and mv.get("enabled"):
            extra = ""
            if key == "ColorOverLifetimeModule":
                pass
            if key == "SubModule":
                links = [f"{m.get('subEmitterIndex')}->{m.get('emitterText')}"
                         for m in (mv.get("subEmitters") or [])
                         if isinstance(m, dict) and m.get("emitterText")]
                extra = f" ratios={mv.get('birthSubEmitterRatio')}/" \
                        f"{mv.get('deathSubEmitterRatio')} links={links}"
            if key == "NoiseModule":
                extra = (f" strength={curve(mv.get('strength'))} freq={mv.get('frequency')}"
                         f" oct={mv.get('octaveCount')} scroll={curve(mv.get('scrollSpeed'))}")
            if key == "TrailModule":
                extra = (f" mode={mv.get('mode')} liveTime={curve(mv.get('trailLifetime'))}"
                         f" ratio={mv.get('ratio')}")
            L.append(f"ON:{names[key]}{extra}")
    for key in ("ColorModule", "ColorBySpeedModule"):
        mv = ps.get(key)
        if isinstance(mv, dict) and mv.get("enabled"):
            g = mv.get("gradient") or {}
            L.append(f"{key}: {gradient(g)}")
    uv = ps.get("UVModule")
    if isinstance(uv, dict) and uv.get("enabled"):
        L.append(f"UV anim: mode={uv.get('animationType')} rowMode={uv.get('rowMode')} "
                 f"grid={uv.get('grid') or uv.get('rowsCount')}x{uv.get('columnsCount')} "
                 f"fps={uv.get('fps')} cycles={uv.get('cyclesCount')} "
                 f"row={uv.get('rows')} flip={uv.get('flipU')}")
    size = ps.get("SizeModule")
    if isinstance(size, dict) and size.get("enabled"):
        if size.get("separateAxes"):
            L.append(f"SIZE overLife X={curve(size.get('x'))} Y={curve(size.get('y'))} "
                     f"Z={curve(size.get('z'))}")
        else:
            L.append(f"SIZE overLife {curve(size.get('size'))}")
    rot = ps.get("RotationModule")
    if isinstance(rot, dict) and rot.get("enabled"):
        L.append(f"ROT overLife {curve(rot.get('orbit'))} spin={curve(rot.get('radial'))}")
    if renderer:
        r = renderer.get("RendererModule") or {}
        mats = [m.get("guid") for m in (r.get("material") or [])] if isinstance(
            r.get("material"), list) else [
            (r.get("material") or {}).get("value", {}).get("guid")
            if isinstance((r.get("material") or {}).get("value"), dict) else None]
        L.append(f"REND mode={r.get('renderMode')} sort={r.get('sortMode')} "
                 f"norm={r.get('normalDirection')} lenScale={r.get('lengthScale')} "
                 f"velScale={r.get('velocityScale')} vtx={r.get('minParticleSize')} "
                 f"pivot={r.get('pivot')} mats={mats} trailMats="
                 f"{[m.get('guid') for m in (r.get('trailMaterials') or []) if isinstance(m, dict)]}")
    return L


def main():
    args = [a for a in sys.argv[1:]]
    full = "--full" in args
    args = [a for a in args if not a.startswith("--")]
    path = args[0]
    node = args[1] if len(args) > 1 else None
    docs = load(path)
    go_name, go_of_comp, tr_of_go, go_of_tr, kids_of, comps = build(docs)

    def of(go):
        return [(comps[cid][0], comps[cid][1])
                for cid, g in go_of_comp.items() if g == go]

    def find(go, cid):
        for c, d in of(go):
            if c == cid:
                return d
        return None

    def tr(go):
        for c, d in of(go):
            if c in ("4", "224"):
                return comps[d.get("m_GameObject", {}).get("fileID")] if False else None
        return None

    # simpler: transform fileID per GameObject
    print(f"# {path}")
    roots = []
    if node:
        roots = [fid for fid, n in go_name.items() if n == node]
        if not roots:
            print(f"node '{node}' not found")
            return
    else:
        roots = sorted(fid for fid in go_name
                       if any(c == "198" for c, _ in of(fid)))

    def walk(go, depth):
        t = tr_of_go.get(go)
        trd = find(go, "4") or find(go, "224") or {}
        ps = find(go, "198")
        rd = find(go, "199")
        tag = ""
        if trd:
            tag = (f" pos={trd.get('m_LocalPosition')} rot={trd.get('m_LocalRotation')} "
                   f"scale={trd.get('m_LocalScale')}")
        print(f"{'  ' * depth}- {go_name[go]}{tag}")
        if ps:
            for line in ps_summary(ps, rd):
                print(f"{'  ' * depth}    {line}")
            if not full:
                pass
        for k in kids_of.get(t, []):
            g = go_of_tr.get(k)
            if g:
                walk(g, depth + 1)

    for r in roots:
        walk(r, 0)


if __name__ == "__main__":
    main()
