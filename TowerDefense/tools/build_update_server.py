#!/usr/bin/env python3
# -------------------------------------------------------
# TowerDefense (Godot / Shefu). 热更资源构建 + 本地更新服务器工具。
#
# 产出与运行期 L1 BuiltinVersionListSerializer 逐字节兼容的三份文件，
# 因此游戏可直接用 SetUpdatableMode 装配的 ResourceComponent 下载、CRC 校验、
# 解压并落地到 user://（读写区），再由 StorageUtility 的 user:// 覆盖读消费。
#
#   - 只读区基线清单  GFR  "GameFrameworkList.dat"        （随包，raw，未压缩）
#   - 远端版本清单    GFU  "GameFrameworkVersion.{crc}.dat"（gzip，必需压缩）
#   - 逐资源补丁包         "{Name}[.{Variant}].{crc}.dat"   （raw 或 gzip）
#   - 构建信息             "{GameVersion}Version.txt"       （9 行，供 ProcedureCheckVersion 解析）
#
# 字节布局的唯一事实来源是 Shefu/Core/Resource/BuiltinVersionListSerializer.cs 头注释；
# 本脚本只复刻其中规定的原语（System.IO.BinaryWriter：7-bit 变长字符串长度 + UTF-8；
# int32 小端；nullable string = 1 字节标志；CRC32 zlib 有符号 int32；gzip = RFC1952）。
# 正确性由运行期 L1 校验（E2E）最终裁定。
# -------------------------------------------------------

import argparse
import glob
import gzip
import http.server
import os
import socketserver
import struct
import sys
import zlib

MAGIC_GFU = b"GFU"   # 远端可更新清单
MAGIC_GFR = b"GFR"   # 本地只读区基线清单
MAGIC_GFW = b"GFW"   # 本地读写区清单（运行期回写，工具不产出）
VERSION0 = 0x00


# ---------------- BinaryWriter 原语 ----------------

def write_7bit_int(value: int) -> bytes:
    """System.IO.BinaryWriter.Write7BitEncodedInt：每字节 7 位，高位为续接标志，LSB 组在前。"""
    if value < 0:
        raise ValueError("7-bit encoded int must be non-negative")
    out = bytearray()
    while value >= 0x80:
        out.append((value & 0x7F) | 0x80)
        value >>= 7
    out.append(value)
    return bytes(out)


def w_str(s: str) -> bytes:
    """非空字符串：7-bit 长度前缀 + UTF-8 字节（无 BOM）。"""
    data = s.encode("utf-8")
    return write_7bit_int(len(data)) + data


def w_nullable_str(s):
    """nullable string：1 字节标志（1=存在，随后写字符串；0=null）。'' 与 null 不同。"""
    if s is None:
        return b"\x00"
    return b"\x01" + w_str(s)


def w_i32(value: int) -> bytes:
    """int32 小端。value 必须落在有符号 32 位范围内。"""
    return struct.pack("<i", value)


def w_u8(value: int) -> bytes:
    return struct.pack("<B", value)


def w_int_array(arr) -> bytes:
    return w_i32(len(arr)) + b"".join(w_i32(x) for x in arr)


# ---------------- CRC32（zlib）：有符号 int32 + 无符号 8 位十六进制 ----------------

def crc32_signed(data: bytes) -> int:
    z = zlib.crc32(data) & 0xFFFFFFFF
    return z - (1 << 32) if z >= (1 << 31) else z


def crc32_hex8(data: bytes) -> str:
    # 与 C# int 的 :x8 十六进制逐位一致（负数按补集位模式输出）
    return format(zlib.crc32(data) & 0xFFFFFFFF, "08x")


# ---------------- 清单主体 ----------------

def build_gfu_body(applicable_game_version: str, internal_resource_version: int, resources, resource_groups=None) -> bytes:
    """UpdatableVersionList 主体。

    resources: (name, variant, extension, load_type, length, hash, clen, chash, asset_indexes[])
    resource_groups: [(group_name, [resource_index, ...]), ...]；None/空表示全部落默认组（count=0）。
    """
    body = bytearray()
    body += w_str(applicable_game_version)
    body += w_i32(internal_resource_version)

    # assets：本工具产出逐资源直读文本，无资源依赖图，assetCount=0。
    body += w_i32(0)

    # resources
    body += w_i32(len(resources))
    for (name, variant, extension, load_type, length, hash_code, clen, chash, asset_indexes) in resources:
        body += w_str(name)
        body += w_nullable_str(variant)
        body += w_nullable_str(extension)
        body += w_u8(load_type)
        body += w_i32(length)
        body += w_i32(hash_code)
        body += w_i32(clen)
        body += w_i32(chash)
        body += w_int_array(asset_indexes)

    # fileSystems（本工具不使用文件系统打包，count=0）
    body += w_i32(0)  # fileSystemCount

    # resourceGroups：资源组分包下载的核心。每组 name + 资源在 resources 中的索引数组。
    groups = resource_groups or []
    body += w_i32(len(groups))  # resourceGroupCount
    for group_name, resource_indexes in groups:
        body += w_str(group_name)
        body += w_int_array(resource_indexes)
    return bytes(body)


def load_group_map(path: str, rel_index: dict) -> list:
    """读取 --group-map JSON：{"资源相对路径": ["组名", ...]}。

    返回 [(组名, [资源索引, ...]), ...]；资源路径按 '/' 归一化，与 gather_rels 一致。
    未在 rel_index 中出现的路径会被忽略并告警。组名保持首次出现顺序。
    """
    import json
    with open(path, "r", encoding="utf-8") as f:
        raw = json.load(f)
    if not isinstance(raw, dict):
        die("--group-map 顶层必须是 JSON 对象: " + path)

    groups = {}
    order = []
    for rel, names in raw.items():
        key = rel.replace(os.sep, "/")
        if key not in rel_index:
            print("warning: group-map entry not in build set (ignored): " + key)
            continue
        if isinstance(names, str):
            names = [names]
        for gname in names:
            gname = str(gname)
            if gname not in groups:
                groups[gname] = []
                order.append(gname)
            groups[gname].append(rel_index[key])

    result = [(gname, sorted(groups[gname])) for gname in order]
    print("resource groups        : {0}".format(", ".join("{0}({1})".format(g, len(idx)) for g, idx in result) or "none"))
    return result


def build_gfr_body(resources) -> bytes:
    """LocalVersionList（只读区基线）主体。resources: (name, variant, extension, load_type, length, hash)"""
    body = bytearray()
    body += w_i32(len(resources))
    for (name, variant, extension, load_type, length, hash_code) in resources:
        body += w_str(name)
        body += w_nullable_str(variant)
        body += w_nullable_str(extension)
        body += w_u8(load_type)
        body += w_i32(length)
        body += w_i32(hash_code)
    body += w_i32(0)  # fileSystemCount
    return bytes(body)


def framed(magic: bytes, body: bytes) -> bytes:
    return magic + bytes([VERSION0]) + body


# ---------------- 资源收集 ----------------

def load_resource_bytes(base_dir: str, rel_path: str, overrides: dict) -> bytes:
    if rel_path in overrides:
        with open(overrides[rel_path], "rb") as f:
            return f.read()
    with open(os.path.join(base_dir, rel_path), "rb") as f:
        return f.read()


def split_name_ext(rel_path: str):
    posix = rel_path.replace(os.sep, "/")
    dot = posix.rfind(".")
    if dot <= 0:
        return posix, ""  # 无扩展名的文件不应作为可热更资源
    return posix[:dot], posix[dot + 1:]


def gather_rels(explicit, patterns, cwd):
    rels = []
    seen = set()

    def add(rel):
        rel = rel.replace(os.sep, "/")
        if rel not in seen:
            seen.add(rel)
            rels.append(rel)

    for p in explicit or []:
        add(p)
    for pat in patterns or []:
        for match in sorted(glob.glob(os.path.join(cwd, pat), recursive=True)):
            if os.path.isfile(match):
                add(os.path.relpath(match, cwd))
    return rels


# ---------------- 子命令：build ----------------

def cmd_build(args):
    cwd = os.path.abspath(args.base_dir)
    overrides = {}
    for item in args.override or []:
        if "=" not in item:
            die("--override 需要 relpath=srcfile 形式: " + item)
        rel, src = item.split("=", 1)
        overrides[rel.replace(os.sep, "/")] = src

    rels = gather_rels(args.resources, args.pattern, cwd)
    if not rels:
        die("没有匹配到任何资源（--resources/--pattern 为空）")

    os.makedirs(args.server_out, exist_ok=True)

    gfr_rows = []
    gfu_rows = []
    resource_files = []  # (server_relpath, payload_bytes)
    rel_index = {}       # 归一化资源路径 -> gfu_rows 中的索引（供 --group-map 用）

    for idx, rel in enumerate(rels):
        name, ext = split_name_ext(rel)
        if not ext:
            die("资源缺少扩展名，无法构造存储名: " + rel)
        content = load_resource_bytes(cwd, rel, overrides)

        raw_hash = crc32_signed(content)
        raw_len = len(content)
        gfr_rows.append((name, None, ext, args.load_type, raw_len, raw_hash))

        if args.resource_encoding == "gzip":
            payload = gzip.compress(content, 9, mtime=0)
            clen = len(payload)
            chash = crc32_signed(payload)
        else:  # raw：compressed 与 raw 相同，L1 判定为未压缩
            payload = content
            clen = raw_len
            chash = raw_hash

        gfu_rows.append((name, None, ext, args.load_type, raw_len, raw_hash, clen, chash, []))
        rel_index[rel.replace(os.sep, "/")] = len(gfu_rows) - 1
        server_rel = "{0}.{1}.dat".format(name, crc32_hex8(content))
        resource_files.append((server_rel, payload))

    # 资源组分包：从 --group-map 构造 GFU 的 resourceGroups 段
    groups = load_group_map(args.group_map, rel_index) if args.group_map else []

    # 只读区基线清单 GFR
    if args.read_only_out:
        ro_path = args.read_only_out if os.path.isabs(args.read_only_out) else os.path.join(cwd, args.read_only_out)
        os.makedirs(os.path.dirname(ro_path), exist_ok=True)
        with open(ro_path, "wb") as f:
            f.write(framed(MAGIC_GFR, build_gfr_body(gfr_rows)))
        print("read-only list (GFR): {0}".format(ro_path))

    # 远端版本清单 GFU（gzip）
    gfu_uncompressed = framed(MAGIC_GFU, build_gfu_body(args.game_version, args.internal_resource_version, gfu_rows, groups))
    gfu_compressed = gzip.compress(gfu_uncompressed, 9, mtime=0)
    vl_hash_signed = crc32_signed(gfu_uncompressed)      # 用于远端文件名与 Version.txt
    vl_len = len(gfu_uncompressed)
    vl_chash_signed = crc32_signed(gfu_compressed)
    vl_clen = len(gfu_compressed)

    version_list_server_rel = "GameFrameworkVersion.{0}.dat".format(crc32_hex8(gfu_uncompressed))
    write_server_file(args.server_out, version_list_server_rel, gfu_compressed)

    for server_rel, payload in resource_files:
        write_server_file(args.server_out, server_rel, payload)

    # Version.txt（9 行，顺序严格匹配 ProcedureCheckVersion.TryParseVersionInfo）
    lines = [
        args.game_version,                          # 0 LatestGameVersion
        str(args.internal_game_version),            # 1 LatestInternalGameVersion
        "True" if args.force_update_game else "False",  # 2 ForceUpdateGame
        str(args.internal_resource_version),        # 3 LatestInternalResourceVersion
        args.update_prefix_uri,                     # 4 UpdatePrefixUri
        str(vl_len),                                # 5 VersionListLength
        str(vl_hash_signed),                        # 6 VersionListHashCode（有符号）
        str(vl_clen),                               # 7 VersionListCompressedLength
        str(vl_chash_signed),                       # 8 VersionListCompressedHashCode（有符号）
    ]
    version_txt_rel = "{0}Version.txt".format(args.game_version)
    write_server_file(args.server_out, version_txt_rel, ("\n".join(lines) + "\n").encode("utf-8"))

    print("server root          : {0}".format(os.path.abspath(args.server_out)))
    print("resources            : {0}".format(len(gfu_rows)))
    print("resource encoding    : {0}".format(args.resource_encoding))
    print("version list (GFU)   : {0}  (raw={1}B gz={2}B)".format(version_list_server_rel, vl_len, vl_clen))
    print("version.txt          : {0}".format(version_txt_rel))
    print()
    print("接入游戏：")
    print("  BuildInfo.CheckVersionUrl = \"{0}/{1}\"".format(args.update_prefix_uri.rstrip("/"), version_txt_rel))
    print("  UpdatePrefixUri (Version.txt line5) = {0}".format(args.update_prefix_uri))
    print("  运行: godot --path . -- --hot-update")


def write_server_file(server_root, rel_path, data: bytes):
    abs_path = os.path.join(server_root, rel_path)
    os.makedirs(os.path.dirname(abs_path), exist_ok=True)
    with open(abs_path, "wb") as f:
        f.write(data)


# ---------------- 子命令：serve ----------------

class QuietHandler(http.server.SimpleHTTPRequestHandler):
    def log_message(self, fmt, *fmt_args):
        sys.stderr.write("[serve] " + (fmt % fmt_args) + "\n")


def cmd_serve(args):
    directory = os.path.abspath(args.dir)
    if not os.path.isdir(directory):
        die("目录不存在: " + directory)

    handler = lambda *h_args, **h_kwargs: QuietHandler(*h_args, directory=directory, **h_kwargs)  # noqa: E731
    with socketserver.TCPServer(("0.0.0.0", args.port), handler) as httpd:
        print("serving {0} at http://127.0.0.1:{1}  (Ctrl-C 停止)".format(directory, args.port))
        try:
            httpd.serve_forever()
        except KeyboardInterrupt:
            print("\nstopped")


# ---------------- 子命令：selftest（离线校验字节可被解析） ----------------

def cmd_selftest(args):
    # 复刻 C# 读端，验证自家写端字段顺序/编码自洽（E2E 的最终裁定仍由运行期 L1 校验）。
    content = b"hello"
    raw_hash = crc32_signed(content)
    resources = [("GameMain/DataTables/Probe", None, "txt", 0, len(content), raw_hash, len(content), raw_hash, [])]
    gfu = framed(MAGIC_GFU, build_gfu_body("0.1.0", 100, resources))
    assert gfu[:3] == MAGIC_GFU and gfu[3] == VERSION0, "bad GFU framing"

    off = 4
    applicable, off = read_str(gfu, off)
    assert applicable == "0.1.0", applicable
    internal, off = read_i32(gfu, off)
    assert internal == 100, internal
    asset_count, off = read_i32(gfu, off)
    assert asset_count == 0, asset_count
    resource_count, off = read_i32(gfu, off)
    assert resource_count == 1, resource_count
    name, off = read_str(gfu, off)
    assert name == "GameMain/DataTables/Probe", name
    variant, off = read_nullable_str(gfu, off)
    assert variant is None, variant
    extension, off = read_nullable_str(gfu, off)
    assert extension == "txt", extension
    load_type, off = read_u8(gfu, off)
    assert load_type == 0, load_type
    length, off = read_i32(gfu, off)
    hash_code, off = read_i32(gfu, off)
    clen, off = read_i32(gfu, off)
    chash, off = read_i32(gfu, off)
    assert (length, clen) == (5, 5) and hash_code == chash == raw_hash, (length, clen, hash_code, chash)
    asset_indexes, off = read_int_array(gfu, off)
    assert asset_indexes == [], asset_indexes
    fs_count, off = read_i32(gfu, off)
    group_count, off = read_i32(gfu, off)
    assert fs_count == 0 and group_count == 0, (fs_count, group_count)
    assert off == len(gfu), "trailing bytes"

    # 带资源组的 round-trip：两个资源分到 "0"/"1" 组，验证 name + 索引数组写读自洽。
    resources2 = [
        ("Res/A", None, "txt", 0, 2, 1, 2, 1, []),
        ("Res/B", None, "txt", 0, 3, 2, 3, 2, []),
    ]
    groups2 = [("0", [0]), ("1", [1]), ("shared", [0, 1])]
    gfu2 = framed(MAGIC_GFU, build_gfu_body("0.1.0", 7, resources2, groups2))
    o2 = 4
    _, o2 = read_str(gfu2, o2)
    _, o2 = read_i32(gfu2, o2)
    _, o2 = read_i32(gfu2, o2)  # assetCount
    rc2, o2 = read_i32(gfu2, o2)
    assert rc2 == 2, rc2
    for _ in range(rc2):
        _, o2 = read_str(gfu2, o2)
        _, o2 = read_nullable_str(gfu2, o2)
        _, o2 = read_nullable_str(gfu2, o2)
        _, o2 = read_u8(gfu2, o2)
        for _ in range(4):
            _, o2 = read_i32(gfu2, o2)
        _, o2 = read_int_array(gfu2, o2)
    fsc2, o2 = read_i32(gfu2, o2)
    assert fsc2 == 0, fsc2
    gc2, o2 = read_i32(gfu2, o2)
    assert gc2 == 3, gc2
    parsed_groups = []
    for _ in range(gc2):
        gname, o2 = read_str(gfu2, o2)
        gidx, o2 = read_int_array(gfu2, o2)
        parsed_groups.append((gname, gidx))
    assert parsed_groups == groups2, (parsed_groups, groups2)
    assert o2 == len(gfu2), "group round-trip trailing bytes"

    # GFR round-trip
    gfr = framed(MAGIC_GFR, build_gfr_body([("GameMain/DataTables/Probe", None, "txt", 0, 5, raw_hash)]))
    assert gfr[:4] == MAGIC_GFR + bytes([VERSION0])
    rc, o = read_i32(gfr, 4)
    assert rc == 1, rc

    print("selftest ok: GFU/GFR round-trip parse clean (crc32_signed=%d, hex8=%s, group round-trip ok)" % (raw_hash, crc32_hex8(content)))


def read_7bit(buf, offset):
    result = 0
    shift = 0
    while True:
        b = buf[offset]
        offset += 1
        result |= (b & 0x7F) << shift
        if (b & 0x80) == 0:
            break
        shift += 7
    return result, offset


def read_str(buf, offset):
    length, offset = read_7bit(buf, offset)
    return buf[offset:offset + length].decode("utf-8"), offset + length


def read_nullable_str(buf, offset):
    flag = buf[offset]
    offset += 1
    if flag == 0:
        return None, offset
    return read_str(buf, offset)


def read_u8(buf, offset):
    return buf[offset], offset + 1


def read_i32(buf, offset):
    return struct.unpack_from("<i", buf, offset)[0], offset + 4


def read_int_array(buf, offset):
    count, offset = read_i32(buf, offset)
    values = []
    for _ in range(count):
        v, offset = read_i32(buf, offset)
        values.append(v)
    return values, offset


# ---------------- CLI ----------------

def die(msg):
    sys.stderr.write("error: " + msg + "\n")
    sys.exit(1)


def main():
    parser = argparse.ArgumentParser(description="热更资源构建 + 本地更新服务器（Shefu Updatable 模式）")
    sub = parser.add_subparsers(dest="cmd", required=True)

    b = sub.add_parser("build", help="生成 GFR/GFU/逐资源包/Version.txt")
    b.add_argument("--base-dir", default=".", help="资源基准目录（通常为项目根，res:// 映射）")
    b.add_argument("--resources", nargs="*", default=[], help="显式资源相对路径")
    b.add_argument("--pattern", nargs="*", default=[], help="glob 模式（相对 base-dir，支持 **）")
    b.add_argument("--override", nargs="*", default=[], help="以 relpath=srcfile 覆盖某资源内容（不改 res://）")
    b.add_argument("--group-map", default=None, help="JSON 文件：{资源相对路径: [组名,...]}，写入 GFU 的 resourceGroups 段（按关卡分包下载用）")
    b.add_argument("--game-version", default="0.1.0")
    b.add_argument("--internal-game-version", type=int, default=0)
    b.add_argument("--internal-resource-version", type=int, required=True)
    b.add_argument("--update-prefix-uri", required=True, help="Version.txt 第 5 行；下载基址（http:// 或 file://）")
    b.add_argument("--force-update-game", action="store_true")
    b.add_argument("--load-type", type=int, default=0, help="0=LoadFromFile（文本直读足够）")
    b.add_argument("--resource-encoding", choices=["raw", "gzip"], default="gzip")
    b.add_argument("--server-out", required=True, help="远端目录（HTTP 根 / file 前缀目录）")
    b.add_argument("--read-only-out", default=None, help="同时写出随包 GFR 清单到此路径（相对 base-dir 或绝对）")
    b.set_defaults(func=cmd_build)

    s = sub.add_parser("serve", help="用标准库 HTTP 服务器托管 build 产物")
    s.add_argument("--dir", default="tools/remote")
    s.add_argument("--port", type=int, default=8099)
    s.set_defaults(func=cmd_serve)

    t = sub.add_parser("selftest", help="离线校验序列化字节可被解析")
    t.set_defaults(func=cmd_selftest)

    args = parser.parse_args()
    args.func(args)


if __name__ == "__main__":
    main()
