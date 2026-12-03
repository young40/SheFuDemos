# Unity MCP 与自动化经验（含启动方式）

本文档沉淀在本工程（TowerDefense-GameFramework-Demo / Unity 6000.6）实战中验证过的 **Unity + MCP** 工作流：启动方式、Play Mode 截图、UI 自动化、反射访问游戏代码，供其他 Unity 项目复用。对应 Godot 侧姊妹文档见 Godot 工程的 `docs/GODOT-MCP.md`。

---

## 1. unity-mcp 接入配置

### 1.1 MCP server 定义

```json
{
  "unity-mcp": {
    "type": "local",
    "command": [
      "/opt/homebrew/bin/uv",
      "run",
      "--project",
      "/Users/young40/Work/Unity/libs/unity-mcp/Server",
      "mcp-for-unity",
      "--transport",
      "stdio",
      "--default-instance",
      "TowerDefense-GameFramework-Demo"
    ],
    "enabled": true,
    "timeout": 30000,
    "environment": {
      "UNITY_MCP_SKIP_STARTUP_CONNECT": "1",
      "UNITY_MCP_TELEMETRY_ENABLED": "0"
    }
  }
}
```

要点：

- server 源码在本机 `/Users/young40/Work/Unity/libs/unity-mcp/Server`，用 `uv run --project` 启动（改工程时只需改这一行）。
- `--default-instance` 填 **Unity 工程名**（多开 Unity 时用于路由到正确实例）。
- Unity 侧必须装好 **MCP for Unity 的 Unity 插件**（本工程已装，证据：工程根有 `MCPForUnity.Editor.csproj` / `MCPForUnity.Runtime.csproj`）。新工程要先在 Unity Package Manager 里装上该插件。
- 插件工作模式：MCP server（子进程）↔ Unity 编辑器内的 bridge，**编辑器不开就连不上**。

### 1.2 生效时机

与 godot-mcp 相同：MCP 配置在下一轮对话生效；添加后用 `mcp_list` 复核已落盘。

---

## 2. Unity 启动方式（详细）

### 2.1 探测工程要求的版本

```bash
cat "<工程路径>/ProjectSettings/ProjectVersion.txt"
# 本工程：m_EditorVersion: 6000.6.2f1
```

### 2.2 确认编辑器已安装

```bash
ls /Applications/Unity/Hub/Editor/
# 本机已有：2023.1.22f1、6000.6.2f1、6000.7.0b1
```

**必须用与 `ProjectVersion.txt` 匹配的版本**打开，否则会触发全量重导入甚至升级。

### 2.3 后台启动（命令行）

```bash
nohup /Applications/Unity/Hub/Editor/<版本>/Unity.app/Contents/MacOS/Unity \
  -projectPath "<工程绝对路径>" \
  > /tmp/unity_launch.log 2>&1 &
```

- `nohup ... &`：agent 场景下必须后台启动，否则会话被阻塞到 Unity 退出。
- `-projectPath`：打开指定工程（不存在 Hub 登录弹窗的前提下；若弹 Hub 登录需人工介入一次）。
- stdout 重定向意义不大（Unity 日志主要写 `~/Library/Logs/Unity/Editor.log`），但保留可捕获启动崩溃。

### 2.4 启动等待与连通验证

- 首次启动 + 脚本编译 + bridge 初始化约需 **30~60 秒**。
- 不要死盯进程，直接用 MCP 探测：

```
1) manage_editor(action="telemetry_ping")     → 只表示命令排队
2) manage_scene(action="get_active")          → 真正的连通验证
```

`get_active` 成功返回场景信息（如 `GameStart.unity`）才算就绪；失败信息为
`No Unity Editor instances found` 时说明编辑器没开或 bridge 未起，回到 2.3 重试等待。

---

## 3. Play Mode 截图（最重要的教训在这里）

### 3.1 Overlay UI 截图陷阱 ⚠️

`manage_camera(action="screenshot")` **不指定 camera 时会 fallback 到 Main Camera 直接渲染**，而 Unity UGUI 的 Canvas 通常是 `ScreenSpaceOverlay` 模式——**直接相机渲染拍不到 Overlay UI**，只能拍到 3D 场景（本项目主菜单截图第一次就是这么废的：只有塔模型没有按钮）。

✅ 正确做法：用 `execute_code` 调 Unity 自带的 ScreenCapture（等价于 Game View 截图，包含 Overlay UI）：

```csharp
UnityEngine.ScreenCapture.CaptureScreenshot("/Users/<user>/<工程>/Assets/Screenshots/<name>.png");
```

注意：

1. **帧末才写盘**：execute 返回"queued"后必须 `sleep 1~2` 秒再读文件，否则文件不存在。
2. 路径用绝对路径最稳；写到 `Assets/` 下 Unity 会自动生成 `.meta`。
3. 截完用读图工具直接查看（`read` 支持 png），确认 UI 在不在，别盲信成功返回。

### 3.2 推荐截图流程（Play Mode）

```
manage_editor(play) → sleep(启动流程秒数) → execute_code(CaptureScreenshot)
→ sleep(1~2) → 读 png 验证
```

多张图按状态推进：每改变一次 UI 状态（开新表单/切换场景）截一张，文件名带状态（如 `unity_play_menu_full.png`）。

---

## 4. UI 自动化（Play Mode 下驱动游戏流程）

### 4.1 核心手段：找到 Button → `onClick.Invoke()`

模拟输入事件不稳定，**直接 Invoke 按钮回调最可靠**：

```csharp
var form = UnityEngine.GameObject.Find("UIMainMenuForm(Clone)");
UnityEngine.UI.Button target = null;
foreach (var b in form.GetComponentsInChildren<UnityEngine.UI.Button>(true))
    if (b.name == "Level Select") { target = b; break; }
target.onClick.Invoke();
```

经验：

- 表单运行时实例名带 `(Clone)` 后缀，`GameObject.Find` 要带全名。
- 动态生成的按钮常同名（如 5 个 `LevelSelectionButton(Clone)`），取 `GetComponentsInChildren` 的**第 N 个**即第 N 项。
- 先 `GetComponentsInChildren<UnityEngine.UI.Button>(true)` 列出全部按钮名再操作——一次探索调用胜过多次盲试。
- 点击后**等 2~6 秒**再验证状态（GameFramework 类框架切表单/切场景有流程开销）。

### 4.2 状态验证

```csharp
// 当前场景
UnityEngine.SceneManagement.SceneManager.GetActiveScene().name
// 存活的 UI 表单（Canvas 即表单载体）
foreach (var c in UnityEngine.Object.FindObjectsByType<UnityEngine.Canvas>(UnityEngine.FindObjectsSortMode.None))
    if (c.gameObject.activeInHierarchy) /* collect c.name */;
```

### 4.3 反射访问游戏静态入口（GameFramework 类工程）

游戏逻辑类（如 `Flower.GameEntry`、`Flower.Data.DataPlayer`）在 `Assembly-CSharp`，execute_code 动态编译域要反射访问：

```csharp
var csharp = System.AppDomain.CurrentDomain.GetAssemblies()
    .First(a => a.GetName().Name == "Assembly-CSharp");
var gameEntry = csharp.GetType("Flower.GameEntry");
var dataComponent = gameEntry.GetProperty("Data").GetValue(null);
var getData = dataComponent.GetType().GetMethods()
    .First(m => m.Name == "GetData" && m.IsGenericMethod);
var dataPlayer = getData.MakeGenericMethod(csharp.GetType("Flower.Data.DataPlayer"))
    .Invoke(dataComponent, null);
// private setter 也能改：
dataPlayerType.GetProperty("HP").GetSetMethod(true).Invoke(dataPlayer, new object[] { 100 });
```

### 4.4 状态机陷阱（踩过的坑）⚠️

- **直接改数据 ≠ 撤销状态**：HP 已触发 `GameOver` 结算面板后，反射改 HP 面板也不会消失；结算状态由流程 FSM 管理。
- **重开有坑**：GameFramework 工程的 Restart 按钮可能不重置 `DataPlayer`（`DataPlayer.Reset()` 只在特定流程被调用），Restart 后 HP 仍是 0、开波即再失败。
- ✅ 可靠做法：**失败面板 → 点"主菜单" → 重新走 选关→进关 流程**；进关后如仍异常，反射调用 `dataPlayer` 的公开 `Reset()` 方法（比改属性安全，会正确触发事件）。
- 教训本质：**能用 UI 正常流程走通的就走流程，反射只作为兜底**。

---

## 5. execute_code 语法限制（codedom）

execute_code 默认用 **codedom 编译器（C# 6 语法）**，注意：

| 写法 | 可用性 |
|---|---|
| `FindObjectsByType<T>(FindObjectsSortMode.None)` | ✅ |
| `FindFirstObjectByType<T>()`（无参） | ✅ |
| `FindFirstObjectByType<T>(FindObjectsSortMode.None)` | ❌ 无此重载，编译失败 |
| `foreach (Transform t in parent.transform)` 枚举子节点 | ✅ 比 GetChild 循环省事 |
| LINQ `.First(...)` / `First(o => ...)` | ✅ |
| string interpolation `$""`、LINQ | ✅（格式化别内嵌槽里，见 L16） |
| 本地函数、模式匹配进阶语法 | ❌ 用 C# 6 之前的老写法最保险 |

编译失败会返回具体错误行，按提示降级语法即可，不必换工具。

---

## 6. 经验与教训汇总

| # | 教训 | 应对 |
|---|---|---|
| L1 | MCP 连不上 = 编辑器没开/bridge 没起 | `No Unity Editor instances found` 就去启动编辑器，见 §2 |
| L2 | 版本必须匹配 ProjectVersion.txt | 先读版本文件再选 Hub 编辑器路径 |
| L3 | 相机渲染截图拍不到 Overlay UI | 用 `ScreenCapture.CaptureScreenshot`，见 §3.1 |
| L4 | 截图是帧末异步写盘 | sleep 1~2 秒再读文件 |
| L5 | 表单实例名带 `(Clone)` | Find 时带全名；先列按钮再点 |
| L6 | execute_code 是 C# 6 codedom | 语法降级，见 §5 |
| L7 | 反射改数据救不了已触发的结算状态 | 走 UI 流程重进，反射只兜底，见 §4.4 |
| L8 | Play Mode 从启动场景进 | GameFramework 流程工程必须 Play `GameStart` 场景，直接 Play 关卡场景缺数据/UI 基础设施 |
| L9 | Unity 启动 30~60s | 用 `get_active` 轮询判断就绪，别干等固定秒数后盲操作 |
| L10 | **Play 前确认 active scene 是 GameStart**——之前用 `EditorSceneManager.OpenScene` 打开过别的场景（如 dump Level5 数据），直接 Play 就会踩 L8 的坑且没有 UI | 养成习惯：`manage_editor(play)` 前先 `manage_scene(get_active)` 核对；不对就先 load GameStart |
| L11 | **退出 Play 恢复的是 Play 开始时的场景**，不是最后打开的场景 | 跨批次 dump 数据（OpenScene 了 Level5）后再进 Play 截图，回来发现场景变回 GameStart——每次 OpenScene 的数据要在当次用完，别假设场景状态延续 |
| L12 | **反射调用 `Event.FireNow` 传 null sender 会 NullReferenceException** | 反射兜底也有边界；切关卡这类多步流程直接走 UI（停 Play → GameStart → Play → 点菜单 → 点选关卡片），已验证且每步可截图确认 |
| L13 | 查"模型用的哪个源文件"：`AssetDatabase.GetAssetPath(mesh)` 一步到位 | L3/L4 错配排查时由此发现 Unity 环境引用的是 `Enviro_Level_N.fbx`，进而用三角形数对比证明 GLB 与 FBX 几何同源（"错配"实为材质差异） |
| L14 | 逆向相机/控制脚本：`GetFields(Public|NonPublic|Instance)` + `SerializeField` 过滤，一次 dump 全部序列化字段 | CameraControl 的 nearestZoom/furthestZoom/maxZoom/mapSize 一次拿全，移植端相机模型对齐有据可依 |
| L15 | **Unity 相机 forward 是本地 +Z**（Godot 是 -Z）。euler (72,0,0) = 朝 +Z 方向低头 72°，不是朝 -Z；按 -Z 惯性推注视点会差出几十米（本例 24m） | 注视点 = `pos + forward * d`（d 取使 y=0 的值），forward 用 `R_x(euler.x)·(0,0,1)` 推导，再经坐标映射传给移植端 |
| L16 | codedom 实用补充：`foreach (Transform t in parent)` 可直接枚举子节点；字符串插值里混用 `:F1` 格式化 + 三元会编译错 | 数值格式化用 `x.ToString("F1")` 普通拼接，别塞进 `$""` 的槽里 |

---

## 7. 迁移到其他 Unity 项目的清单

1. Unity 侧安装 MCP for Unity 插件（Package Manager）。
2. 按 §1.1 配置 MCP server（改 `--project` 与 `--default-instance`）。
3. 读 `ProjectVersion.txt` 确定启动版本，按 §2.3 后台启动工程。
4. `manage_scene(get_active)` 验证连通 → `manage_editor(play)` 进 Play Mode。
5. UI 自动化统一走「列按钮 → `onClick.Invoke()` → 等待 → 验证」（§4）。
6. 截图统一走 `ScreenCapture.CaptureScreenshot` + sleep + 验证（§3）。
7. 产出基准图与本工程截图命名对齐（`unity_<状态>_full.png`），供 Godot 等移植工程画面对标。

---

## 8. 本工程已验证的对标截图产出

| 文件（Assets/Screenshots/） | 内容 |
|---|---|
| `unity_play_menu_full.png` | 主菜单：中文标题 + 三切角按钮 + 左塔右炮 3D 构图 |
| `unity_play_level_select_full.png` | 选关：大切角卡片横向排列、关卡描述、灰星、PLAY ▶ |
| `unity_play_level1_full.png` | 关卡 1 进入画面：HP/能量芯片、橙色开始按钮、六边形塔图标、绿色放置网格、红色终点 |
| `unity_play_level1_wave_full.png` | 开波瞬间 + **失败结算面板基准**（切角面板/三星/主菜单/重新开始/波次 1/10 进度条） |
| `unity_play_level1_wave2_full.png` / `unity_play_level1_wave_battle.png` | 失败状态复现（Restart 后 HP 未重置的坑，见 §4.4） |
| `unity_play_level3_full.png` | 关卡 3：沙漠沙丘 + 深棕路面 + 三块放置网格（2026-09-27，经选关卡片第 3 项进入） |
| `unity_play_level4_full.png` | 关卡 4：黄绿岩壁 + 灰蓝谷地（2026-09-27） |
| `unity_play_level5_full.png` | 关卡 5：紫灰岩壁双车道对称布局（2026-09-27，第 5 项卡片） |
| `unity_play_level2_full.png` | 关卡 2：暗青岩壁峡谷 + 双放置网格 + HQ + 红色终点（2026-10-07 补截，至此 L1–L5 基准齐全） |

> ⚠️ 归档纪律：基准图产出后应**立即拷入对标仓库**（如 Godot 工程 `docs/shots/`）并随文档提交——
> L3/L4/L5 曾只留在 Unity 工程 `Assets/Screenshots/` 未入库，导致仓库侧文档引用的文件缺失
> （2026-10-07 才补归档，见 Godot 侧 PARITY §2.32）。截图写盘是帧末异步，`sleep 1~2` 秒
> 后用读图工具验证内容再归档，不要盲信 CaptureScreenshot 的成功返回。

---

## 9. 跨引擎对标的数据校准流程（2026-09-27 沉淀）

以"Unity 关卡 → Godot 关卡"的环境/光照/相机校准为例，本轮验证过的完整链路：

1. **层级与摆位 dump**（Edit 模式即可，不必 Play）：遍历场景 root，对每个 MeshRenderer 输出 `name / mesh 名 / mesh 的 AssetDatabase 路径 / sharedMaterial / transform.position`；环境是 FBX 整包实例化时，再 dump 一层 localPosition（FBX 内部布局 = 这些本地值）。
2. **几何同源验证**：`AssetDatabase.GetAssetPath(sharedMesh)` 找到源 FBX 后，与移植端 GLB 对比**三角形数**（每网格）。全等 → 同一份几何，"画面不同"出在材质/光照；不等 → 才是真的资产错配。
3. **材质取值**：dump 材质的 `_Color`（Gamma 项目下即 sRGB 原值）+ shader 名；移植端按原值重建纯色材质。
4. **光源换算**：dump `Directional Light` 的 localToWorldMatrix 3x3 与 color/intensity；移植端 Basis = M·R·M⁻¹（M 为两引擎坐标映射），光照方向 = M·(矩阵 Z 列)。
5. **相机 pose**：dump pos/euler/fov + CameraControl 序列化字段；pivot = 相机 forward 与地面平面交点，经坐标映射核对移植端 pivot；移植端用 authored offset 复现（见 Godot 侧 GODOT-MCP.md §4.3）。
6. **环境光/雾**：`RenderSettings.ambientLight / ambientIntensity / fog / skybox` 一并 dump，移植端 WorldEnvironment 对齐。
7. **验收**：移植端截图驱动 + Unity ScreenCapture 基准图并排对比；构图一致后记录到 PARITY 文档。

---
