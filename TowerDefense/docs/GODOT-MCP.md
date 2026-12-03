# Godot MCP 与自动化经验（含启动方式）

本文档沉淀在本项目（TowerDefense / Shefu）实战中验证过的 **Godot + MCP** 工作流，含启动方式、截图自动化、构建坑点，供其他 Godot C# 项目直接复用。对应 Unity 侧的姊妹文档见 Unity 工程根的 `UNITY-MCP.md`。

---

## 1. godot-mcp 接入配置

### 1.1 MCP server 定义

本项目使用的 `godot-mcp` 来自 `.mimocode/mimocode.jsonc`（Mimo Desktop 的配置），接入 Loomy 等支持 MCP 的 agent 时可直接复用同一份定义：

```json
{
  "godot-mcp": {
    "type": "local",
    "command": [
      "/Users/young40/.workbuddy/binaries/node/versions/22.22.2-3/bin/node",
      "/Users/young40/.workbuddy/binaries/node/workspace/node_modules/godot-mcp-runtime/dist/index.js"
    ],
    "enabled": true,
    "timeout": 30000,
    "environment": {
      "GODOT_PATH": "/Users/young40/Godot/Editors/4.8-dev7-mono/Godot_mono.app/Contents/MacOS/Godot"
    }
  }
}
```

要点：

- `GODOT_PATH` 指向 **Godot 4.8-dev Mono** 可执行文件（`.app/Contents/MacOS/Godot`），MCP server 用它来启动/控制编辑器与游戏进程。2026-10-10 起本工程只跟 4.8-dev（REQUIREMENTS D-A9）；改引擎后这里和所有命令行示例都要同步换路径。
- editor 路径随版本变化（`4.8-dev7-mono`），新机器上先确认实际安装路径：`ls ~/Godot/Editors/` 或 Godot Hub 的安装目录。
- `timeout: 30000`：Godot 启动 C# 工程较慢（先 MSBuild 再起引擎），不要设太短。

### 1.2 Loomy `mcp_add` 调用参数

在 Loomy 中接入时（`loomy_config action=mcp_add target=godot-mcp`）：

```json
{
  "type": "local",
  "command": ["<node>", "<godot-mcp-runtime>/dist/index.js"],
  "environment": { "GODOT_PATH": "<Godot Mono 可执行文件>" },
  "enabled": true,
  "confirmed": true
}
```

⚠️ 本地 MCP 会 spawn 子进程，首次添加需要用户确认来源可信（`confirmed: true` 在用户确认后传入）。

### 1.3 配置生效时机（重要教训）

- MCP 配置**在当前对话轮次内不会生效**，工具注入发生在下一条用户消息之前。
- 添加返回「✅ 已添加」≠ 真正落盘：**必须用 `mcp_list` 复核**。曾出现返回成功但列表中不存在、`mcp_toggle` 报"服务不存在"的情况，重新 `mcp_add` 即可。
- 若某个 MCP 的工具始终未注入到当前会话（工具列表里搜不到对应前缀），不要反复重试调用，直接切换到命令行替代方案（见 §4），不影响任务推进。

---

## 2. Godot 启动方式

### 2.1 编辑器与运行

```
编辑器可执行文件: /Users/young40/Godot/Editors/4.8-dev7-mono/Godot_mono.app/Contents/MacOS/Godot
```

命令行运行项目（窗口模式）：

```bash
/Users/young40/Godot/Editors/4.8-dev7-mono/Godot_mono.app/Contents/MacOS/Godot \
  --path /path/to/project \
  -- --<user-args>
```

关键点：

- `--path` 指定工程目录，等价于在该目录下启动。
- **`--` 之后是"用户参数"**，代码里用 `OS.GetCmdlineUserArgs()` 读取（Godot 4 特性）。不要和 Godot 自身参数（如 `--headless`）混写。
- headless 模式（CI / 冒烟）：加 `--headless`。注意 headless 下 `GetViewport().GetTexture()` 拿不到画面，截图必须在窗口模式下跑。

### 2.2 C# 工程构建

```bash
# 本机 SDK 布局（重要）：
/opt/homebrew/bin/dotnet    # SDK 10.0.103 ✅
~/.dotnet/dotnet            # SDK 9.0.200  ❌ 不支持 net10.0 目标
```

```bash
/opt/homebrew/bin/dotnet build <Project>.csproj
```

- 教训：默认 PATH 里的 `dotnet` 可能指向旧 SDK，报 `NETSDK1045: The current .NET SDK does not support targeting .NET 10.0` 时，先用 `dotnet --version` 确认版本，再换 Homebrew 路径的 SDK。
- 构建通过标准：`0 Error`。Shefu/GameFramework 类框架代码常有历史 obsolete warning（如 `SYSLIB0051`），按项目规范不动 L1/L2，忽略即可。
- Godot 编辑器内也可 Build（`Godot --headless --build` 或编辑器 Build 按钮），但 CI 场景直接 `dotnet build` 更可控。

---

## 3. 截图自动化（本项目验证过的工作流）

### 3.1 设计思路

不依赖 MCP、可重复、可进 CI 的截图方案：**写一个 Driver 节点挂在启动流程上，按时间线自动操作 UI + 截图 + 退出**。本项目实现在 `GameMain/Scripts/Debug/ScreenshotDriver.cs`，运行约 12 秒产出 4 张 1080p 图。

```bash
# 窗口模式运行，产出 menu / level_select / level / level_wave 四张图
Godot_mono.app/Contents/MacOS/Godot --path . -- --capture-shots=1
```

Driver 核心模式（可直接抄）：

```csharp
public partial class ScreenshotDriver : Node
{
    public override void _Ready()
    {
        foreach (string arg in OS.GetCmdlineUserArgs())      // 读 "--" 后面的参数
            if (arg.StartsWith("--capture-shots")) { /* arm */ }
    }

    public override void _Process(double delta)
    {
        timer += (float)delta;
        // 按时间线：截菜单 → 关 UI 开选关 → 截选关 → FireNow(LoadLevel) → 截关卡 → FireNow(StartWave) → 截战斗 → Quit(0)
    }

    private void Capture(string name)
    {
        var img = GetViewport().GetTexture()?.GetImage();
        img.SavePng("user://shots/" + name + ".png");
    }
}
```

挂载方式：在 `GameEntry`（autoload 或根节点装配处）按命令行参数条件性 `AddChild(new ScreenshotDriver())`，不影响正常运行。

### 3.2 输出路径

`user://` 在 macOS 映射为：

```
~/Library/Application Support/Godot/app_userdata/<project.godot 里的 config/name>/shots/
```

拿到图后再拷贝进仓库文档目录（本项目是 `docs/shots/`），与 `.import` 一起提交，保证 Godot 导入参数稳定。

### 3.3 冒烟测试（CI 可用）

`SmokeLevelDriver`（`-- --smoke-level=N`）：自动进关卡 N、开波、校验场景名 + HUD 存在，**用退出码 0/1 表达成败**，配合 `--headless` 可做无头冒烟：

```bash
Godot_mono.app/Contents/MacOS/Godot --headless --path . -- --smoke-level=1
```

### 3.4 已知噪音（可忽略）

窗口模式退出时 Godot 4 常打印一批 `RID allocations ... were leaked at exit` ERROR——是退出时渲染资源未完全释放的已知噪音，截图产物完整即视为成功，不要被它带偏去"修 bug"。

---

## 4. 经验与教训汇总

| # | 教训 | 应对 |
|---|---|---|
| L1 | MCP 配置当轮不生效，且"添加成功"可能未落盘 | 每次添加后 `mcp_list` 复核；工具未注入时立即切命令行方案 |
| L2 | `dotnet` 默认路径可能是旧 SDK | 用 `/opt/homebrew/bin/dotnet`（SDK 10），先 `--version` 探测 |
| L3 | Godot 用户参数必须放在 `--` 之后 | `OS.GetCmdlineUserArgs()` 才能读到 |
| L4 | headless 无画面 | 截图用窗口模式，冒烟用 headless，二者分开 |
| L5 | `user://` 路径不在工程内 | 知道映射位置再拷贝进仓库，别在 user:// 里找半天 |
| L6 | 退出时 RID leak ERROR 是噪音 | 以截图文件完整性判断成功 |
| L7 | Godot C# 工程启动 = MSBuild + 引擎启动，比 GDScript 工程慢 | MCP timeout 给到 30s+；截图 Driver 的时间线留足余量（本项目 12s 走完全流程） |
| L8 | 截图驱动比 MCP 截图更适合"对标"场景 | 可重复、零交互、可 CI；MCP 适合探索式调试 |
| L9 | **C# `[Export]` 属性在 .tscn 里必须写 PascalCase 原名**（本工程 Godot 4.7.2-mono 实测） | 写 `grid_width` 这类 snake_case **静默不绑定**（无任何警告！），运行时一直用 C# 默认值。检验：headless 场景里 `node.Get("PropName")`（PascalCase）与 tscn 值比对。批量修复见 §4.1 |
| L10 | "画面错"先查材质再怀疑几何 | GLB/FBX 内嵌的是美术占位色，Unity 场景用外部 .mat 纯色覆盖。几何是否同源看**三角形数**（顶点数因 importer 拆分策略不同而不同，不可靠），见 §4.2 |
| L11 | 截图驱动前台跑 + 管道 grep 会卡死（300s 超时） | 用 `nohup ... > /tmp/x.log 2>&1 &` 后台跑 + sleep 后轮询日志/产物，再 `pkill -f "Godot.*TowerDefense"` |
| L12 | 逐关跑 `--capture-level=N` 时 `user://shots/level.png` 会被下一关覆盖 | 每关跑完**立即**复制改名到 docs/shots/，不要攒到最后一起拷 |
| L13 | 给 SceneTree one-off 脚本加 `await process_frame` 后，后续 print 可能不再执行 | SceneTree 脚本里避免 await；需要多帧等待时用 `_process` 的帧计数器（`frames += 1; if frames < N return false`） |
| L14 | **自动化截图时相机总会跑偏**：窗口模式下鼠标恰好停在边缘，`CameraInput` 的边缘平移每帧触发，把相机推到 clamp 边界；且 `IPause.Pause()` 会被流程状态广播 `Resume()` 覆盖 | 截图驱动要**每帧**递归把场景里所有相机控制器的总开关关掉（`AutoPan = false` 让 `_Process` 直接 return，Resume 无效）；只 Pause 不够。见 §4.5 |
| L15 | **聚合 Data 组件的注册顺序 = OnLoad 执行顺序**。`DataLevel` 若注册在 `DataWave` 之前，其 OnLoad 解析关卡波次时 `GetWaveData()` 全部返回 null → 敌人永远不刷、波次瞬间连锁跳完，且无任何报错 | 被依赖的数据组件必须**先注册**（`DataWave` 先于 `DataLevel`）。排查方法论见 §4.6 |
| L16 | tscn 静态节点与运行时代码构建**双源渲染**：表单 tscn 里留有旧布局节点、代码又 GetOrAdd/新建一套 → 画面出现两份按钮 | 确定改由"代码全权构建"的表单，把 tscn 清成空壳（根 + Logic 节点），只保留脚本引用 |
| L17 | `git diff` 被全局 icdiff wrapper 干扰（`external diff died`） | 用 `git --no-pager diff --no-ext-diff` 绕过外部 diff 工具 |

### 4.1 C# 导出属性 tscn 绑定规则（重要，2026-09-27）

**现象**：`[Export] public int GridWidth { get; set; } = 8;` 在 .tscn 里写 `grid_width = 4` 不生效、无警告，运行时永远是 8。本项目 5 个关卡场景共积压了 **120 处**失效绑定（放置区尺寸、相机边界等全部在用默认值跑）。

**规则**：本 Godot 版本 C# 导出属性的 tscn 绑定名 = **PascalCase 属性原名**。`Get("PascalName")` 能取到，`Get("snake_name")` 返回 null（GDScript 脚本的 snake_case 不受影响）。

**检验脚本**（`tools/check_props.gd`）：headless 加载场景，逐节点 `Get("PascalName")` 与 tscn 期望值比对。

**批量修复脚本要点**（Python 处理 .tscn）：
1. 从 C# 源码正则提取全部 `[Export] public <type> <Name>`，构建 snake→Pascal 映射；
2. **只改带 script 的节点块内**的属性行——`fov`、`speed` 等短名会撞 Godot 内建属性（Camera3D 的 `fov` 是内建，CameraInput 的 `Fov` 是脚本属性，必须按节点区分）；
3. 注意两个坑：ext_resource 的 `id→path` 字典方向别建反；script 路径带 `res://` 前缀，与文件系统 glob 出的 key 对齐时补前缀。

### 4.2 视觉错配的排查方法论（以 L3/L4/L5 环境为例）

分层排除，从便宜到昂贵：

1. **几何同源性**：对比两侧网格的**三角形数**（`tools/count_env_verts.gd` dump GLB 侧；Unity 侧 `mesh.triangles.Length / 3`）。三角形数一致 = 同一份几何（顶点数不同只是法线/UV 接缝拆分差异）。AABB center/size 用 `tools/measure_env.gd`（支持 `-- level=N ext=glb|fbx`）。
2. **材质**：GLB/FBX 内嵌材质是 DCC 占位色（本项目 L3 岩体 0.79 灰）。Unity 场景真实外观来自外部 .mat。修复：场景里对环境实例开 editable instance + `surface_material_override/0 = SubResource(...)`，颜色取 Unity `.mat` 的 `_Color` 原值（Unity Gamma 色彩空间下即 sRGB，Godot `albedo_color` 直接填）。节点名/材质归类用 `tools/dump_env_tree.gd` + `tools/dump_env_materials.gd`。
3. **整体偏移**：逐块对比 "Godot GLB 内部中心 vs M(Unity 世界中心)"，差值恒定 = 根偏移（L5 GLB 带 +40m x 偏移），在环境节点 transform 补偿即可，路径/放置/相机数据不动。
4. **光照**：Unity DirectionalLight 的 localToWorldMatrix 3x3 拿到后，Godot 侧 Basis = **M·R·M⁻¹**（M 为坐标映射矩阵），光照方向 = M·(Unity forward)；tscn 的 `Transform3D(...)` 按**行主序**序列化（rows[0]=(X.x,Y.x,Z.x)...）。环境光：Unity Gamma 工作流（`m_ActiveColorSpace: 0`）暗部有 Skybox 补光，Godot 用 `ambient_light_source = 2` + Color 灰（本项目 0.28）+ `tonemap_mode = 0` 近似。

### 4.3 相机 authored pose 复现模式

Unity 各关初始镜头 = 相机 pos/euler（dump 得到）+ GameControl 的 zoom 模型（nearestZoom/furthestZoom/maxZoom）。Godot 侧 `CameraInput` 新增 `AuthoredCameraOffset`（相对 pivot 的偏移向量），设置后初始 yaw/pitch/zoom 全部由几何反推：

```csharp
float pitchRad = Mathf.Asin(o.Y / o.Length());          // 低头角
float yawRad  = Mathf.Atan2(o.X, o.Z);                  // 水平朝向
camera.Position = o;                                     // 直接摆位
camera.Rotation = new Vector3(-pitchRad, yawRad, 0f);
```

offset 的取法：`offset_u = cam_pos_u - pivot_u`（pivot = 相机 forward 与 y=0 平面交点），再过坐标映射 `offset_g = M(offset_u)`。不设置该导出则走原 zoom 曲线（对已验收关卡零回归）。相机被脚本每帧控制的场景下，这是"初始构图精确对齐 + 交互手感保持现状"的最小侵入方案。

### 4.4 headless 资产工具链

- 新增资产导入：`Godot --headless --path . --import`（FBX 由内置 ufbx 直接导入，无需外部转换器）。
- one-off 检查脚本统一放 `tools/`，模式：`extends SceneTree` + `_process` 帧计数 + `load("res://...")` + `quit(0)`，命令行 `--headless -s res://tools/xxx.gd -- key=value` 传参（参数用 `OS.get_cmdline_user_args()` 读）。
- 输出常被项目 autoload（Shefu 框架）日志淹没，grep 时锚定自定义前缀（`MESH ` / `MAT ` / `GW=`）。

### 4.5 自动化截图的相机漂移（2026-09-24 案例）

**现象**：截图驱动的 level 截图，相机每次都停在 clamp 边界（如 x=46 而 authored 值是 11.9），构图全错。

**根因链**：窗口模式下鼠标物理停在窗口某处 → `CameraInput` 的 `ScreenPanThreshold` 边缘平移把 move 持续置位 → 相机漂到 `MinX/MaxX` 边界。先尝试 `IPause.Pause()` 无效——流程状态（LevelState）变化时会广播 `Resume()` 把 pause 翻回去。

**修复模式**（最小侵入、可复用）：

```csharp
// CameraInput 增加总开关
[Export] public bool AutoPan { get; set; } = true;
public override void _Process(double delta) {
    if (pause || !AutoPan) return;   // Resume() 翻不动这个
    ...
}

// ScreenshotDriver 每帧递归冻结（新加载场景的第一帧就要生效）
private void FreezeCameras() {
    FreezeRecursive(GetTree().CurrentScene);   // is CameraInput => AutoPan=false + Pause()
}
```

**通用教训**：自动化截图时，鼠标位置、焦点窗口这类"环境输入"是隐形变量；凡暴露交互能力的控制器，都要有无视 Resume 的硬开关。

### 4.6 数据组件加载顺序 bug 的定位方法论（2026-09-24 案例）

**现象**：波次 HUD 显示 10/10 且瞬间连锁跳完、敌人一只不刷；游戏无任何报错。

**定位路径**（沿数据流逐层打印真值，每层一步）：
1. UI 层打印收到的事件值（`OnWaveInfoUpdate` 里 log `CurrentWave/TotalWave`）→ 收到 2/10 起跳 → 判定数据源头错，而非 UI 缓存；
2. 打印 `Wave.ProcessWave` 的 `FinishWaitTime` → 得到 -1 → `waveData` 为 null；
3. 打印 `Wave.Create` 入参 → `id=-1` → `LevelData.WaveDatas` 数组全 null；
4. 看组装处 `DataLevel.OnLoad` → 依赖 `DataWave.GetWaveData()` → 查注册顺序 → **DataLevel 先于 DataWave 注册**，OnLoad 执行时 DataWave 的字典还没构建。

**修复**：`DataComponent` 注册顺序调整（被依赖者先注册），一行改动修复"敌人不刷"的重大玩法缺陷。

**通用教训**：
- 聚合组件的初始化顺序依赖是静默失败重灾区——`Get from null-able dict` 返回 null 不抛异常，症状永远出现在下游；
- 玩法 bug 会伪装成视觉/文案差异（"波次 10/10" vs "1/10"），对标截图时的每一个数值异常都要当 bug 查，不要当成截屏时机问题放过；
- 逐层打印真值 30 分钟定位，比通读代码猜测快一个量级。

### 4.7 波次完成语义（GameFramework 类工程移植对照）

`Wave.Finish` 若只判"生成队列已空"，空波会瞬间完成、后续波连锁跳完（Display 10/10）。Unity 原版语义是 **全部生成完 + `FinishWaitTime` 到期** 才算完成：

```csharp
public bool Finish => enemyIds.Count <= 0 && finishWaitTimer >= (waveData?.FinishWaitTime ?? 0f);
// ProcessWave: enemyIds 空后 finishWaitTimer += elapseSeconds
```

移植"波次/刷怪"类逻辑时，逐字段对照上游数据表（本项目 Wave 表 `FinishWaitTIme` 列有值 10s——表头大小写笔误 `TIme`，DR 属性名保持一致即可正常解析，别"顺手改表"）。

---

## 5. 迁移到其他 Godot 项目的清单

1. 把 `ScreenshotDriver` / `SmokeLevelDriver` 拷到新项目（或按 §3.1 模板重写），改掉流程事件名（`LoadLevelEventArgs` / `StartWaveEventArgs` 是本项目 L3 事件）。
2. 在启动装配处加命令行参数分支挂载 Driver。
3. 配置 godot-mcp（§1.1 的 JSON，改 `GODOT_PATH`）。
4. 确认 `dotnet` SDK 版本满足项目 TFM（§2.2）。
5. 跑一次 `-- --capture-shots=1`，确认 `user://shots/` 产出 4 张图。
6. 截图拷入 `docs/shots/` 连同 `.import` 提交。

---

## 6. 与 Unity 侧协同（画面对标工作流）

1. Unity 侧开原版工程 → Play → 截基准图（详见 Unity 工程 `UNITY-MCP.md`）。
2. Godot 侧 `-- --capture-shots=1` 产出同构画面（菜单/选关/关卡/波次）。
3. 两边截图并排对比，差异逐项回 Godot 侧修改；每完成一项提交一次。
4. 截图基准文件统一命名（本项目：`menu` / `level_select` / `level` / `level_wave`，Unity 侧加 `unity_` 前缀）。
