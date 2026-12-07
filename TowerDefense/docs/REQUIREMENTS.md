# TowerDefense (Godot / Shefu) — 需求与目标

本文档定义本仓库的**目标、范围、功能需求与验收标准**。实现变更应与此文档对齐；架构细节见 `README.md` 与 Shefu 仓库文档。

---

## 1. 项目身份

| 项 | 值 |
|---|---|
| 名称 | TowerDefense (Godot) |
| 定位 | Unity 塔防 Demo 的 Godot C# 移植，作为 Shefu 框架的第二个 L3 实战样例 |
| 引擎 | Godot **4.8-dev Mono**（4.8.dev7.mono.official.c971f93e7）/ .NET；只跟最新版，不再适配 4.7（见 D-A9） |
| 语言 | C#（不用 GDScript） |
| 框架 | Shefu（GameFramework 的 Godot 移植，L1 Core + L2 Runtime） |
| 上游源 | [DrFlower/TowerDefense-GameFramework-Demo](https://github.com/DrFlower/TowerDefense-GameFramework-Demo)（Unity 2019.4 + GameFramework + Tower Defense Template 1.4） |

---

## 2. 目标（Goals）

### G1 忠实移植玩法与框架用法
将上游 Demo 的**游戏逻辑与 GF 模块用法**移植到 Shefu：流程、数据表、实体、UI、事件、对象池、FSM、声音、场景等，保持类名/职责/数据驱动方式可对照。

### G2 可运行、可玩
在 Godot 编辑器中打开工程即可运行：主菜单 → 选关 → 关卡内建塔 / 刷怪 / 攻击 / 胜负结算 → 返回菜单。

### G3 作为 Shefu L3 参考工程
展示如何用 Shefu 搭完整游戏（而非最小 Demo），供其他项目对照：组件装配、资源寻址、数据表、实体组、UI 组、事件解耦。

### G4 资源可逐步替换
占位几何体 / 静音音频不阻塞逻辑验证；后续可替换为真实美术与音频而不改玩法代码。

### G5 版本可追溯
Git 管理；需求、决策、进度可查；构建与冒烟可重复。

---

## 3. 范围（Scope）

### 3.1 In Scope（本仓库负责）

- L3 游戏内容：`GameMain/` 下脚本、场景、数据表、配置、占位资源。
- Shefu 框架以源码形式 vendored 在 `Shefu/`（不单独发包）。
- 本地 `res://` 运行模式（开发态资源寻址，见 Shefu ADR-0005）。
- 五关关卡场景与关卡数据；六类炮塔；八类敌人；波次；放置网格；胜负与星级。
- 主菜单 / 选关 / 设置 / 关卡 HUD / 建塔列表 / 塔控制 / 暂停 / 结算等 UI。
- 静音占位音频与简单几何占位实体（可替换）。

### 3.2 Out of Scope / Deferred（明确不做或延后）

| 项 | 说明 |
|---|---|
| 热更新范围边界 | 文本资源（DataTables/Configs/Localization）走 Updatable 模式逐资源热更（见 F-PROC-05）；二进制美术（.glb/.png/.wav）受 Godot 导入管线限制不能逐资源更新，走 PCK 分片通道（HotUpdateComponent，ADR-0009 v1） |
| 导出 pck 内逐资源更新 | `DefaultResourceHelper` 用 System.IO 读本地路径，无法读取包内 `.dat`；导出场景需散文件随包或扩展 pck 读取（编辑器磁盘模式已验证，此为已知边界） |
| 网络对战 | 上游亦无实际网络玩法 |
| Unity 原版 FBX/贴图自动转换 | 二进制资源未随源码可下载；占位几何代替，真实美术后续手工/工具导入 |
| AssetBundle / 生产打包管线 | 开发态 `res://` 直读 + 版本清单；更新包生成已有工具（`tools/build_update_server.py`），生产导出打包另议 |
| 多语言完整字典 | 保留 Localization 通路与回退；完整翻译表后补 |
| 编辑器工具（数据表 Excel 导出等） | 上游 Editor 脚本不移植；数据表以仓库内 TSV 为准 |

---

## 4. 功能需求（Functional Requirements）

### 4.1 启动与流程

| ID | 需求 | 状态 |
|---|---|---|
| F-PROC-01 | 自动加载 `BaseComponent` + `GameEntry`，装配 Shefu L2 组件 | Done |
| F-PROC-02 | 流程链：Launch → Splash → Preload → (ChangeScene) → Menu / Level | Done |
| F-PROC-03 | Preload 同步加载配置与全部数据表，并装配 UI/Sound 组 | Done |
| F-PROC-04 | ChangeScene 按 `DRScene` 切换 Godot 场景并进入 Menu 或 Level | Done |
| F-PROC-05 | 热更完整链：CheckVersion → UpdateVersion → VerifyResources → CheckResources → UpdateResources（Updatable 模式） | Done |
| F-PROC-06 | Updatable 为 opt-in：编辑器 / `--path .` 运行默认 Package（不联网）；`-- --hot-update` 启用热更链；`UIDownloadForm`/`UIUpdateResourceForm` 在热更中实时驱动进度 | Done |
| F-PROC-07 | 更新工具链：`tools/build_update_server.py`（GFU/GFR 版本清单 + CRC32/gzip 分包 + 本地 HTTP 服务 + selftest）、`tools/hot_update_e2e.sh` 端到端验证 | Done |
| F-PROC-08 | 资源组按需下载：`resource_groups.json` 组映射（组 0 基础 + 组 1–5 关卡场景）；`build_update_server.py --group-map` 产出 GFU resourceGroups 段；关卡卡片 `GetResourceGroup`/`UpdateResources(group)` 触发按需下载；`GroupDownloadProbe` 运行期探针 | Done（`subpackage_e2e.sh` / `subpackage_runtime_e2e.sh` 实跑 PASS） |
| F-PROC-09 | 边下玩（UpdatableWhilePlaying）：`-- --while-playing` 装配 `ResourceMode=UpdatableWhilePlaying`，未就绪资源不阻塞加载；L2 新增 `ResourceComponent.HasResourceGroup`、`SetUpdatableWhilePlayingMode`（ADR-0009 Plan A / TASKS #9）；`build_release.sh` 发布脚本 | Done（`while_playing_e2e.sh` 实跑 PASS） |

### 4.2 数据与配置

| ID | 需求 | 状态 |
|---|---|---|
| F-DATA-01 | 19 张数据表以 TSV 入库，运行时 `ParseData` 加载 | Done |
| F-DATA-02 | `DR*` 行类与表头字段 1:1 | Done |
| F-DATA-03 | 自定义 `Data*` 门面（DataUI/DataTower/DataEnemy/…）聚合表数据 | Done |
| F-DATA-04 | Unity `Assets/...` 路径经 `AssetPathUtility` 映射为 Godot `GameMain/...` | Done |
| F-DATA-05 | `DefaultConfig`：Game.Id、Scene.Menu、Player.HP、星级阈值 | Done |

### 4.3 关卡与玩法

| ID | 需求 | 状态 |
|---|---|---|
| F-LVL-01 | 5 个关卡场景：路径点、放置网格、基地、相机 | Done（占位几何） |
| F-LVL-02 | 放置区可射线检测（Placement 物理层），支持 2×2 / 3×3 塔占位 | Done |
| F-LVL-03 | 波次按 `DRWave`/`DRWaveElement` 顺序刷怪 | Done（已修复 ProcessWave 队列顺序 bug） |
| F-LVL-04 | 敌人沿路径点顺序移动；到达基地扣 HP | Done |
| F-LVL-05 | 建塔预览：跟随光标、可放置着色、能量校验、确认建造 | Done |
| F-LVL-06 | 升级 / 出售塔；能量不足禁用 | Done |
| F-LVL-07 | 击杀得能量；能量塔产能；EMP 减速 | Done（逻辑 + 音效已接） |
| F-LVL-08 | 胜利：波次清空且基地存活，按血量比例评 1–3 星 | Done |
| F-LVL-09 | 失败：基地 HP ≤ 0 | Done |
| F-LVL-10 | 暂停 / 恢复 / 重开 / 回菜单 | Done |

### 4.4 实体与战斗

| ID | 需求 | 状态 |
|---|---|---|
| F-ENT-01 | 实体经 Shefu `EntityComponent` 按名加载（版本清单 / res 路径） | Done |
| F-ENT-02 | 炮塔 6 类：加农炮 / 火箭 / 激光 / 能量塔 / EMP / 导弹阵列 | Done |
| F-ENT-03 | 敌人 8 类：虫子 / 直升机 / 坦克 / Boss + Super 变体 | Done |
| F-ENT-04 | 直升机可飞、可越过阻挡；地面敌人被挡时可攻击塔 | Done（逻辑） |
| F-ENT-05 | 弹道：直射 / 命中扫描 / 弹道抛物 / 追踪摆动 | Done |
| F-ENT-06 | 目标选择：无碰撞体时回退扫描已加载实体 | Done |
| F-ENT-07 | 血条跟随；死亡特效 | Done |
| F-ENT-08 | 场景根节点脚本为具体 `Entity*` 类（非通用占位脚本） | Done |

### 4.5 UI

| ID | 需求 | 状态 |
|---|---|---|
| F-UI-01 | UI 表单经 `UIComponent` + `DRUIForm`/`DRUIGroup` 打开 | Done |
| F-UI-02 | 主菜单：开始 / 设置 / 退出 | Done |
| F-UI-03 | 选关：列表 + 星级 + 返回 | Done |
| F-UI-04 | 关卡 HUD：HP / 能量 / 波次 / 暂停 / 开波 | Done（含波次进度条 + LevelState 联动） |
| F-UI-05 | 建塔栏：按关卡 `AllowTowers` 生成，能量刷新 | Done（含 build-info 名称/DPS/描述） |
| F-UI-06 | 塔控制面板：升级 / 出售 | Done |
| F-UI-07 | 暂停面板 / 结算面板 | Done |
| F-UI-08 | 设置：音量等写入 Setting | Done（Music/SFX/UI 三路音量 + 语言切换提示） |
| F-UI-09 | 动态 Item（关卡按钮、建塔按钮）可用代码或 `.tscn` 构造 | Done |
| F-UI-10 | 主要表单 `.tscn` 含布局节点（非空壳） | Done（主菜单/选关/HUD/塔控/结算/暂停/设置/建塔栏/遮罩） |

### 4.6 音频

| ID | 需求 | 状态 |
|---|---|---|
| F-AUD-01 | BGM / SFX 经 Sound 组件与数据表播放 | Done |
| F-AUD-02 | 当前为静音占位 wav；路径与数据表一致可替换 | Done（已替换为原版 49 个真实音频） |
| F-AUD-03 | 战斗音效接线：塔开火 / 敌亡 / EMP / 产能 / 基地受击 / 升级出售 | Done |
| F-AUD-04 | 死亡音效随爆炸实体播放；启动恢复 Music/SFX/UI 音量 | Done |

---

## 5. 非功能需求

| ID | 需求 | 说明 |
|---|---|---|
| NF-01 | 语言 | 全部 C#；L1 不依赖 Godot |
| NF-02 | 构建 | `dotnet build` 0 error；Godot 4.8-dev Mono |
| NF-03 | 冒烟 | headless 可启动至菜单且无致命异常 |
| NF-04 | 可替换资源 | 实体/UI/音频路径由数据表 + AssetUtility 唯一决定 |
| NF-05 | 提交粒度 | 每事一行、可审阅 |
| NF-06 | 框架边界 | 不改 Shefu L1/L2 语义；必要时在 L3 适配 |

---

## 6. 架构与关键决策

| ID | 决策 | 说明 |
|---|---|---|
| D-A1 | 三层：Shefu L1/L2 vendored + 本仓库 L3 | 与 Shefu StarForce Demo 同构 |
| D-A2 | 资源名 = 项目相对路径（ADR-0005） | `GameMain/Entities/X.tscn` |
| D-A3 | Unity 路径映射集中在 `AssetPathUtility` | 唯一改点 |
| D-A4 | UI：场景根 `GameUIForm` + 子节点 `UIFormLogic` | 对齐 Shefu UIFormHelper |
| D-A5 | 实体：场景根为具体 `Entity*` 脚本 | 对齐 Shefu DefaultEntityHelper |
| D-A6 | 占位几何 + 静音音频 | 先跑通逻辑，后换皮 |
| D-A7 | 热更 Plan A（完整 Updatable 模式） | 复活 L1 版本清单/检查/更新/校验/应用管线，经 L2 ResourceComponent 暴露；文本资源逐资源 `.dat` + `user://` 覆写，二进制美术走 PCK 分片；默认仍 Package 模式 |
| D-A8 | 无碰撞时 Targetter 回退实体扫描 | 降低占位资源对玩法的阻塞 |
| D-A9 | 引擎跟随 Godot 4.8-dev（当前 4.8.dev7.mono） | 2026-10-10 起工程改用 4.8-dev7 打开：`project.godot` features 升 "4.8"，`TowerDefense.csproj` 由编辑器重生成（`Godot.NET.Sdk/4.8.0-dev.7`，csproj 已 gitignore）。只维护最新版 |

---

## 7. 里程碑与当前状态

| 里程碑 | 内容 | 状态 |
|---|---|---|
| M0 | Git + 工程骨架 + Shefu vendored | Done |
| M1 | 数据表 / 配置 / DR* / Data 门面 | Done |
| M2 | 流程链 + GameEntry 组件装配 | Done |
| M3 | 实体 / 塔 / 敌人 / FSM / 弹道 | Done |
| M4 | 关卡控制 + 放置 + 波次 + 胜负 | Done |
| M5 | UI 全套表单 + Item | Done |
| M6 | Level1–5 场景 + 占位音频 | Done |
| M7 | 编辑器端到端玩测与手感调优 | **进行中**（波次 bug、鼠标边沿、HUD 进度条、相机阻尼/弹性缩放/俯仰混合） |
| M8 | 真实美术 / 音频导入 | **Done**：49 音频 + 46 GLB（塔/敌/基地/弹/关卡环境+碰撞）+ UI/粒子/材质贴图 + Roboto 字体；关卡场景已挂 Environment |
| M9 | UI 布局场景（替代代码建控件） | **部分完成**（主要表单已写入布局节点；GetOrAdd 仍作兜底） |
| M10 | 热更新与分包（Plan A + 工具链 + 端到端） | **Done**：CheckVersion→UpdateVersion→Verify→Check→UpdateResources 全链 headless 验证；19 项清单中仅 1 项变更被选择性下载；`user://` 覆写生效（`tools/hot_update_e2e.sh` PASS） |

**冒烟基线（headless）**：Procedure 启动 → Preload 加载表 → Menu 场景 → `UIMainMenuForm` 打开 → Menu BGM 加载成功。

---

## 8. 验收标准（Definition of Done）

在 Godot 4.8-dev Mono 编辑器中：

1. F5 启动进入主菜单，无红字异常。
2. Start → 选关 → Level1 进入关卡场景。
3. 底部出现可用炮塔；点击进入放置预览；在网格上可放置；能量正确扣除。
4. 点击 Start Wave 后敌人沿路径移动；塔自动索敌攻击；敌人死亡加能量。
5. 敌人抵达基地扣 HP；HP 归零失败结算。
6. 清空波次且基地存活 → 胜利结算与星级。
7. 暂停 / 恢复 / 重开 / 回菜单可用。
8. `dotnet build` 0 error；资源清单与 `res://` 路径一致。
9. 热更：`tools/hot_update_e2e.sh` PASS（本地更新服务器 + headless `-- --hot-update` 运行，变更资源下载到 `user://` 并被 Preload 优先读取）。

---

## 9. 参考

- 上游 Demo：`https://github.com/DrFlower/TowerDefense-GameFramework-Demo`
- GameFramework：`https://github.com/EllanJiang/GameFramework`
- Shefu 本机路径：`/Users/young40/Work/Godot/Shefu`（`docs/`、`MODULES.md`、ADR）
- 本仓库 README：运行方式与目录结构

---

## 10. 变更记录

| 日期 | 变更 |
|---|---|
| 2026-09-16 | 初版：目标、范围、功能需求、里程碑、验收标准 |
| 2026-09-16 | 补齐：Wave 顺序 bug、本地化字典、战斗 SFX、鼠标边沿检测、HUD 进度条、主要 UI 布局场景；修复 Menu.tscn Rotator 路径 |
| 2026-09-16 | 高价值打磨：HUD LevelState 联动、建塔信息栏、Item 能量色/关卡描述、三路音量+语言提示、相机阻尼/弹性缩放、移除 Placeholder 死代码 |
| 2026-09-16 | EntityDataFollower 死亡音效定位；Preload 恢复已保存音量 |
| 2026-09-16 | 场景切换 remove_child 冲突修复；LocalizeText 挂到主要 UI 标题节点 |
| 2026-09-17 | 从上游 sparse-checkout 导入 49 个真实音频，替换全部静音占位 |
| 2026-09-17 | Blender 转换 36 个塔/敌/基地/弹 GLB；38 个实体场景改挂真实网格；修正 GetUISoundAsset 路径 |
| 2026-09-17 | 完整拉取上游资源：关卡环境 GLB×10、UI/粒子/材质贴图、字体；Level1–5 挂 Environment |
| 2026-09-17 | GLB 绑 albedo；建塔图标/Roboto 字体；Super 敌人橙色网格 |
| 2026-09-17 | 关卡环境按 path/placement 自动对齐；放置格 PlacementTile；粒子贴图；星星/暂停/设置图标 |
| 2026-09-17 | 可玩性修复：PlacementArea 类名、ChangeScene 等待就绪、流程离开时关 UI、Item userData、抛物弹道、相机避让 GUI；Level1 冒烟通过 |
| 2026-09-17 | UI 渲染修复：UIGroupHelper→CanvasLayer；PackedScene 打开用真实 ResourcePath；主菜单加底板；冒烟确认 HUD/建塔栏可见 |
| 2026-09-18 | 画面对标 Unity：默认中文、菜单浅色底板+塔展示、选关卡片、关卡 HUD 芯片+橙色开始、关卡天空/光照 |
| 2026-09-24 | MCP 双端对标（详见 PARITY.md）：修复波次数据加载顺序（DataWave 先于 DataLevel，敌人此前不会刷出）、Wave FinishWaitTime 语义；Level1 空间全面映射 Unity 坐标并启用环境 GLB；HUD/菜单/选关/建塔栏 Unity 化；关闭调试器 overlay |
| 2026-09-26 | 移植署名：本次移植由 MiMo Desktop 与 Loomy 协作完成；Loomy 完成的工作更多（分配到的额度更多） |
| 2026-09-28 | Menu 复检修正（PARITY §2.26）：相机俯仰改用 Unity 四元数真值 31.80°（euler hint 过期致右塔出画无阴影）；炮塔枢轴下移 2.24 修复 GLB/FBX pivot 差异悬浮；粒子密度对齐 Unity（6/3/3/1 + 0.1s 突发 + 贴壳发射）；depth fog 拟合 Exp2 消除远景「遮罩感」（全采样点 Δ≤9）；ScreenshotDriver 离屏停靠锁 1920×1080 |
| 2026-09-28 | K3 敌人血条移植（PARITY §2.27）：Unity 双层血条（绿锚右/红锚左半透明/unshaded 双面/受伤才显示/懒加载实体）；24 个实体场景加 HealthBar 挂点；修复敌人模型缺 Visuals 缩放（此前约 3 倍大）；HpBarDemoCapture 验收驱动；新发现 K9（L1 环境色调未标定）待办 |
| 2026-09-28 | K9 L1 环境色调校准（PARITY §2.28）：环境/路面按 Level01_*.mat 原值覆写（10 子网格 override），光照四元数换算（俯角 42° 暖光 1.45），低环境光 0.09 linear；剔除 UI 后场景分位数与 Unity 对齐（mean 91 vs 98）；修复过程沉淀 §7.16（Gamma 输出不编码 + 勿双重提亮 + 剔 UI 统计） |
| 2026-09-28 | L2 光照与环境复查（PARITY §2.29）：冷蓝掠射光（俯角 15.7°）四元数换算 + 能量 1.45，环境/路面按 Level02_*.mat 原值覆写（8 子网格），环境光按 Skybox 强度比缩放；无 L2 基准图，数据级校准；K7 全闭环 |
| 2026-09-28 | K3 尾声：敌人死亡爆炸特效移植（PARITY §2.31）——Small/Big 各 6 套 GPUParticles3D 按 prefab 参数对齐（Flash/Flare/Smoke/Sparks/Fire/Trail），DeadEffectOffset 挂接（buggy +0.5y / tank+boss +1.5y），受击反馈确认为 Unity 无闪白；death-demo 驱动逐帧验收 |
| 2026-09-28 | L3/L4/L5 光照复核（PARITY §2.30）：calc_light.py 直接法复核方向与 §2.19 结果精确一致；能量对齐 1.45（+12% 线性补偿，同 L1/L2 惯例）；修复重复键插入问题；三关冒烟通过 |
| 2026-10-06 | 热更新 Plan A 全链打通（解除 D-A7 Skip 记录）：复活 Updatable 模式链 CheckVersion→UpdateVersion→VerifyResources→CheckResources→UpdateResources，`-- --hot-update` opt-in，编辑器/Package 默认行为不变；`ProcedureUpdateResources` 驱动 `UIDownloadForm` 实时进度；新增 `tools/build_update_server.py`（GFU/GFR 二进制版本清单、CRC32+gzip 分包、Version.txt、本地 HTTP 服务、selftest 回环）与 `tools/hot_update_e2e.sh`（非破坏性端到端：基线 GFR → 服务器包仅改 Level.txt → 选择性下载 1/19 → `user://` 覆写验证 PASS）；二进制美术维持 PCK 分片通道（ADR-0009 v1）；导出 pck 内逐资源读取列为已知边界（§3.2） |
| 2026-10-07 | L2 Unity 运行基准图补截（PARITY §2.32）：Unity MCP 驱动原版工程 Play → Level Select 第 2 卡片 → ScreenCapture，画面与 §2.29 掠射冷光数据级校准视觉互证；L3/L4/L5 基准图从 Unity 工程 Assets/Screenshots 原样归档进 docs/shots（§2.21 当时未入库）；至此 L1–L5 全部具备运行基准图 |
| 2026-10-07 | L1–L5 首轮并排视觉验收（PARITY §2.33）：新增 tools/compare_tone.py（横条 UI 剔除 + 分位数签名 + 并排拼图）；量化 L1 PASS（Δmean -3.9），L2/L4 FAIL（取景不一致 + 死黑阴影）、L3/L5 边缘（网格不可见 + 高光缺失）；新增待办 K10（L2/L4 取景）/K11（L3/L4/L5 放置网格渲染）/K12（L2/L4 阴影标定）；并排拼图 compare_level1~5_side.png 入库 |
| 2026-10-09 | K11 修复（PARITY §2.34）：Unity 场景 dump 权威 Grid/SinglePlacement 数据（原点=第一格中心语义 + dims/gridSize），中心补偿后按映射重摆 L3/L4/L5 共 34 个 Area（补齐漏摆的 11 个 SinglePlacement 六边形单塔位）；PlacementArea 新增 TileTexturePath/UnshadedTile 导出；新增 tools/check_grid_depth.gd（raycast 沉埋/悬空诊断）与 tools/fix_grids_l345.py；三关网格全部可见，冒烟通过（LESSONS §7.18） |
| 2026-10-09 | K8 能量塔粒子特效深度对标（PARITY §2.35）：解析 Menu.unity + EnergyPylon_Level1/2/3.prefab 定位 9 项根因；新建 GameMain/Entities/Pfx 共享资源与 EnergyPylonPfx_Base/Pfx/MenuEnergyPylonPfx 三级继承场景；L1/L2/L3 战斗塔挂接并按 Unity 挂点（y=1.705/2.287/2.796、Rx=-90°）对齐；IntervalParticleSystemPlayer 支持手动 Trigger 与级联重启（等价 Play(withChildren=true)），pivot quad 运行时由 QuadMesh 数组构建；产出周期改数据驱动 1/EnergyRaiseRate（此前硬编码 1s，特效闪得快 5~10 倍）。⚠️ 实机反射复核推翻其中两条规格：Unity 发射体是 **Hemisphere** 而非 Sphere、Glow `maxNumParticles=1` 而非 10 颗——待修 |
| 2026-10-10 | 引擎切到 Godot 4.8-dev7-mono（D-A9）：`project.godot` features 4.7→4.8，csproj 重生成为 `Godot.NET.Sdk/4.8.0-dev.7`；`dotnet build` 0 error、4.8 headless `--smoke-level=1` 通过（[Smoke] OK）；README / REQUIREMENTS / GODOT-MCP / PARITY §4 的编辑器路径与版本表述同步更新 |
| 2026-12-06 | 资源组按需下载移植（hotupdate-subpackage 分支，对标 Unity ItemLevelSelectionButton）：`resource_groups.json` 组映射（组 0 基础 + 组 1–5 关卡场景）；`build_update_server.py` 新增 `--group-map`（GFU 产出 resourceGroups 段）；关卡卡片接 `GetResourceGroup`/`UpdateResources(group)` 按需下载；`GroupDownloadProbe` 运行期探针；新增 `tools/subpackage_e2e.sh`（离线清单验证）与 `tools/subpackage_runtime_e2e.sh`（运行期对标） |
| 2026-12-07 | 边下玩模式 + 发布工具链：框架侧 L2 `ResourceComponent.HasResourceGroup`（Shefu submodule 47b1472）、`SetUpdatableWhilePlayingMode`（2e3fb8b，模式标志 bool→`ResourceMode?`，ADR-0009 Plan A / TASKS #9）；demo 侧 `HotUpdateSettings` 与 `--while-playing` 启动参数、`build_release.sh` 发布脚本、project.godot 导出配置；addons 清单检查器加资源组节（570aecf）；三个 e2e 脚本实跑全部 PASS（Godot 4.8-rc1-mono headless + 本地 HTTP 回环） |
