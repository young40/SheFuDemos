#!/usr/bin/env bash
# -------------------------------------------------------
# TowerDefense 资源组分包下载 —— 运行期对标 Unity 行为（hotupdate-subpackage 分支）
#
# 对标 Unity 原版 ItemLevelSelectionButton 行为：
#   1) Updatable 模式下 L1 从版本清单解析出资源组
#   2) 启动期只更新组 0（基础包），关卡组未 ready
#   3) “点击关卡卡片” -> UpdateResources(group) 触发按需下载
#   4) 下载完成 -> 组 Ready=true（可进关）
#
# 做法：TD_GROUP_PROBE=1 时 ProcedureMenu 末尾运行 GroupDownloadProbe，
# headless 下用日志断言上述行为。BuildInfo/基线/读写区产物由 trap 精确还原。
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
MARKER="SUBPKG-PROBE-$(date +%s)"
RUNLOG="/tmp/td_subpkg_run.log"
HTTPD_LOG="/tmp/td_subpkg_httpd.log"
DOTNET=/usr/local/share/dotnet/dotnet
PASS=1

cd "$PROJ"

SRV=""
restore() {
  [ -n "$SRV" ] && kill "$SRV" 2>/dev/null || true
  [ -f /tmp/td_subpkg_BuildInfo.bak ] && cp /tmp/td_subpkg_BuildInfo.bak "$BUILDINFO"
  rm -f "$GFR"
  rm -f "$PROJ/TowerDefense.csproj"
  rm -rf "$USERDIR/GameMain" "$USERDIR/GameFrameworkList.dat" "$USERDIR/GameFrameworkVersion.dat"
}
trap restore EXIT

echo "### 0. 备份 + 编译（临时 csproj，不入库）"
cp "$BUILDINFO" /tmp/td_subpkg_BuildInfo.bak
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
DOTNET_ROLL_FORWARD=Major "$DOTNET" build TowerDefense.csproj 2>&1 | tail -2

echo "### 1. 清理 user:// 热更产物"
rm -rf "$USERDIR/GameMain" "$USERDIR/GameFrameworkList.dat" "$USERDIR/GameFrameworkVersion.dat"

echo "### 2. 生成待发布 Level.txt（追加探针行制造资源差异）"
cp GameMain/DataTables/Level.txt /tmp/td_subpkg_Level_pending.txt
printf '#\t%s\n' "$MARKER" >> /tmp/td_subpkg_Level_pending.txt

PATTERN="GameMain/DataTables/Level.txt GameMain/DataTables/Wave.txt GameMain/Scenes/Level1.tscn GameMain/Scenes/Level2.tscn"

echo "### 3. 基线只读清单 GFR v100（组 0 基础资源 Level.txt + Wave.txt）"
# 对标 Unity：关卡资源 Packed=False 不进随包基线；这里让关卡场景只存在于远端 GFU，
# 于是组 1/2 因缺 Level1/2.tscn 初始未就绪，点击卡片才下载。
python3 tools/build_update_server.py build \
  --game-version "$GAMEVER" --internal-resource-version 100 \
  --update-prefix-uri "http://127.0.0.1:$PORT" \
  --resources GameMain/DataTables/Level.txt GameMain/DataTables/Wave.txt \
  --server-out "$REMOTE_BASE" --read-only-out "$GFR" >/dev/null 2>&1

echo "### 4. 发布清单 GFU v101（带 --group-map，关卡资源分到组 1/2）"
rm -rf "$REMOTE"
python3 tools/build_update_server.py build \
  --game-version "$GAMEVER" --internal-resource-version 101 \
  --update-prefix-uri "http://127.0.0.1:$PORT" \
  --pattern $PATTERN \
  --override "GameMain/DataTables/Level.txt=/tmp/td_subpkg_Level_pending.txt" \
  --group-map resource_groups.json \
  --server-out "$REMOTE" 2>&1 | grep -E "resource groups|version list"

echo "### 5. 临时把 CheckVersionUrl 指向本地"
python3 - "$BUILDINFO" "$PORT" <<'PY'
import sys, re
p, port = sys.argv[1], sys.argv[2]
s = open(p, encoding="utf-8").read()
s = re.sub(r'("CheckVersionUrl"\s*:\s*")[^"]*(")',
           rf"\g<1>http://127.0.0.1:{port}/{{0}}Version.txt\g<2>", s)
open(p, "w", encoding="utf-8").write(s)
PY

echo "### 6. 起本地 HTTP 服务"
rm -f "$HTTPD_LOG"
( cd "$REMOTE" && python3 -m http.server "$PORT" --bind 127.0.0.1 ) >"$HTTPD_LOG" 2>&1 &
SRV=$!
for _ in $(seq 1 60); do curl -sf "http://127.0.0.1:$PORT/${GAMEVER}Version.txt" >/dev/null 2>&1 && break; sleep 0.1; done

echo "### 7. 运行游戏 --hot-update + TD_GROUP_PROBE=1"
rm -f "$RUNLOG"
TD_GROUP_PROBE=1 timeout 120 "$GODOT" --headless --path . -- --hot-update >"$RUNLOG" 2>&1

echo "### 8. 关键日志（热更链 + 组探针）"
grep -iE "Check version|version list|Check resources|Resource '.*' updated|All resource updates|ProcedureMenu|GROUP-PROBE" "$RUNLOG" | head -60

echo "### 9. 断言对标行为"
P=1
grep -q "Updatable resource mode detected\|updatable" "$RUNLOG" || grep -q "Check version" "$RUNLOG" || { echo "FAIL: 未进入 Updatable 热更链"; P=0; }
grep -q "GROUP-PROBE.*resourceGroupCount=[1-9]" "$RUNLOG" && echo "PASS: L1 解析出资源组" || { echo "FAIL: 未解析出资源组"; P=0; }
grep -q "GROUP-PROBE.*Ready=False" "$RUNLOG" && echo "PASS: 存在未就绪关卡组（对标 Unity 下载态）" || { echo "FAIL: 未发现未就绪组"; P=0; }
grep -q "GROUP-PROBE.*clicking level card -> UpdateResources" "$RUNLOG" && echo "PASS: 触发按需下载（对标点击卡片）" || { echo "FAIL: 未触发组下载"; P=0; }
grep -q "GROUP-PROBE.*download complete.*result=True.*Ready=True" "$RUNLOG" && echo "PASS: 组下载完成且 Ready（对标可进关）" || { echo "FAIL: 组下载未完成/未 Ready"; P=0; }
# 覆盖文件落地（热更链完整）
OVR="$USERDIR/GameMain/DataTables/Level.txt"
grep -q "$MARKER" "$OVR" 2>/dev/null && echo "PASS: 热更覆盖文件落地" || { echo "WARN: 未找到覆盖文件（组探针仍可独立验证）"; }

echo
if [ "$P" = "1" ]; then echo "==== RUNTIME SUBPACKAGE E2E PASS（对标 Unity 行为通过）===="; else echo "==== RUNTIME SUBPACKAGE E2E FAIL ===="; fi
exit $((1 - P))
