#!/usr/bin/env bash
# -------------------------------------------------------
# TowerDefense 资源组分包下载 —— 离线清单验证（hotupdate-subpackage 分支）
#
# 验证范围（无需 Godot 运行时/图形界面）：
#   1. build_update_server.py selftest（GFU/GFR + group round-trip 字节自洽）
#   2. 用 --group-map 产出带 resourceGroups 的 GFU，复刻 L1 读端逐字段断言组名/索引正确
#   3. 断言关卡卡片脚本已接入 GetResourceGroup / UpdateResources(groupName)
#   4. 断言 addons 面板已读取 resource_groups.json
#
# 不改动 res:// 源文件；产物落在 /tmp。完整运行期热更仍由 hot_update_e2e.sh 负责。
# -------------------------------------------------------
set -uo pipefail

PROJ="$(cd "$(dirname "$0")/.." && pwd)"
cd "$PROJ"

PASS=1
fail() { echo "FAIL: $1"; PASS=0; }
ok()   { echo "PASS: $1"; }

echo "### 1. selftest（含 group round-trip）"
if python3 tools/build_update_server.py selftest 2>&1 | grep -q "group round-trip ok"; then
  ok "selftest group round-trip"
else
  fail "selftest 未通过 group round-trip"
fi

echo "### 2. 生成带资源组的 GFU 并复刻 L1 读端断言"
OUT=/tmp/td-subpackage-verify
rm -rf "$OUT" && mkdir -p "$OUT"
python3 tools/build_update_server.py build \
  --base-dir . \
  --resources GameMain/DataTables/Level.txt GameMain/DataTables/Wave.txt \
             GameMain/Scenes/Level1.tscn GameMain/Scenes/Level2.tscn \
  --group-map resource_groups.json \
  --game-version 0.1.0 --internal-resource-version 101 \
  --update-prefix-uri "http://127.0.0.1:8099" \
  --server-out "$OUT" >/tmp/td-subpackage-build.log 2>&1
if [ $? -ne 0 ]; then
  cat /tmp/td-subpackage-build.log
  fail "带 --group-map 的 build 失败"
else
  ok "build 完成: $(grep 'resource groups' /tmp/td-subpackage-build.log)"
fi

python3 - "$OUT" <<'PY'
import glob, gzip, sys
sys.path.insert(0, 'tools')
import build_update_server as b
out = sys.argv[1]
f = glob.glob(out + '/GameFrameworkVersion.*.dat')
if not f:
    print('FAIL: 未找到 GFU'); sys.exit(1)
raw = gzip.decompress(open(f[0], 'rb').read())
o = 4
_, o = b.read_str(raw, o)      # applicable version
internal, o = b.read_i32(raw, o)
_, o = b.read_i32(raw, o)      # assetCount
rc, o = b.read_i32(raw, o)
for _ in range(rc):
    _, o = b.read_str(raw, o)
    _, o = b.read_nullable_str(raw, o)
    _, o = b.read_nullable_str(raw, o)
    _, o = b.read_u8(raw, o)
    for _ in range(4): _, o = b.read_i32(raw, o)
    _, o = b.read_int_array(raw, o)
fsc, o = b.read_i32(raw, o)
gc, o = b.read_i32(raw, o)
groups = {}
for _ in range(gc):
    g, o = b.read_str(raw, o)
    idx, o = b.read_int_array(raw, o)
    groups[g] = idx
print('  L1 read: resourceGroupCount=%d groups=%s' % (gc, groups))
if gc >= 2 and '1' in groups and '2' in groups:
    print('PASS: L1 读端解析出资源组 1/2')
else:
    print('FAIL: L1 读端未解析出预期资源组'); sys.exit(1)
if o != len(raw):
    print('FAIL: GFU 尾部残留字节'); sys.exit(1)
PY
[ $? -ne 0 ] && fail "L1 读端断言失败"

echo "### 3. 静态断言：关卡卡片接入分包 API"
CARD=GameMain/Scripts/Item/ItemLevelSelectionButton.cs
grep -q "GetResourceGroup" "$CARD" && grep -q "UpdateResources(groupName" "$CARD" && ok "关卡卡片接入 GetResourceGroup/UpdateResources(group)" || fail "关卡卡片未接入分包 API"

echo "### 4. 静态断言：addons 面板读取分组配置"
PANEL=addons/shefu_tools/ResourceManifestPanel.cs
grep -q "resource_groups.json" "$PANEL" && ok "addons 面板读取 resource_groups.json" || fail "addons 面板未读取分组配置"

echo
if [ "$PASS" = "1" ]; then echo "==== SUBPACKAGE E2E PASS ===="; else echo "==== SUBPACKAGE E2E FAIL ===="; fi
exit $((1 - PASS))
