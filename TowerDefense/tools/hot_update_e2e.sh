#!/usr/bin/env bash
# -------------------------------------------------------
# TowerDefense 热更端到端验证（Shefu Updatable 模式 / ADR-0009 方案 A）。
#
# 不改 res:// 源文件：基线 GFR 由真实文件生成，发布 GFU 仅把 Level.txt 内容
# 替换为 /tmp 下的“待发布”副本（追加一行 # 注释，等价现有注释行、解析器忽略）。
# BuildInfo.txt 临时指向本地 HTTP 服务器，脚本用 trap 精确还原。
# -------------------------------------------------------
set -uo pipefail

PROJ="/Users/young40/Work/Godot/TowerDefense"
GODOT="/Users/young40/Godot/Editors/4.7.2-stable-mono/Godot_mono.app/Contents/MacOS/Godot"
USERDIR="$HOME/Library/Application Support/Godot/app_userdata/TowerDefense"
REMOTE="$PROJ/tools/remote"
REMOTE_BASE="$PROJ/tools/remote_base"
GFR="$PROJ/GameFrameworkList.dat"
BUILDINFO="$PROJ/GameMain/Configs/BuildInfo.txt"
PORT="${PORT:-8099}"
GAMEVER="0.1.0"
MARKER="HOTUPDATE-PROBE-$(date +%s)"
RUNLOG="/tmp/td_run.log"
HTTPD_LOG="/tmp/td_httpd.log"

cd "$PROJ"

SRV=""
restore() {
  [ -n "$SRV" ] && kill "$SRV" 2>/dev/null || true
  [ -f /tmp/BuildInfo.bak ] && cp /tmp/BuildInfo.bak "$BUILDINFO"
  rm -f "$GFR"
  rm -rf "$USERDIR/GameMain" "$USERDIR/GameFrameworkList.dat" "$USERDIR/GameFrameworkVersion.dat"
}
trap restore EXIT

echo "### 0. 备份 BuildInfo + 预热构建"
cp "$BUILDINFO" /tmp/BuildInfo.bak
DOTNET_ROLL_FORWARD=Major dotnet build TowerDefense.csproj 2>&1 | tail -1

echo "### 1. 清理 user:// 热更产物"
rm -rf "$USERDIR/GameMain" "$USERDIR/GameFrameworkList.dat" "$USERDIR/GameFrameworkVersion.dat"

echo "### 2. 生成待发布 Level.txt（追加 # 注释探针行 $MARKER）"
cp GameMain/DataTables/Level.txt /tmp/Level_pending.txt
printf '#\t%s\n' "$MARKER" >> /tmp/Level_pending.txt

echo "### 3. 基线只读清单 GFR v100（真实文件）"
python3 tools/build_update_server.py build \
  --game-version "$GAMEVER" --internal-resource-version 100 \
  --update-prefix-uri "http://127.0.0.1:$PORT" \
  --pattern 'GameMain/DataTables/*.txt' \
  --server-out "$REMOTE_BASE" --read-only-out "$GFR"

echo "### 4. 发布清单 GFU v101（仅 Level.txt 内容变更，res:// 不动）"
rm -rf "$REMOTE"
python3 tools/build_update_server.py build \
  --game-version "$GAMEVER" --internal-resource-version 101 \
  --update-prefix-uri "http://127.0.0.1:$PORT" \
  --pattern 'GameMain/DataTables/*.txt' \
  --override "GameMain/DataTables/Level.txt=/tmp/Level_pending.txt" \
  --server-out "$REMOTE"

echo "### 5. 临时把 CheckVersionUrl 指向本地"
python3 - "$BUILDINFO" "$PORT" <<'PY'
import sys, re
p, port = sys.argv[1], sys.argv[2]
s = open(p, encoding="utf-8").read()
s = re.sub(r'("CheckVersionUrl"\s*:\s*")[^"]*(")',
           rf"\g<1>http://127.0.0.1:{port}/{{0}}Version.txt\g<2>", s)
open(p, "w", encoding="utf-8").write(s)
print(open(p, encoding="utf-8").read())
PY

echo "### 6. 启动本地 HTTP 服务器 (tools/remote)"
rm -f "$HTTPD_LOG"
( cd "$REMOTE" && python3 -m http.server "$PORT" --bind 127.0.0.1 ) >"$HTTPD_LOG" 2>&1 &
SRV=$!
for _ in $(seq 1 60); do curl -sf "http://127.0.0.1:$PORT/${GAMEVER}Version.txt" >/dev/null 2>&1 && break; sleep 0.1; done
echo "--- served Version.txt ---"; curl -sf "http://127.0.0.1:$PORT/${GAMEVER}Version.txt"; echo "--------------------------"

echo "### 7. 运行游戏 (--hot-update)，等待热更链完成"
rm -f "$RUNLOG"
"$GODOT" --headless --path . -- --hot-update >"$RUNLOG" 2>&1 &
RUN=$!
DONE=0
for _ in $(seq 1 160); do
  if grep -q "ProcedureMenu.OnEnter" "$RUNLOG"; then DONE=1; break; fi
  if grep -qE "Check version failed|Can not update version|update failed after|verification failed|Could not" "$RUNLOG"; then DONE=2; break; fi
  kill -0 "$RUN" 2>/dev/null || { DONE=3; break; }
  sleep 0.3
done
kill "$RUN" 2>/dev/null || true
wait "$RUN" 2>/dev/null || true
echo "--- wait state: $DONE (1=menu,2=error marker,3=exited) ---"

echo "### 8. 关键日志"
grep -iE "ProcedureSplash|Check version|version list|Verifying|verification complete|Check resources complete|Resource '.*' updated|All resource updates are complete|ProcedurePreload done|ProcedureMenu|ERROR|failed" "$RUNLOG" | head -50

echo "### 9. 断言 user:// 覆盖结果"
OVR="$USERDIR/GameMain/DataTables/Level.txt"
PASS=1
if grep -q "$MARKER" "$OVR" 2>/dev/null; then
  echo "PASS: 覆盖文件落地且含探针行 -> $OVR"
else
  echo "FAIL: user:// 未找到含探针的 Level.txt"; ls -la "$(dirname "$OVR")" 2>/dev/null || echo "(目录不存在)"; PASS=0
fi
grep -q "ProcedurePreload done" "$RUNLOG" || { echo "FAIL: 未走到 Preload"; PASS=0; }

echo
if [ "$PASS" = "1" ]; then echo "==== E2E PASS: 逐文本文本热更链路打通 ===="; else echo "==== E2E FAIL ===="; fi
echo "(tools/remote 保留供检查; 退出 trap 会还原 BuildInfo、删 GFR 与 user:// 产物)"
exit $((1 - PASS))
