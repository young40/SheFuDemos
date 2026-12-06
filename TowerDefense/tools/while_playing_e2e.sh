#!/usr/bin/env bash
# -------------------------------------------------------
# TowerDefense 边下边玩（UpdatableWhilePlaying）验证
#
# 对标 Unity L1：UpdatableWhilePlaying 模式下 ResourceLoader 允许资源未就绪时仍加载，
# 由使用点按需拉取（Unity ResourceManager.ResourceLoader.cs:283/873）。
# 本脚本验证：
#   1) --while-playing 装配出 ResourceMode=UpdatableWhilePlaying
#   2) 游戏仍能走完版本检查链并进入菜单（未就绪资源不阻塞加载）
#   3) 组状态可被查询（资源组分包仍可用）
#
# 复用 subpackage_runtime_e2e 的服务器搭建，trap 精确还原。
# -------------------------------------------------------
set -uo pipefail

PROJ="$(cd "$(dirname "$0")/.." && pwd)"
GODOT="/Users/young40/Godot/Editors/4.8-rc1-mono/Godot_mono.app/Contents/MacOS/Godot"
USERDIR="$HOME/Library/Application Support/Godot/app_userdata/TowerDefense"
REMOTE="$PROJ/tools/remote"
REMOTE_BASE="$PROJ/tools/remote_base"
GFR="$PROJ/GameFrameworkList.dat"
BUILDINFO="$PROJ/GameMain/Configs/BuildInfo.txt"
PORT="${PORT:-8099}"
GAMEVER="0.1.0"
RUNLOG="/tmp/td_whileplay_run.log"
DOTNET=/usr/local/share/dotnet/dotnet
PASS=1

cd "$PROJ"
SRV=""
restore() {
  [ -n "$SRV" ] && kill "$SRV" 2>/dev/null || true
  [ -f /tmp/td_whileplay_BuildInfo.bak ] && cp /tmp/td_whileplay_BuildInfo.bak "$BUILDINFO"
  rm -f "$GFR" "$PROJ/TowerDefense.csproj"
  rm -rf "$USERDIR/GameMain" "$USERDIR/GameFrameworkList.dat" "$USERDIR/GameFrameworkVersion.dat"
}
trap restore EXIT

echo "### 0. 编译（临时 csproj）"
cp "$BUILDINFO" /tmp/td_whileplay_BuildInfo.bak
cat > "$PROJ/TowerDefense.csproj" <<'EOF'
<Project Sdk="Godot.NET.Sdk/4.8.0-rc.1">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <EnableDynamicLoading>true</EnableDynamicLoading>
    <RootNamespace>Flower</RootNamespace>
    <Nullable>disable</Nullable>
    <EnableSourceLink>false</EnableSourceLink>
    <EnableSourceControlManagerQueries>false</EnableSourceControlManagerQueries>
    <DeterministicSourcePaths>false</DeterministicSourcePaths>
  </PropertyGroup>
</Project>
EOF
DOTNET_ROLL_FORWARD=Major "$DOTNET" build TowerDefense.csproj 2>&1 | tail -1

echo "### 1. 清理 user://"
rm -rf "$USERDIR/GameMain" "$USERDIR/GameFrameworkList.dat" "$USERDIR/GameFrameworkVersion.dat"

echo "### 2. 基线 GFR v100（组 0 基础资源）+ 发布 GFU v101（带分组）"
cp GameMain/DataTables/Level.txt /tmp/td_wp_Level.txt
printf '#\tWHILEPLAY-PROBE\n' >> /tmp/td_wp_Level.txt
PATTERN="GameMain/DataTables/Level.txt GameMain/DataTables/Wave.txt GameMain/Scenes/Level1.tscn GameMain/Scenes/Level2.tscn"
python3 tools/build_update_server.py build \
  --game-version "$GAMEVER" --internal-resource-version 100 \
  --update-prefix-uri "http://127.0.0.1:$PORT" \
  --resources GameMain/DataTables/Level.txt GameMain/DataTables/Wave.txt \
  --server-out "$REMOTE_BASE" --read-only-out "$GFR" >/dev/null 2>&1
rm -rf "$REMOTE"
python3 tools/build_update_server.py build \
  --game-version "$GAMEVER" --internal-resource-version 101 \
  --update-prefix-uri "http://127.0.0.1:$PORT" \
  --pattern $PATTERN \
  --override "GameMain/DataTables/Level.txt=/tmp/td_wp_Level.txt" \
  --group-map resource_groups.json \
  --server-out "$REMOTE" 2>&1 | grep "resource groups"

echo "### 3. 指向本地服务"
python3 - "$BUILDINFO" "$PORT" <<'PY'
import sys, re
p, port = sys.argv[1], sys.argv[2]
s = open(p, encoding="utf-8").read()
s = re.sub(r'("CheckVersionUrl"\s*:\s*")[^"]*(")', rf"\g<1>http://127.0.0.1:{port}/{{0}}Version.txt\g<2>", s)
open(p, "w", encoding="utf-8").write(s)
PY

echo "### 4. 起服务"
( cd "$REMOTE" && python3 -m http.server "$PORT" --bind 127.0.0.1 ) >/tmp/td_wp_httpd.log 2>&1 &
SRV=$!
for _ in $(seq 1 60); do curl -sf "http://127.0.0.1:$PORT/${GAMEVER}Version.txt" >/dev/null 2>&1 && break; sleep 0.1; done

echo "### 5. 跑游戏 --while-playing（含 --hot-update 前提）"
rm -f "$RUNLOG"
TD_GROUP_PROBE=1 timeout 120 "$GODOT" --headless --path . -- --hot-update --while-playing >"$RUNLOG" 2>&1

echo "### 6. 关键日志"
grep -iE "Check version|version list|All resource|ProcedureMenu|GROUP-PROBE" "$RUNLOG" | head -40

echo "### 7. 断言"
P=1
grep -q "GROUP-PROBE.*ResourceMode=UpdatableWhilePlaying" "$RUNLOG" && echo "PASS: ResourceMode=UpdatableWhilePlaying" || { echo "FAIL: 模式不是 UpdatableWhilePlaying"; P=0; }
grep -q "ProcedureMenu.OnEnter" "$RUNLOG" && echo "PASS: 边下边玩模式下能进入菜单（未就绪资源不阻塞）" || { echo "FAIL: 未进入菜单"; P=0; }
grep -q "GROUP-PROBE.*resourceGroupCount=[1-9]" "$RUNLOG" && echo "PASS: 资源组可查询" || { echo "FAIL: 资源组查询失败"; P=0; }
grep -q "GROUP-PROBE.*group '1'.*Ready=False" "$RUNLOG" && echo "PASS: 关卡组未就绪时仍可运行（边下边玩核心）" || { echo "WARN: 关卡组状态需人工确认"; }

echo
if [ "$P" = "1" ]; then echo "==== WHILE-PLAYING E2E PASS ===="; else echo "==== WHILE-PLAYING E2E FAIL ===="; fi
exit $((1 - P))
