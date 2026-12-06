#!/usr/bin/env bash
# -------------------------------------------------------
# TowerDefense 一键生成发布资源包（Godot 分包热更）
#
# 产物（默认 build/godot-release/）：
#   GameFrameworkList.dat  — 随包只读基线 GFR（组 0 资源），导出时打进 res://
#   server/                — 部署到 HTTP 服务器的完整发布包（版本清单 + 分组资源）
#   baseline/              — 基线构建的服务端产物（通常不需要部署）
#
# 用法：bash tools/build_release.sh [输出目录] [版本号]
# -------------------------------------------------------
set -euo pipefail

PROJ="$(cd "$(dirname "$0")/.." && pwd)"
cd "$PROJ"

REL="${1:-$PROJ/../build/godot-release}"
GAMEVER="${2:-0.1.0}"
BASE_VER="${3:-100}"
PUB_VER="${4:-101}"
PORT="${RELEASE_PORT:-8099}"
PREFIX="${RELEASE_PREFIX:-http://127.0.0.1:$PORT}"

echo "project : $PROJ"
echo "output  : $REL"
echo "version : $GAMEVER (baseline=$BASE_VER, publish=$PUB_VER)"
echo "prefix  : $PREFIX"

GROUP0=$(python3 -c "import json; d=json.load(open('resource_groups.json')); print(' '.join(k for k,v in d.items() if '0' in v))")
LEVELS=$(python3 -c "import json; d=json.load(open('resource_groups.json')); print(' '.join(k for k,v in d.items() if '0' not in v))")
read -ra GROUP0_ARR <<< "$GROUP0"
read -ra LEVELS_ARR <<< "$LEVELS"

rm -rf "$REL" && mkdir -p "$REL/server" "$REL/baseline"

echo "### 基线 GFR v$BASE_VER（组 0 基础资源）"
python3 tools/build_update_server.py build \
  --game-version "$GAMEVER" --internal-resource-version "$BASE_VER" \
  --update-prefix-uri "$PREFIX" \
  --resources "${GROUP0_ARR[@]}" \
  --server-out "$REL/baseline" --read-only-out "$REL/GameFrameworkList.dat" 2>&1 | grep -E "resources |read-only"

echo "### 发布 GFU v$PUB_VER（全资源 + 分组）"
python3 tools/build_update_server.py build \
  --game-version "$GAMEVER" --internal-resource-version "$PUB_VER" \
  --update-prefix-uri "$PREFIX" \
  --resources "${GROUP0_ARR[@]}" "${LEVELS_ARR[@]}" \
  --group-map resource_groups.json \
  --server-out "$REL/server" 2>&1 | grep -E "resource groups|resources |version list|version.txt"

echo "### 部署提示"
echo "  1) 把 $REL/GameFrameworkList.dat 放进导出包 res://（导出预设 include_filter 已含 *.dat）"
echo "  2) 把 $REL/server/ 整个目录部署到 HTTP 根：$PREFIX"
echo "  3) BuildInfo.CheckVersionUrl = \"$PREFIX/{0}Version.txt\""
echo "  4) 起服务: python3 -m http.server $PORT --directory $REL/server"
echo "  产物: $(find $REL/server -type f | wc -l) 文件, $(du -sh $REL/server | cut -f1)"
