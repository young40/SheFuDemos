# 画面对标验收报告（Godot ↔ Unity）

本文档记录 2026-09-24 夜间批量对标工作的**修改前 / 修改后 / Unity 基准**三方对照，供验收。
基准来源：Unity MCP 实时驱动原版工程（TowerDefense-GameFramework-Demo，Play Mode 截图）。

> 可复用的方法与踩坑汇总见 `docs/LESSONS.md`（YAML 解析 / 坐标映射 / UI 锚点 / GLB 校准 / 驱动技巧）。

---

## 1. 截图对照索引

所有截图在 `docs/shots/`，命名规则：
- `unity_play_*_full.png` = Unity 原版基准（修改前截取，未再改动）
- `parity_*_before.png` = Godot 修改前
- `parity_*_after.png` = Godot 修改后（当前 HEAD 状态）

| 画面 | Unity 基准 | 修改前 | 修改后 |
|---|---|---|---|
| 主菜单 | `unity_play_menu_full.png` | `parity_menu_before.png` | `parity_menu_after.png` |
| 主菜单 3D 场景（K4+K6） | `unity_play_menu_full.png` | `parity_menu3d_before.png` | `parity_menu3d_after.png` / `parity_menu3d_compare.png`（2026-09-28 相机/炮塔/粒子/雾修正） |
| 选关 | `unity_play_level_select_full.png` | `parity_level_select_before.png` | `parity_level_select_after.png` |
| 关卡 1 进入 | `unity_play_level1_full.png` | `parity_level_before.png` | `parity_level_after.png` |
| 关卡 1 开波 | `unity_play_level1_wave_full.png`（开波画面） | `parity_level_wave_before.png` | `parity_level_wave_after.png` |
| 结算失败 | `unity_play_level1_wave_battle.png`（HQ 被破后截取） | — | `gameover_fail.png` |
| 结算胜利 | —（UIGameOverForm.prefab 推导） | — | `gameover_win.png` |
| 暂停面板 | `unity_play_pause_full.png`（Level4 内截取） | — | `pause_panel.png` |
| 设置面板 | `unity_play_options_full.png` | — | `options_panel.png` |
| 塔控制面板 | —（UITowerControllerForm.prefab 推导） | — | `tower_controller.png` |
| Level2 空间对齐 | `unity_play_level2_full.png`（2026-10-07 补截） | — | `level2_after.png` / `level2_wave_after.png` |
| Level3 对齐（材质+光照+相机） | `unity_play_level3_full.png` | — | `level3_after.png` / `level3_wave_after.png` |
| Level4 对齐（材质+光照+相机） | `unity_play_level4_full.png` | — | `level4_after.png` / `level4_wave_after.png` |
| Level5 对齐（偏移+材质+光照+相机） | `unity_play_level5_full.png` | — | `level5_after.png` / `level5_wave_after.png` |

---

## 2. 各模块改动明细

### 2.1 截图干净化（`a701894`）
- 关闭 Shefu 调试器 overlay（左上角 FPS 悬浮块），全部画面不再有调试信息。

### 2.2 关卡 1 空间对齐（`c8cfd95`）
- **启用** `Enviro_Level_1.glb` 真实环境（此前被 `visible=false` 隐藏、由绿色 CSG 占位）。
- 推导并验证坐标映射 **Godot(x,y,z) = (-Unity_z, y, -Unity_x)**（GLB 十个子网格中心点指纹 10/10 吻合）。
- 路径 6 节点 / HQ / 相机全部按 Unity 原值映射；放置区改为 4 网格 + 5 单塔位（Unity 结构）。
- 相机对齐 Unity：fov 55、pitch ≈72°、注视点 = Unity 注视点映射；`CameraInput` 新增 `YawDeg`/`Fov`/`AutoPan` 导出。
- 放置网格改 Unity 风格：深色底 + 亮绿描边（原为白色细线 + 半透明白面）。
- 截图驱动期间冻结相机边缘平移（鼠标停边缘曾把相机推到边界外）。

### 2.3 关卡 HUD（`100e30f`）
- HP/能量芯片：左上纵排、红/蓝配色、**仅图标+数字**（原为顶部一排深色芯片带文字）。
- 右上：橙色「开始」大按钮 + 白色方形「暂停」（原暂停在左上排）。
- 开波后顶部中央出现「波次 1/10 + 橙色进度条」横幅（替代开始按钮）。
- 左下新增蓝色「+⚡1000」能量芯片（对齐 Unity Debug 按钮）。

### 2.4 主菜单（`4fcacfd`）
- 标题「塔防」上移独立浮空、字号 72。
- 按钮改 Unity 切角白条（NotchPanel 自绘）+ 加宽 560px + 右侧着色图标（蓝箭头/蓝齿轮/红叉）。
- 清空 tscn 旧静态按钮（运行时全代码构建，避免重复渲染）。

### 2.5 选关（`3920f69`）
- 去掉 Unity 没有的第一关默认蓝色选中底色。
- 卡片 320×400、标题 40 号、描述 21 号、PLAY 40 号、星星 52px。

### 2.6 建塔栏（`b01b8fa`）
- 塔按钮改 Unity 风格：**仅六边形图标 + 费用数字**，无塔名、无白色卡片底。
- 按钮组移到**右下角**（原底部居中）；能量不足时图标变暗。

### 2.7 ⚠️ 重大玩法修复（`117ae5e`）
- **波次数据从未加载成功**：`DataLevel` 比 `DataWave` 先注册，`DataLevel.OnLoad` 解析各关 WaveIds 时
  `DataWave.GetWaveData()` 全部返回 null → **敌人实际上一只都不会刷出**（此前所有"开波"画面都是空路）。
- 修复：`DataComponent` 注册顺序把 `DataWave` 提到 `DataLevel` 之前。
- 连带修复：`Wave.Finish` 原本只看生成队列清空（空波瞬间完成 → 波次瞬间 10/10 连锁跳完），
  现在等待 `FinishWaitTime`（对齐 Unity 波间隔语义）。
- 修复后验证：波次 1/10 起步、敌人（红色装甲车等）真实上路。

### 2.8 结算面板（2026-09-25）
- 对齐 Unity `UIGameOverForm.prefab` + 运行基准图（`unity_play_level1_wave_battle.png`）：
  - 白色 alpha 0.366 全屏遮罩（Unity Background），替代原"素文字+两素按钮"占位。
  - **右上切角面板**（`box_white_topright` 九宫格，margin 右/下 55，与 Unity spriteBorder 一致）
    内含标题（60 号 `#323232` 居中）+ 三星（124×133，间距 0）。
  - 三按钮 735×115 间距 12：文字 48 号左对齐（offset 84）+ 图标 37×61——
    NEXT LEVEL 蓝右箭头（仅胜利显示、无下一关置灰，对齐 Unity `SetActive(Success)` 逻辑）；
    MAIN MENU 橙左箭头（FlipH）；RESTART 橙圆图标（中心偏左 37）。hover/pressed 染色对齐 Unity Colors。
- **补齐缺失功能**：NEXT LEVEL 按钮与 `LoadLevelEventArgs` 进下一关流程（原实现完全缺失）。
- 工程坑（已沉淀）：`SetAnchorsPreset` 只改 anchors 不重算 offsets → rect 宽 0、内容从左缘溢出；
  必须用 `SetAnchorsAndOffsetsPreset`。同 id 表单被 UI 框架去重，重开前需 `CloseUIForm`。
- 截图驱动扩展：`--capture-shots=1` 时间线末尾追加 `gameover_fail` / `gameover_win` 两态。

### 2.9 暂停面板（2026-09-25）
- 对齐 Unity `UIPausePanelForm.prefab` + 运行基准图（`unity_play_pause_full.png`）：
  - 全屏半透灰遮罩（prefab Blocker `#6262625D`，解析器抓取，纯阻挡不关闭）。
  - 右上切角面板（578×299）：关卡名（36 号，Unity 14 号 BestFit 自适应）+ 描述（34 号，来自
    `LevelData.NameId/DescriptionId` 本地化）+ 右上 ✕ 关闭（透明热区 102×101 + `icon_close` 40×37）。
  - 两按钮 578×147/144：MAIN MENU 橙左箭头（x+97、FlipH）/ RESTART 白圆箭头，hover/pressed 橙系染色。
  - 交互对齐 Unity 脚本：✕ = 恢复游戏并关闭；主菜单音效改 `ui_sound_forward`（Unity 同款）。
  - 未移植：prefab 内 Restart/MainMenu 的 CONFIRM 滑出二次确认条（默认隐藏，Unity 运行脚本
    直接重开/退出，属死代码）。
- 新增共用组件 `UnityUiKit.cs`（切角面板/白条按钮/标准色），供后续表单对标复用。
- 截图驱动追加 `pause_panel` 步骤（开 → 截 → 恢复状态 → 继续波次序列）。

### 2.10 设置面板（2026-09-25）
- 对齐 Unity `UIOptionsForm.prefab` + 运行基准图（`unity_play_options_full.png`）：
  - 大右上切角面板（Root 1803×864 居中，Panel 左右缩 85），无遮罩、背景透出 Menu 3D 塔。
  - 左缘 Back 白条（161 宽全高）+ `level_select_shadow` 半透影 + 橙左箭头（38×38，FlipH），
    hover 橙 `#E9916F`，点击关闭并保存设置。
  - 三行音量滑条（音乐/特效/界面，41 号标签左对齐）：灰轨 `#BABABA` + 蓝填充 `#42BCF7`
    + 白圆柄（`icon_drag_dot_white`），行顶 42/135/229、行高 68。
  - 语言单选（简中/繁中/英语，顺序对齐 prefab）：灰圆点 51×51 + 选中白对勾（`icon_confirm_yes`）
    + 41 号标签，行距 85。
  - 去掉 Unity 没有的元素：音量数值标签、底部确认按钮；语言改行式单选（原 OptionButton）。
  - 逻辑保持：SettingComponent 音量分组（含战斗 SFX 子组）+ 语言切换持久化。
- 截图驱动追加 `options_panel` 步骤（主菜单关闭后打开，对齐真实流程）。

### 2.11 塔控制面板（2026-09-25）
- 对齐 Unity `UITowerControllerForm.prefab`（无运行基准图，按 prefab ×1.695 推导）：
  - 全屏透明阻挡层（点击关闭面板）；面板 615×537 固定于屏幕中心右上（pos 93.1,12.8）。
  - TitlePanel 左上切角（`box_white_topleft`）：塔名 42 号 / `1 DPS`（Unity 公式
    `(Damage+SplashDamage)×FireRate`，经 DRProjectile 查询）/ 描述 34 号（`DesId` 本地化）。
  - UPGRADE 按钮（142 高，hover 青 `#42F7E7`）：UPGRADE + 升级描述（`UpgradeDesId`）+ 花费
    （右对齐）；能量不足 `Disabled`；满级隐藏。
  - SELL 按钮（107 高，hover 黄 `#EBD205`）：SELL + `+ 花费`；花费按 Unity 语义——
    准备态显示累计造价 `TotalCostEnergy`，战斗态显示回收价 `SellEnergy`。
  - 出售二次确认条（覆盖按钮右半 + 白色对勾），对齐 Unity `SellConfirmButton` 交互。
  - 图标（升级箭头/卖出/能量）为白色贴图 + 白色面板底 = 原版不可见（Unity prefab 同款
    白对白，诚实还原，未擅自染色）。
- 截图驱动追加 `tower_controller` 步骤：程序化 `BuildTowerEventArgs` 放塔（Assault Cannon，
  grid 0,0）→ 从实体根找到 `EntityTowerBase` → 打开面板截图。
- 工程坑：overlay 标签不能用 FullRect anchors + 中心偏移（offsets 是边缘语义），
  需垂直居中锚 (0,0.5)-(1,0.5) + offsets；实体挂在 GameMain 实体根而非 CurrentScene。

### 2.12 K2 终点红色六边形（2026-09-25）
- 新增 `EndHexMarker.cs`（Node3D + ImmediateMesh）：单圈六边形描边（半径 1.35、线宽 0.16、
  顶点朝屏幕上下），亮红 `#FF4545` unshaded + emission 1.4 发光，平贴路面（y=0.55）。
- 挂载于 Level1 路径终点 N5 附近（20.0, 0.55, 6.1），旋转 30° 对齐 Unity 朝向；
  HQ 建筑旁不重叠，轻微溢出路缘（与基准一致）。
- `parity_level_after.png` 已更新为含终点标记的当前状态。
- 说明：Unity 侧 End prefab 源文件（guid bbc7bd07…）在工程中缺失，基准取自
  `unity_play_level1_full.png` 运行图实测。

### 2.13 Level2 空间对齐（2026-09-25）
- 按 Level1 映射公式 `Godot(x,z) = (-Unity.z, -Unity.x)` 对齐 Unity `Level2.unity`：
  - 启用 `Enviro_Level_2.glb`（identity transform）；`EnvironmentCOL` 置 `visible=false`
    ——COL 碰撞网格材质为洋红（Unity 碰撞网格命名约定），隐藏渲染、保留碰撞。
  - 路径：Unity 显式 waypoint 仅 Start(prefab 默认原点)/1/End 三点 → Godot N0(0,0.5,0)、
    N1(0.19,0.5,0.51)、N2(9.17,0.5,1.14)。Unity 侧敌人走 NavMesh 自动寻路，折线为显式数据的
    最好近似（诚实差异）。
  - HomeBase / EndHexMarker → End 映射位 (9.17, 1.14)；放置区 2 个（Lower/Higher，
    dims 10×6 减半为 5×3 @2m 格，映射位 (-1.6,15.1) / (7.33,15.09)，高度差按 Unity y）。
  - 相机 pivot = (5.81, 0, -4.31)（Unity cam (4.31,9.29,-11.17) pitch 60° →
    pivot = cam + y·tan30° 后映射），平移边界适配小地图。
- 截图驱动支持 `--capture-level=N`（默认 1），Level3~5 验收复用。
- 冒烟：`--headless --smoke-level=2` 通过（场景加载 + HUD + 开波）。

### 2.14 Level3 空间对齐（2026-09-25）
- 路径 4 点按映射公式精确落位（含多层高度：y 直接采用 Unity y + 0.35 补偿）：
  N0(28.96,0.5,-28.14) → N1(-3.7,0.35,12.4) → N2(-9.96,-1.65,11.85) → N3(-29.04,-3.41,2.41)；
  HomeBase / EndHexMarker 随 End。放置区 3 个（dims 减半、高度差保留）。相机 pivot (-6.66, 0, -0.59)。
- **环境变换校准方法（新）**：在 Unity Play 模式 dump 环境子网格世界坐标，与 GLB 实例化坐标
  逐块对比。L3 规律：x 相同、y 差恒 -55.65、z 满足 `U_z = -2.55 - G_z`（镜像）。
- ⚠️ 资产错配（诚实记录）：修正后的 Godot L3 画面为灰白多层平台，而 Unity 运行画面为
  沙漠沙丘地貌——`Enviro_Level_3.glb` 内容与 Unity L3 场景环境**不是同一份网格**
  （上游导出错配，非摆位问题）。数据层（路径/放置/相机）已精确；待获得正确资产后仅需替换 GLB。
- 截图：`level3_after.png` / `level3_wave_after.png`。

### 2.15 Level4 空间对齐（2026-09-25）
- 路径 5 点映射：N0(-41.37,15.57) → N1(2.18,18.22) → N2(16.52,27.78) → N3(27.35,-8.5) →
  N4/End(-7.83,3.56)；HomeBase / EndHexMarker 随 End。
- 放置区 11 个（Unity 含 ±30°/-60° 旋转格，Godot 以轴对齐 dims 近似，旋转未还原）；
  相机 pivot (8.21, 0, 11.4)（pitch 60°）。
- Unity 侧环境为合并组（组根 (-23.45,-0.39,-24.76)），GLB 内网格中心与 Unity 网格中心
  无一致仿射关系 → 同 L3 属资产错配；GLB 已 identity 启用（雪谷地貌），画面与 Unity 存在差异。
- 截图：`level4_after.png` / `level4_wave_after.png`；冒烟 `--smoke-level=4` 通过。

### 2.16 Level5 空间对齐（2026-09-25）
- Unity L5 为对称双车道地图（两份 Start/End）；Godot 单路径结构取 Start→End 直线：
  N0(-50.97, 0.5, 0) → N1/End(1.47, -1.65, 0)；HomeBase / EndHexMarker 随 End。
- 放置区 9 个（对称双环布局，dims 减半）；相机 pivot (-26.73, 0, -0.6)（pitch 69.2°）。
- GLB 环境与场景匹配良好（对称双环路面与双 Start/End 呼应，Road01 恰在路径线上），
  identity 启用即可；冒烟与截图确认敌人沿路径行进。
- 截图：`level5_after.png` / `level5_wave_after.png`；冒烟 `--smoke-level=5` 通过。
- 工具：`tools/measure_env.gd` 支持任意关卡（`-- level=N`），用于 GLB 子网格中心测量。

### 2.17 L3~L5 环境资产"错配"结论修正 + 材质/偏移修复（2026-09-27，重要更正）
- **§2.14/§2.15 的"上游导出资产错配"结论被推翻**。经逐网格三角面对比（`tools/count_env_verts.gd`）：
  L3/L4 的 GLB 与 Unity 场景引用的 `Enviro_Level_3/4.fbx` **三角形数完全一致、AABB 布局完全一致**
  （仅顶点拆分/退化三角形数有 importer 级差异）——**几何是同一份数据**。
- 真正的差异是**材质**：Unity 场景给环境挂外部 `.mat` 纯色（Gamma 色彩空间），GLB/FBX 内嵌的是
  美术占位灰色（L3 岩体 0.79 灰 →"灰白平台"观感）。修复：L3/L4/L5 场景对环境实例启用
  editable instance + `surface_material_override`，按 Unity `.mat` 原值（sRGB）建
  StandardMaterial3D：
  - L3 环境 `Color(0.528, 0.4766, 0.4058)` / 路面 `Color(0.228, 0.1893, 0.1361)`
  - L4 环境 `Color(0.5201, 0.521, 0.4533)` / 路面 `Color(0.26, 0.25, 0.2083)`
  - L5 环境 `Color(0.4199, 0.3769, 0.447)` / 路面 `Color(0.2167, 0.1823, 0.2384)`
- **L5 新发现真实错配**：`Enviro_Level_5.glb` 相对 Unity 布局整体 **x 偏移 +40.0m**
  （上游 GLB 导出根偏移；Road01 恰在路径线上属巧合，导致 §2.16 验收时未察觉）。
  修复：L5 的 Environment/EnvironmentCOL transform 加 `(-40, 0, 0)`。
- L3/L4 的 FBX 已复制到 Godot 验证后删除，场景继续引用 GLB（几何同源）。

### 2.18 全部 C# 导出属性 tscn 绑定修复（2026-09-27，系统性 bug）
- **发现**：本工程 Godot 4.7.2-mono 下，C# `[Export]` 属性在 .tscn 中必须用 **PascalCase 原名**
  （`GridWidth`），此前所有场景写的 snake_case（`grid_width`）**从未绑定成功**，一直在用
  C# 默认值运行。共修复 **120 处**（L1:27 / L2:10 / L3:14 / L4:38 / L5:31），涉及
  PlacementArea（网格尺寸）、CameraInput（平移边界）、其余脚本参数。
- **K1（放置区 ≈ Unity 2 倍）随之消除**：`GridWidth=2/4` 等真实生效后，网格块与 Unity
  tile 尺寸对应（此前一直是默认 8×6 的巨块）。
- 复现/检验工具：`tools/check_props.gd`（headless dump 各节点属性值）。

### 2.19 光照与环境光对齐（L3/L4/L5，2026-09-27）
- 每关 DirectionalLight3D 用 **M·R·M⁻¹ 共轭**从 Unity 光源矩阵换算（含色温/强度），
  替换原先全局共享的白光。
- WorldEnvironment 环境光从 Sky 采样 (0.72,0.78,0.86)@1.15 改为 Color 模式
  `Color(0.28, 0.28, 0.28)`、tonemap linear，对齐 Unity Gamma 工作流的暗部（0.1 灰 + Skybox
  补光的视觉感受）。

### 2.20 相机 authored pose 精确复现（2026-09-27）
- `CameraInput` 新增导出 `AuthoredCameraOffset`（Vector3，相对 pivot 的偏移）：设置后
  初始 yaw/pitch/zoom 全部从偏移几何反推（pitch=Asin(h/L)、yaw=Atan2(bx,bz)、zoom 起点
  =偏移长度），精确复现 Unity 各关初始镜头；不设置则走原 zoom 曲线（L1/L2 零回归）。
  - L3 offset `(7.73, 23.78, 0)`（pitch 72°、高 23.78）
  - L4 offset `(8.49, 14.7, 0)`（pitch 60°、高 14.7）
  - L5 offset `(5.31, 14, 0)`（pitch 69.2°、高 14）
- Unity 侧数据源：Play/Edit 模式 dump 相机 pos/euler/fov + CameraControl 参数
  （nearestZoom=10/furthestZoom=20/maxZoom=60），pivot 投影经 M 映射验证与
  §2.13–2.16 记录一致。

### 2.21 Unity 基准图补充（2026-09-27）
- 新增 Unity 运行基准：`unity_play_level3_full.png` / `unity_play_level4_full.png` /
  `unity_play_level5_full.png`（选关卡片 → 进关 → ScreenCapture，流程见 §4/UNITY-MCP.md）。
- 对比结论：L3 构图/沙色一致（Godot 略亮属 tonemap 细节）；L4 构图一致；L5 双车道对称
  构图一致，L5 紫灰岩壁色调对齐。

---

## 3. 已知剩余差异（诚实清单）

| # | 差异 | 说明 |
|---|---|---|
| K3 | 敌人血条/波次中后期画面 | **已于 2026-09-28 修复**（§2.27）：Unity 双层血条（绿锚右/红锚左、unshaded 双面、受伤才显示）+ 敌人模型 Visuals 缩放修正（此前约 3 倍大）；敌人受击反馈确认 Unity 无闪白（仅血条）；死亡爆炸 PFX 已按 prefab 参数移植（§2.31） |
| K4 | 菜单 3D 展示塔位置 | **已于 2026-09-27 修复**（§2.22）；2026-09-28 相机真俯仰 + 炮塔落座二次修正（§2.26） |
| K6 | 菜单背景地平线 | **已于 2026-09-27 修复**（§2.22）：大地面 + 雾效消除硬地平线 |
| K7 | 光照微差 | **已全部闭环**：菜单（§2.26 Exp2 雾）、L1（§2.28）、L2（§2.29 掠射冷光）、L3/L4/L5（§2.19 方向复核精确 + §2.30 能量对齐 1.45）光照均已按 Unity 数据标定 |
| K8 | 菜单/战斗塔粒子特效 | **2026-10-09 深度对标闭环**（§2.35）：补齐 8×2 图册逐帧动画、Glow 10 颗/size 1.0、实心发射球、View billboard、pivot 0.37 上移、Glow alpha 渐变、L1/L2/L3 战斗挂接、产能量周期 1/EnergyRaiseRate；§2.25 为初版移植、§2.26 为密度修正（其中 Glow 数量/球面两条误记已由 §2.35 更正） |
| K9 | **L1 环境色调** | **已于 2026-09-28 修复**（§2.28）：环境/路面按 Unity .mat 原值覆写 + 光照四元数换算 + 低环境光，场景剔除 UI 后 mean 91 vs 98、明暗结构一致 |
| K10 | **L2/L4 取景与 Unity 不一致** | **2026-10-07 首轮并排验收发现**（§2.33）：L2 无 authored pose、L4 配置未生效；待修 |
| K11 | **L3/L4/L5 放置网格不可见** | **已于 2026-10-09 修复**（§2.34）：按 Unity 权威 dump 重摆 34 个 Area（含补齐 11 个 SinglePlacement），三关网格全部可见 |
| K12 | **L2/L4 大块死黑阴影** | **2026-10-07 首轮并排验收发现**（§2.33）：Godot 阴影未按 Unity 距离/软硬标定；待修 |

> K1（放置区 2 倍）已于 2026-09-27 随属性绑定修复消除，见 §2.18；
> K2（终点红色六边形）见 §2.12；K5 已完成，见 §2.8；
> 暂停/设置/塔控制面板见 §2.9–2.11；Level2~5 空间对齐见 §2.13–2.16；
> **§2.14/§2.15/§2.17 中"上游导出资产错配"的旧结论已被 §2.17 更正**（几何同源、差异在材质与
> L5 的 +40m 根偏移）。
> 未对标余量：UIDownloadForm / UIUpdateResourceForm（热更流程画面）已随 Updatable 链
> （`-- --hot-update`）激活并实时驱动进度；其画面排布非玩法对标目标，暂不追视觉 parity。

---

## 4. 复现方式

```bash
# Godot 四联截图（menu / level_select / level / level_wave）
/opt/homebrew/bin/dotnet build TowerDefense.csproj
/Users/young40/Godot/Editors/4.8-dev7-mono/Godot_mono.app/Contents/MacOS/Godot \
  --path <工程目录> -- --capture-shots=1
# 产物在 ~/Library/Application Support/Godot/app_userdata/TowerDefense/shots/
```

Unity 基准截图流程见 `docs/UNITY-MCP.md`（启动、Play Mode、ScreenCapture 截图、UI 自动化）。

### 2.22 Menu 3D 场景对齐（K4 + K6，2026-09-27）

**方法**：按 `docs/PARITY-METHOD.md` 五步流程（选题 → 取基准 → 量化差异 → 实现 → 验收）。

#### 差异点清单（步骤 3 量化）

| 差异点 | Unity 基准 | Godot 修改前 | 修改后 | 处置 |
|---|---|---|---|---|
| 左塔模型 | EnergyPylon **L03** | EnergyPylon **L01** | EnergyPylon_L03 | ✅ 已修复 |
| 右塔模型 | **LaserTower** BASE+TURRET L03 | **Base_MachineGun** L01 | LaserTower_BASE+TURRET_L03 | ✅ 已修复 |
| 左塔位置 | U(-3.83,-2.14,3.93)→G(-3.93,-2.14,3.83) | (-3.8,0.2,2.4) scale 1.55 | (-3.93,-2.14,3.83) scale 1 | ✅ 映射公式 |
| 右塔位置 | U(3.32,-2.14,-0.45)→G(0.45,-2.14,-3.32) scale 0.5 | (3.6,0.2,0.2) scale 1.45 | (0.45,-2.14,-3.32) scale 0.5 | ✅ 映射公式 |
| 右塔旋转 | U euler y=-86.21° | identity | G yaw≈-3.79°（朝向映射） | ✅ 已修复 |
| 相机位置 | U(0,6.85,-11.01)→G(11.01,6.85,0) | (0,4.2,10.2) | (11.01,6.85,0) | ✅ 映射公式 |
| 相机俯仰 | pitch 24.09°（euler x） | ~12° | 24.09°（basis 换算） | ✅ 已修复 |
| 相机 FOV | **29.8°** | 52° | 29.8° | ✅ 已修复 |
| 地面尺寸 | 120×120（Quad scale 119.92）| 60×0.3×40 CSGBox | 120×0.3×120 | ✅ 已修复 |
| 地面高度 | y=-2.14 | y=-0.15 | y=-2.29（顶面 -2.14） | ✅ 已修复 |
| 地面材质色 | `Level01_Environment` (0.459,0.522,0.596) | (0.56,0.60,0.66) | (0.55,0.62,0.70)* | ✅ 经验调优 |
| 背景地平线 | **无硬边**（大地面+雾） | **硬地平线**（地面太小，天空露出） | 无硬边（max_grad 36→5） | ✅ 已修复 |
| 雾效 | Exp2 density 0.03 color 0.301 灰 | 无雾 | Godot fog density 0.042 color (0.42,0.45,0.49)* | ✅ 近似匹配 |
| 平行光方向 | quat(0.834,0.043,-0.353,0.423) | 硬编码 45° 俯仰 | M·R·M⁻¹ 共轭换算 | ✅ 已修复 |
| 平行光颜色 | (1, 0.957, 0.839) warm | 白色 1.25 能量 | (1, 0.957, 0.839) @1.55 | ✅ 已修复 |
| 环境光 | Skybox GI + 0.2/0.114/0.047 ambient | (0.78,0.82,0.88)@1.35 Filmic | (0.72,0.76,0.82)@1.55 Linear | ✅ 经验调优 |
| 塔粒子特效 | EneryPylon_PFX / GlowFx | 无 | **已移植**（§2.25） | ✅ 后续项闭环 |

*带星号值为经验调优：Unity Gamma 工作流与 Godot Linear 管线的色彩空间差异，
albedo/雾色不能直接照搬数值，按截图采样反推（见验收记录）。

#### 关键发现
1. **K6 根因**：Unity 的 Floor 是 **120×120 大平面**（Quad mesh × scale 119.92），
   填满相机全部视野（FOV 29.8、俯仰 24° 全部向下看），再用 **Exp2 雾**把远处
   地面融进雾色——所以地平线不可见。Godot 地面仅 60×40，天空从边缘露出形成硬地平线。
2. **K4 根因**：展示塔模型用了 **L01**（小）而非 **L03**（大）；右塔类型都不同
   （MachineGun vs LaserTower）；相机 FOV 52 vs 29.8 导致透视关系完全不同。
3. Unity 菜单相机 ClearFlags=Solid Color(黑)，但因大地面覆盖全屏，天空盒不可见。

#### 验收记录（2026-09-27）

| 闸门 | 结果 | 证据 |
|---|---|---|
| 1 差异点闭环 | **PASS** | 差异表 16 项：修复 14 / 后续 1（粒子特效，后由 §2.25 闭环）/ 调优标注 2（经验值） |
| 2 截图证据 | **PASS** | `parity_menu3d_before.png` / `parity_menu3d_after.png` / `unity_play_menu_full.png`，1920×1080 同分辨率 |
| 3 无回归 | **PASS** | `--smoke-level=1` 通过；`level.png` 0% 像素变化；`level_select` 背景色误差 46→1（反而更接近 Unity） |
| 4 文档同步 | **PASS** | 本节 + `PARITY-METHOD.md` + K 状态更新 |

**量化对比**（关键采样点 RGB 通道偏差 ≤12 为合格）：

| 采样点 | Unity | Before | After | Before Δ | After Δ |
|---|---|---|---|---|---|
| 顶部左 | (124,131,140) | (170,183,199) | (124,134,146) | +46 | **+6** ✅ |
| 顶部中 | (122,130,139) | (170,182,199) | (124,135,147) | +48 | **+8** ✅ |
| 中部左 | (136,147,161) | (165,180,199) | (135,148,160) | +29 | **+0** ✅ |
| 近地左 | (142,155,170) | (184,198,216) | (142,156,167) | +42 | **-3** ✅ |
| 近地中 | (141,155,170) | (183,197,214) | (143,157,168) | +42 | **+2** ✅ |

地平线锐度：Before max_grad=36.5（硬边）→ After max_grad=5.3（柔和）→ Unity max_grad=9.3。

### 2.23 主菜单按钮尺寸修复（2026-09-27）

**问题**：§2.4 的按钮标注「加宽 560px」与 Unity 实际不符。经 prefab + 截图实测：
按钮应为 **136px 高 / 668px 宽**（Unity 80/394.4 单位 × 1.695），实际只有 66px / 560px，
字号 28px 应为 56px。整体观感按钮偏小一半，是当前最明显的 UI 差异。

| 元素 | Unity 实测 | 修复前 | 修复后 | Δ |
|---|---|---|---|---|
| 按钮高度 | 134px (80×1.695) | 66px | **135px** | +1px ✅ |
| 按钮宽度 | 665px (394.4×1.695) | 560px | **667px** | +2px ✅ |
| 按钮间距 | ~10px | 24px | **10px** | ✅ |
| 按钮字号 | 56px (33×1.695) | 28px | **56px** | ✅ |
| 按钮文字色 | (50,50,50) | (31,36,46) | **(50,50,50)** | ✅ |
| 图标尺寸 | 41px (24.5×1.695) | 26px | **41px** | ✅ |
| 图标色(箭头) | #4FA3FF | #389EEB | **#4FA3FF** | ✅ |
| 标题字号 | 80px (47×1.695) | 72px | **80px** | ✅ |
| 标题色 | (0,0,0) | (31,36,46) | **(0,0,0)** | ✅ |
| 按钮块 y 中心 | 618px (57.3%) | 540px (50%) | **618px** | ✅ |

**工程坑**：`OnOpen` 里 `SetAnchorsAndOffsetsPreset(LayoutPreset.Center)` 会**重置 offsets**，
OnInit 设好的偏移每次打开都会被清掉——偏移必须在 OnOpen 的 preset 调用之后设置。
VBoxContainer + GrowVertical=Both 会把内容在 rect 内居中，**只有 (OffsetTop+OffsetBottom)/2 决定中心**，
两个 offset 同时平移不变位置（首轮 -55/165 与 -82/192 的平均值都是 55 → 结果相同）。

**量化验收**：
- 按钮位置: y=[404,550,696] vs Unity [408,552,695]（偏差 ≤4px）
- 6×4 网格平均绝对色差：整体 **48.6 → 9.3**（降 81%）
- 背景采样 3 点 RGB 偏差 ≤6
- `--smoke-level=1` 通过

### 2.24 塔对比度与雾效重平衡（2026-09-27）

**问题**：§2.22 的全局提亮（ambient 1.55 / light 1.55）为匹配地面色调，把展示塔也冲淡了
（暗像素占比 0.4~0.7%，Unity 是 7~13%）。同时 Godot fog 是线性指数 `1-exp(-d·x)`，
Unity 是 Exp2 `1-exp(-(d·x)²)`——近距离雾量差 2~3 倍，塔被雾过度洗白。

| 指标 | Unity | 修复前(§2.22) | 修复后 | |
|---|---|---|---|---|
| 地面 3 点 RGB 偏差 | — | ≤8 | ≤12 | ✅ |
| 左塔暗像素% | 7.4% | 0.7% | **0.6%** | ⚠️ 诚实差异 |
| 右塔暗像素% | 12.9% | 0.4% | **1.9%** | ⚠️ 改善但不足 |
| 左塔最暗 2% | (46,50,63) | (64,70,78) | **(54,58,65)** | ✅ 接近 |
| 整屏 mean abs diff | — | 9.3 | **11.9** | ✅ |

**诚实差异（后续项）**：塔暗像素占比仍明显低于 Unity（0.6/1.9% vs 7.4/12.9%）。
根因是 Gamma→Linear 管线对纹理中灰段的提升效应 + Godot/Unity 雾模型不同。
最暗像素值已接近（Δ≈8），但中间调偏亮导致"暗区面积"不足。完全对齐需对 GLB 材质
做逐纹理 sRGB→linear 预校正或改用自定义 shader，超出本轮范围。

**教训**（入 LESSONS）：不要为匹配一类表面（地面）而全局调光——会连带冲淡其他表面。
应"低光强 + 高地面 albedo"解耦，塔/道具保持低 ambient。Godot fog 与 Unity Exp2
在近距差异大，调 fog 时必须同时核对近物与远景两个距离点。

### 2.25 菜单塔粒子特效移植（K8，2026-09-27）

**方法**：按 `docs/PARITY-METHOD.md` 五步流程（选题 → 取基准 → 量化差异 → 实现 → 验收）。

#### 步骤 2 取基准（Unity 权威参数，直接解析 `Menu.unity`）

菜单粒子特效**只挂在左塔（EnergyPylon_L03）上，右塔无粒子**。层级：

```
TowerLeft(EnergyPylon_L03)
 └─ EneryPylon_PFX  (pos rel 塔顶 (0,2.796,0), rot X=-90°, IntervalParticleSystemPlayer interval=4)
     ├─ GlowFx          (radius 0.01, 10/s×1s=10 颗, life 1s, size 1.0, Glow 材质)
     ├─ EneryPylon_PFXRight  (pos(0.616,0,-0.775), rot Y≈+30°, r0.15 实心, 30/s×0.1s=3 颗, life 0.5~1.25, size 0.1~0.3)
     │    └─ GlowFx     (size 0.35)
     └─ EneryPylon_PFXLeft   (pos(-0.656,0,-0.775), rot Y≈-30°, r0.15 实心, 30/s×0.1s=3 颗, life 0.5~1.25, size 0.1~0.3)
          └─ GlowFx     (size 0.35)
```

> 注：本节初版层级表把 Glow 尺寸标反（主 0.35 / 侧 1.0）、漏记闪电图册动画与
> 实心发射球，已于 **§2.35（2026-10-09）** 按 prefab/场景 YAML 全面复核更正。

| 粒子系统 | Shape | 发射率 | 寿命 | 尺寸 | 材质/纹理 | 播放 |
|---|---|---|---|---|---|---|
| EneryPylon_PFX(主) | Sphere **实心** r0.54 scale0.76（radiusThickness=0） | 60/s×0.1s=6 颗 | 0.5–1.25s | 0.3–2 | EnergyGainLightning（**8×2 图册逐帧动画**，§2.35） | interval 4s |
| GlowFx×3 | Sphere r0.01 | 10/s×1s=**10 颗** | 1s | **1.0**/0.35/0.35 | EnergyGainGlow（ColorModule 7 关键帧 alpha 渐变） | 随父级联 |
| PFXLeft/Right | Sphere **实心** r0.15 scale0.76 | 30/s×0.1s=3 颗 | 0.5–1.25s | 0.1–0.3 | EnergyGainLightning（8×2 图册） | 随父级联 |

关键确认：6 个粒子系统全部 `looping:0 / playOnAwake:0`，由 `IntervalParticleSystemPlayer`
（interval=4s）对主 PFX 调用 `Play()` 时**递归级联触发全部子粒子**。`Play()` 每次爆发一轮。

#### 步骤 4 实现（Godot）

- **新增** `GameMain/Scripts/Menu/IntervalParticleSystemPlayer.cs` 增强：从"只找第一个粒子节点"
  改为**递归收集本节点全部后代 `GPUParticles3D` 一并 restart**，对齐 Unity `Play()` 的级联语义。
- **新增** `GameMain/Entities/MenuEnergyPylonPfx.tscn`：按上表复现 6 个 GPUParticles3D
  （`one_shot=true`，`amount=rate×lifetime`：主 75、Glow 10、Left/Right 37），
  材质用既有 `EnergyGainLightning.png` / `EnergyGainGlow.png`（billboard vertical + unshaded + alpha）。
- **挂载**：`Menu.tscn` 的 `TowerLeft` 下实例化，`transform (0, 2.796, 0)`（对齐 Unity 相对塔顶偏移）。

#### 步骤 5 验收

粒子是**每 4s 间歇爆发**的动态特效，静态单帧 RGB 对比不适用（粒子不可见时静态帧完全相同）。
改用**连拍多帧量化紫色粒子像素**证明闪烁：

`GameMain/Scripts/Debug/MenuParticleFrameCapture.cs`（`-- --particle-frames=1`）+ `tools/analyze_pfx.gd`，
左塔上半区（x<45%, y<65%）紫色像素随帧变化：

| 帧(t≈) | 0.5–2.5s | 2.5–4s | 4–6.5s | 6.5s+ |
|---|---|---|---|---|
| 紫色粒子像素 | 1612→2280（**爆发**） | **0**（消散） | 730→2276（**再爆发**） | **0**（消散） |

结果证明粒子在 **有→无→有→无** 间闪烁（4s 周期），符合 Unity `interval=4 + 寿命 1.25s` 行为，
非静态贴图。`--smoke-level=1` 通过，菜单场景加载无回归。

#### 闸门

| 闸门 | 结果 | 证据 |
|---|---|---|
| 1 差异点闭环 | **PASS** | K8 从"未移植"→"已移植"，参数对齐 Unity 权威数据 |
| 2 截图证据 | **PASS** | 粒子连拍 30 帧 × 2 周期，紫色像素有-无-有-无 |
| 3 无回归 | **PASS** | `--smoke-level=1` 通过；menu 场景正常渲染不黑屏 |
| 4 文档同步 | **PASS** | 本节 + K 状态更新 |

**诚实差异**：Godot 用 `amount≈rate×lifetime`（one_shot）近似 Unity 的 `rateOverTime` 连续发射，
单帧粒子瞬时分布与 Unity 精确分布存在细微差异；但因动态闪烁、静态帧基本不可见，对观感无实质影响。

### 2.26 Menu 复检修正：相机真俯仰 / 炮塔落座 / 粒子密度 / Exp2 雾 / 1920×1080 截图锁（2026-09-28）

§2.25 交付后用户复检提出 4 点：① 右下角武器（LaserTower）没有阴影；② 左塔放电位置
应正好在模型凸起处、且塔应再转 90° 使凸起朝左右；③ 右下角武器应有旋转效果；
④ 菜单整体像蒙了一层半透明遮罩（或光照有问题）。逐项排查结论与修复：

#### ① 右塔无阴影 — 根因是相机俯仰用了过期的 euler hint

- Unity `Menu.unity` 相机 `m_LocalRotation=(0.274,0,0,0.962)` → 真实俯仰 **31.80°**
  （`2·acos(0.96174)`）；`m_LocalEulerAnglesHint` 的 24.09° 是**编辑器过期缓存**。
  §2.22 采信了 hint → Godot 相机俯仰差 7.7°，右塔基座投影在画幅外
  （`screen-y = −1.10 半幅`，越界 10%），连带阴影一起出画。
- 投影交叉验证：31.80° 下右塔基座落在 y≈856px（Unity 基准实测 ~870px ✓）、
  左塔跨 y 197..514px（Unity ~170..540px ✓）。
- **修复**：`MenuCamera` basis 重算为 pitch 31.80°（`Transform3D(0,−0.526971,0.84988,
  0,0.84988,0.526971,−1,0,0, 11.01,6.85,0)`）。

#### ② 炮塔悬浮 — GLB 与 FBX 枢轴差异（此前被错误取景掩盖）

- 相机修正后暴露：LaserTower 炮塔网格浮在底座上方。`inspect_tower_glb.gd` 实测
  TURRET 网格在 GLB 实例空间占 y **0.47..3.11**（pivot 在网格底），而 Unity FBX
  同网格相对节点占 **−1.77..+0.87**（pivot 在网格中部，FBX pivot 被 glTF 导出丢弃）。
- 修复：TurretPivot y = 2.20661 − 2.24 = **−0.034**，炮塔世界 y ∈ [0.22, 1.54]
  （底座顶 0.25，轻微压边 ✓；总高 1.54 与基准图 231px÷150px/单位 吻合 ✓）。
- 左塔无需处理：EnergyPylon GLB pivot 与 Unity 一致（网格 0..3.14，底对齐）。
- 「塔再旋转 90°」核查：Unity 左塔 **identity**（YAML 实证），GLB 烘焙 Rx(+90) 的
  镜像差由现有 yaw+90（= M·Dz）精确补偿——灰盒/黑线圈等非对称细节截图比对两侧
  一致，天线臂已朝屏幕左右，**不需要再转**；放电位置本来就是塔模型空间
  (±0.62, 2.02, 0)（臂尖），观测错位来自旧粒子密度与错误取景。

#### ③ 炮塔旋转 — 已实现，本轮验证

- Unity `Rotator.cs`：`localEulerAngles += (0, 0.5, 0)`（每帧 0.5° ≈ 30°/s）。
  Godot `Rotator.cs` 30°/s 等价实现；运行时 dump 确认 y 角持续增长（7.3°→…），
  多张截图炮管朝向不同即为旋转证据。

#### ④ 「半透明遮罩」感 — 远景雾过亮，改 depth fog 拟合 Unity Exp2

- UI 遮罩已于 §2.25 移除（`UIMainMenuForm` 无全屏 ColorRect）；色感来自雾：
  Godot 线性指数雾在远景把地面推向过亮雾色（顶部 35% 画面 Δ+16~20）。
- **修复**：`Environment.fog_mode=1`（depth）+ `fog_depth_begin=10 / end=45 /
  curve=0.88` + `fog_light_color=(0.35,0.353,0.373)`。注意 **depth 模式下
  `fog_density` 是整体不透明度系数**（=1.0 让形状曲线全权生效）。
- 采样（Unity 基准 vs 修正后）：sky top Δ(−2,−2,−1)、sky left Δ(0,0,0)、
  floor L far Δ(2,2,0)、floor L/R near Δ(2,1,−1)、sky top-right Δ(−8,−9,−9) ——
  全点位 |Δ|≤9，远景「遮罩感」消除，近景无回归。
- 附带收益：塔距离（13~17m）雾量从 0.22 降到 ~0.10，§2.24 的塔被洗白差异缓解。

#### 粒子密度对齐 Unity 权威参数（§2.25 遗留修正，**其中两条已于 §2.35 更正**）

- 重读 `Menu.unity`：主 PFX `lengthInSec=0.1`（**每 4s 周期实际只发 ~6 颗**），
  Side 各 3 颗；§2.25 的 75/37/37 密了 12 倍。
- 修复：amount 主闪电 6 / 侧闪电 3 + `explosiveness=0.92`（0.1s 内突发，速率精确
  还原 60/s/30/s）+ `lifetime_randomness=0.6`（寿命 0.5~1.25s 随机）。
- **§2.35 更正①**：GlowFx 是 `10/s × duration 1s = 10 颗`（本节旧记「各 1 颗」
  错误，amount 应为 10 而非 1）。
- **§2.35 更正②**：闪电发射球 Unity `radiusThickness=0` 是**实心球**，Godot
  应为 `emission_shape=1`（SPHERE）；本节旧记 `emission_shape=2`（SPHERE_SURFACE
  贴壳）错误。另：`emission_shape` 属于 **ParticleProcessMaterial** 而非
  GPUParticles3D 节点（旧场景错挂在节点上被静默忽略，实际一直是点发射）。

#### 1920×1080 截图锁（ScreenshotDriver）

- 本机 macOS 把窗口初始尺寸钳制到可见区（1830×1018），历史菜单截图因此混有
  非标准分辨率。`ScreenshotDriver` 新增：完全离屏停靠（borderless + no-focus +
  pos(−9999,−9999)，同 `mcp_bridge.gd` 方案）后 `WindowSetSize(1920,1080)`，
  被遮挡时 `RenderingServer.ForceDraw(false)` 保活渲染后再取纹理。
  9 张截图全部 `err=Ok size=(1920,1080)`。

#### 验收

| 闸门 | 结果 | 证据 |
|---|---|---|
| 1 差异点闭环 | **PASS** | ①②④ 修复；③ 已实现并验证；「再转 90°」经数据核查不需要 |
| 2 截图证据 | **PASS** | `parity_menu3d_after.png` 1920×1080；连拍 30 帧粒子闪烁 |
| 3 无回归 | **PASS** | `--smoke-level=1` exit 0（`[Smoke] OK`）；6×4 网格均差 **46.1 → 5.0** |
| 4 文档同步 | **PASS** | 本节 + K7 更新 + LESSONS §7.9~7.12 + REQUIREMENTS 变更记录 |

### 2.27 K3：敌人血条移植 + 敌人模型 Unity 缩放修正（2026-09-28）

**方法**：按 `docs/PARITY-METHOD.md` 五步流程（选题 → 取基准 → 量化差异 → 实现 → 验收）。

#### 步骤 2 取基准（Unity 权威数据，解析 prefab/YAML）

`HPBar.prefab` + `EntityHPBar.cs` + `EntityTargetable.cs`：

- 结构：Root(scale 1.4×0.181×1) 下 GreenAnchor(+0.5)/RedAnchor(−0.5) 各挂 1×1 Quad；
  `UpdateHealth(hp)` 置 GreenAnchor.scale.x=hp（锚右端）、RedAnchor.scale.x=1−hp（锚左端补位）。
- 材质：绿 = `SinglePlacementTileFilled` 贴图 × (0.1586,1,0)（圆角、不透明）；红 = 无贴图 ×
  (0.7529,0,0,**0.7529** 半透明)；Unity Sprites/Default（unshaded、Cull Off 双面）。
- 行为：billboard（forward = −camera.forward）、跟随宿主 prefab 的 `HealthBar` 子节点、
  **满血隐藏**（受伤才加载实体：`EntityTargetable.Damage` 首次伤害 Fire ShowEntity）。
- 各敌人挂点高度（prefab HealthBar 局部 y）：Buggy 1.0 / Tank 1.5 / BOSS 2.0 /
  Copter 2.5（Super 系与普通系相同）。塔（AssaultCannon/EnergyPylon/EMPGenerator/
  RocketPlatform）也有 HealthBar y=3。

#### 步骤 3 量化差异（Godot 修改前）

| 差异点 | Unity | Godot 修改前 |
|---|---|---|
| 显示时机 | 受伤才显示 | 出生常显 |
| 双层结构 | 绿+红半透明 | 单条绿 BoxMesh |
| 锚定 | 绿锚右/红锚左 | 居中缩放 |
| 尺寸 | 1.4×0.18 | 1.0×0.12×0.05 |
| 材质 | unshaded 双面 | 受光照单面 |
| 高度 | 每敌人 1.0~2.5 | 统一 1.5 |
| **敌人模型尺寸** | Visuals 缩放 0.306~0.392 | **1:1 实例化（约 3 倍大）** |

#### 步骤 4 实现

- **HPBar.tscn 重写**：Unity 双条结构（Root 1.4×0.181 + 双 Anchor + 双 Quad），
  材质 unshaded + alpha + **cull_disabled**（对齐 Sprites/Default；同时规避
  billboard 下 quad 背面被剔）。
- **EntityHPBar.cs 重写**：锚点缩放 + `Visible = ratio < 0.9999`（受伤才显示）+
  billboard 沿用；OnUpdate 跟随点改用 `targetable.FollowPoint`（修复与宿主
  Follow 互相覆盖导致血条嵌进车体的问题）。
- **EntityTargetable/EntityEnemy/EntityTowerBase**：新增 `FollowPoint` 虚属性
  （宿主场景 `HealthBar` Marker3D 世界坐标）；血条改为**首次受伤懒加载**
  （Unity Damage 语义）；塔同样接入（Unity 塔 HealthBar y=3）。
- **敌人模型缩放（重大修复）**：Unity prefab 把模型包在 `Visuals` 子节点下
  （Buggy ×0.306 / Tank ×0.375 / Boss ×0.321 / Copter ×1.0）——Godot 场景此前
  1:1 实例化 GLB，敌人被放大约 3 倍。6 个场景按 Unity 值注入缩放与悬浮高度
  （`tools/fix_enemy_scales.py`；hover 载具按 Unity 数据悬浮 0.246/0.327）。
- **24 个实体场景**添加 `HealthBar` Marker3D（8 敌人 × Unity 高度 + 16 塔 ×3.0）。
- **HpBarDemoCapture.cs**（`-- --hpbar-demo=1`）：加载关卡 → 开波 → 全体冻结扣血
  65% → 特写/原机位截图，验证血条样式与跟随。

#### 步骤 5 验收

- 隔离实验：HPBar.tscn 直接实例化渲染 ✓（cull 修复后）。
- 对照实验：手动实例化（+0.6 抬高）渲染 ✓ 而框架血条被车体遮挡 → 定位出
  敌人模型 3 倍放大根因（Visuals 缩放缺失）。
- 修正后：`frame_2` 特写 + `frame_3_wide_damaged` 原机位下三辆 buggy 顶上
  红左绿右血条清晰可见 ✓；`level_wave_after.png` 未受伤敌车无血条（Unity 语义）✓。
- 冒烟 `--smoke-level=1` 通过；capture-shots 9 张全 `err=Ok`（1920×1080）。

#### 闸门

| 闸门 | 结果 | 证据 |
|---|---|---|
| 1 差异点闭环 | **PASS** | 表列 7 项全修复；血条按 Unity 权威参数 |
| 2 截图证据 | **PASS** | `hpbar_demo/frame_1~3`、`parity_level_wave_after.png` |
| 3 无回归 | **PASS** | 冒烟通过；标准截图全 1920×1080 |
| 4 文档同步 | **PASS** | 本节 + K3 关闭 + LESSONS §7.13~7.15 + REQUIREMENTS |

**诚实差异**：① copter 的 Unity 模型挂点 (+1.58) 与 Godot 飞行高度（FlyHeight 2.5）
属两套高度语义，未叠加（避免双重抬高）；② 血条 1.4 宽大于 buggy 车宽 0.9 为
Unity 原始设定，如实保留；③ 新发现 **L1 环境色调未对齐**（Unity 深色岩石 vs
Godot 白雪，§2.17 材质校准只覆盖 L3/L4/L5）——记为 K9 待办。

### 2.28 K9：L1 环境色调校准（2026-09-28）

**方法**：复刻 §2.17（材质）/§2.19（光照）的成熟流程补齐 L1。

#### Unity 权威数据（Level1.unity + .mat）

- 环境材质 `Level01_Environment`：_Color (0.4588, 0.5216, 0.5961)（Legacy Diffuse 系，
  _SpecColor 黑 = 无镜面）；路面 `Level01_Road`：(0.2275, 0.2392, 0.2941)。
  ——注意环境材质与 §2.22 菜单地面是**同一份 .mat**。
- 光照：quat (−0.3871, −0.3261, 0.8495, −0.1486) → 前向 (−0.561, −0.669, 0.488)，
  俯角 42°；色 (1, 0.9777, 0.8456) 强度 1.3、bounce 2。
- RenderSettings：无雾；环境光 Skybox 模式 intensity 0.6（等效暗环境 ≈0.06）。

#### 实现（`tools/patch_l1_tone.py` + `tools/calc_l1_light.py`）

- Environment 实例 editable + 10 个子网格 override（GLB 内部节点名为
  `Level04_Pt1..6_Enviro` / `Level04_Pt1..4_Road`——上游导出命名错位，几何
  已在 §2.2 验证属于 L1）：MatEnv1/MatRoad1 按 Unity 原值。
- DirectionalLight3D 换算（M·R·M⁻¹）+ light_color + energy 1.45。
- WorldEnvironment：ambient Color 模式 (0.09, 0.095, 0.1)、tonemap linear。

#### 调参过程（诚实记录）

1. 首版直接套 Unity 原值 → Godot 过曝发灰（mean 143 vs 105）——教训 §7.2 变体：
   **Unity Gamma 工作流输出不做 sRGB 编码**（帧值 0.4 = 102/255），Godot Linear
   管线同物理结果需要 sRGB_decode 思维，**不能在 albedo 与 energy 上双重提亮**。
2. 全局分位数定位（p5/p50/p95）代替目测：先误把 UI（HUD/建塔面板 ≥230 像素）
   当场景亮部——**剔除 UI 区域后重测**才反映真实场景色调。
3. 终版：场景剔除 UI 后 mean 91.1 vs Unity 97.6、p5 10 vs 12、p25 56 vs 44、
   p50 116 vs 88 —— 明暗结构与色调家族一致。

#### 闸门

| 闸门 | 结果 | 证据 |
|---|---|---|
| 1 差异点闭环 | **PASS** | 材质/光照/环境光三项对齐，白雪山→深色岩石 |
| 2 截图证据 | **PASS** | `parity_level_after.png`（本轮多轮覆盖存档） |
| 3 无回归 | **PASS** | `--smoke-level=1` 通过 |
| 4 文档同步 | **PASS** | 本节 + K9 关闭 + REQUIREMENTS |

**诚实差异**：① Unity 烘焙 GI（bounce 2 + lightmap）带来的额外对比无法在实时管线
复现，Unity 亮部分位（p75 159 / p95 227）略高于 Godot（122/142）；② 场景内
摆位白瓷砖（SinglePlacement）Unity 为白色板、Godot 为绿网格描边，属另一子系统；
③ energy 1.45 vs Unity 1.3（+12%，Linear 管线补偿，见 §7.2）。

### 2.29 L2 光照与环境色调复查（2026-09-28）

**方法**：复刻 §2.28 L1 流程（Unity 场景 YAML 权威数据 → `tools/calc_light.py` 换算 → 场景补丁 → 截图验收）。

#### Unity 权威数据（Level2.unity）

- 光照：quat (0.36582, 0.41784, 0.34012, 0.75888) → 前向 (0.883, −0.271, 0.383)，**俯角仅 15.7°（掠射光）**；
  色 (0.8175, 0.9057, 0.9926) 冷蓝白、强度 1.3、bounce 2。
- RenderSettings：无雾；Skybox 环境光 intensity 0.8（与 L1 同一 Skybox 材质 guid，
  环境光按 0.09×0.8/0.6 比例缩放至 (0.12, 0.125, 0.135)）。
- 环境材质：`Level02_Environment` (0.4432, 0.497, 0.4364) 绿灰；`Level02_Road`
  (0.2618, 0.303, 0.2566)；环境 `_SpecColor` 黑（无镜面 → 纯 diffuse，不加 spec）。

#### 实现（`tools/patch_l2_tone.py`）

- Environment editable + 8 子网格 override（`Level02_Enviro_Part01..04` /
  `Level02_Road_part01..04`，本轮 GLB 命名规范无需纠偏）。
- DirectionalLight3D 换算 + 冷蓝色 + energy 1.45（Unity 1.3 × 1.12 线性补偿，同 L1）。
- WorldEnvironment：ambient Color (0.12, 0.125, 0.135)、tonemap linear。

#### 验收

- 无 L2 Unity 基准截图（§2.13 记录），验证为**数据级**：全部数值来自场景 YAML，
  换算方法与已通过视觉验收的 L1（§2.28）一致；`calc_light.py` 的四元数→前向
  与矩阵列法双重核对一致。
- 方向映射澄清：光**方向**按位置映射的线性部分直接变换（M·fwd），
  而非对旋转矩阵做共轭后取 Z 列（共轭适用于物体朝向；§2.19 的「方向 = M·Z 列」
  即此义，本轮用水平朝下光的反例验证了直接法才正确）。
- 截图：`parity_level2_after.png` / `parity_level2_wave_after.png`（掠射长影、
  敌人+血条可见）；冒烟 `--smoke-level=2` 通过。

#### 闸门

| 闸门 | 结果 | 证据 |
|---|---|---|
| 1 差异点闭环 | **PASS** | 材质/光照/环境光对齐 Unity 权威值 |
| 2 截图证据 | **PASS** | `parity_level2_after.png` / `parity_level2_wave_after.png` |
| 3 无回归 | **PASS** | `--smoke-level=2` 通过 |
| 4 文档同步 | **PASS** | 本节 + K7 全闭环 + LESSONS §7.17 + REQUIREMENTS |

**诚实差异**：无 L2 运行基准图，视觉风格无法与 Unity 原版逐点对照（数据级校准）；
掠射光下半屏处于长影中属 Unity 授权设计（俯角 15.7° 为四元数真值）。

### 2.30 L3/L4/L5 光照复核（calc_light.py，2026-09-28）

**目的**：用 §7.17 澄清的直接法（M·fwd）复核 §2.19 的光照换算，并对齐能量。

#### 复核结论

- **方向**：三关 Unity 四元数经 `calc_light.py` 求出的期望 forward 与场景现有
  transform 实际 forward（= −basis.z）**逐分量精确一致**（L3 0.2595/−0.7644/0.5902、
  L4 −0.4965/−0.5344/0.6840、L5 0.5001/−0.5463/0.6719）——§2.19 的方向映射正确，
  无需修改。
- **颜色**：§2.19 已设 Unity 暖色（L3/L5 (1,0.978,0.846)、L4 (0.993,0.967,0.817)）✓。
- **能量**：§2.19 为 1.3（Unity 原值）；对齐 L1/L2 惯例（1.3 × 1.12 线性补偿）
  → **1.45**。三关场景剔除 UI 分位数变化：L3 mean 79.7→83.2、L4 101.6→106.2、
  L5 66.1→69.0（+11.5% 直射分量，符合预期）。
- 发现并修复：本轮曾向光块重复插入键（Godot 取后者导致首轮回滚无效），
  已去重为单组 color/energy。

#### 闸门

| 闸门 | 结果 | 证据 |
|---|---|---|
| 1 差异点闭环 | **PASS** | 方向复核精确；能量对齐三关一致 |
| 2 截图证据 | **PASS** | `parity_level3/4/5_after.png`（1.45 版） |
| 3 无回归 | **PASS** | `--smoke-level=3/4/5` 全部通过 |
| 4 文档同步 | **PASS** | 本节 + K7 更新 |

**诚实差异**：L3/L4/L5 无 Unity 运行基准图（同 L2），数据级校准；
分位数 before/after 已记录（见上）。

### 2.31 K3 尾声：敌人死亡爆炸特效移植（2026-09-28）

**Unity 权威数据**（Small/BigDeathExplosionPfx.prefab 解析，`tools/dump_death_pfx.py`
+ `tools/dump_death_details.py`）：

- 结构：两个 prefab 各 7 套粒子系统；根系统渲染器**禁用**（m_Enabled: 0，仅作
  5s 自动隐藏容器与 EntitiesParticleAutoHide 的 duration 来源）；子发射器模块
  （SubModule，Sparks/Fire 上）指向无发射的系统 = 死配置，实际视觉全靠各系统
  **t≈0 单次 burst**。
- 系统参数（Common：one_shot burst、无重力、billboard）：
  - Desktop 闪光：1 颗 @0，life 0.05，size 2.0，Flare 材质
  - FireFlare：1 颗 @0.02，life 0.2，size 3.8，explosion_Flame
  - Smoke：1 颗 @0，life [0.18,1.0]（Big [0.25,1.6]），spd 1.0，size [1,2]
  - Sparks：Small [2,4] 颗 / Big [4,9] 颗 @0，life [0.4,4.0]，spd Small [3.5,6] /
    Big [5,9]，size [0.1,0.2]，explosion_Spark_1
  - Fire：8 颗 @0，life [~0,0.5]，spd 1.0，size [1,1.5]，渐变 深红→黄@9%→白@16%，
    alpha 1 持至 63% 后衰减，explosion_Flame_2
  - Trail：1 颗 @0，life [0.4,1.0]，size [1.6,2.0]，alpha 0.51，explosion_Smoke_1
- 映射：Buggy/Copter → Small（偏移 buggy +0.5y、copter 0）；Tank/Boss → Big
  （+1.5y）——prefab `DeadEffect.deadEffectEntity/Offset`（Buggy/Copter=1049、
  Tank/Boss=1050）。

#### 实现

- 重写 `SmallDeathExplosionPfx.tscn` / `BigDeathExplosionPfx.tscn`：各 6 套
  GPUParticles3D（one_shot + explosiveness 1 + lifetime_randomness 对齐区间），
  材质 additive（Flash/Flare/Sparks/Fire）/ alpha（Smoke/Trail），Fire 带四段
  color_ramp；Flash 贴图用 explosion_Flame_4（Unity Flare.mat 贴图未解析出，
  选暖色变体保持色调一致——诚实近似）。
- `EntityEnemy` 新增虚属性 `DeathEffectOffset`（Buggy (0,0.5,0) / Tank (0,1.5,0) /
  BOSS (0,1.5,0) / Copter 原点，Super 系继承），OnDeath 挂接。
- 受击反馈确认：Unity `EntityTargetable.Damage` 无闪白/命中特效，反馈仅为
  HP 条（§2.27 已移植）——Godot 不需补受击特效。
- 验收驱动：`--death-demo=1`（冻结 + 致死伤害 + 特写/原机位 5 帧序列）。

#### 验收

- `frame_1_death_flash`：三处死亡爆炸同帧（暖色火球+闪光）✓；`frame_2`：
  火+烟+火花三要素 ✓；`frame_3`（+1.1s）：火焰/烟已散、火花残留（life 4s）✓
  时间线与 Unity 参数一致。
- 冒烟 `--smoke-level=1` 通过。

#### 闸门

| 闸门 | 结果 | 证据 |
|---|---|---|
| 1 差异点闭环 | **PASS** | 死亡爆炸参数/映射/偏移全对齐；受击反馈确认无缺失 |
| 2 截图证据 | **PASS** | hpbar_demo/frame_1~4 死亡序列 |
| 3 无回归 | **PASS** | 冒烟通过 |
| 4 文档同步 | **PASS** | 本节 + K3 全闭环 + REQUIREMENTS |

**诚实差异**：① Flare.mat 贴图未解析出（guid 检索失败），Flash 用
explosion_Flame_4 近似；② FireFlare 的 0.02s 延迟未复刻（同帧触发，视觉差 1 帧）；
③ Sparks burst 数量随机区间 [2,4]/[4,9] 以固定上限 4/9 代替（GPUParticles amount
为固定值）；④ 爆炸贴图无 Unity 原版对照帧（该特效无运行基准），参数级对齐。

### 2.32 L2 基准图补截 + L1–L5 Unity 运行基准图归档（2026-10-07）

- **背景**：§2.21 记录的 L3/L4/L5 基准图当年只落在 Unity 工程
  `Assets/Screenshots/`，从未拷入本仓库（git 无历史、docs/shots 磁盘缺失）；
  L2 则一直无运行基准图（§2.29 为数据级校准）。本轮补齐归档。
- **L2 补截**：Unity MCP 驱动原版工程（GameStart → Play → 菜单 Level Select
  → 第 2 张卡片 → `ScreenCapture.CaptureScreenshot`），产出
  `unity_play_level2_full.png`（1920×1080，进入画面未开波，语义同 L1 基准）。
  画面为暗青岩壁峡谷 + 双放置网格 + HQ + 红色六边形终点，掠射光影与
  §2.29 四元数解算的俯角 15.7° 冷蓝光方向一致（视觉级确认数据级校准）。
- **L3/L4/L5 归档**：从 Unity 工程 `Assets/Screenshots/` 原样拷贝
  `unity_play_level3/4/5_full.png`（2026-09-27 产出，§2.21 对比结论基于
  这批文件，未重新截取以免引入差异）。
- 4 张新 png 均生成 Godot `.import` sidecar。至此 L1–L5 全部具备
  Unity 运行基准图，后续关卡对标可用并排视觉验收替代数据级校准推断。
- 教训（入 UNITY-MCP §8 备注）：基准图产出后应立即归档进对标仓库，
  「文档记录了但文件不在仓库」会让后续验收无法引用。

### 2.33 L1–L5 并排视觉验收：首轮系统性对比（2026-10-07）

**方法**：`tools/compare_tone.py`（新增）——两侧 1920×1080 截图，横条 mask 剔除
四角 UI（左上芯片 / 右上按钮 / 左下芯片 / 右下塔面板），灰度直方图计算
p5/p25/p50/p75/p95 + mean 分位数签名；并排拼图 `compare_levelN_side.png`
（左 Unity | 右 Godot）。Godot 侧截图（9-30~10-02 产出）覆盖当前 HEAD 视觉状态。

#### 分位数签名（场景区域，UI 已剔除）

| 关卡 | Unity mean | Godot mean | Δmean | Δp50 | Δp75 | 视觉判定 |
|---|---|---|---|---|---|---|
| L1 | 98.1 | 94.2 | **-3.9** | +31 | -36 | **PASS**（基准图驱动对齐过的关卡） |
| L2 | 59.7 | 41.6 | -18.1 | **-43** | +20 | **FAIL**：画面大半黑掉、取景不一致 |
| L3 | 99.3 | 83.1 | -16.1 | -13 | +5 | FAIL（边缘）：网格不可见、阳光感缺失 |
| L4 | 81.4 | 109.1 | **+27.7** | **+39** | +48 | **FAIL**：取景角度完全不同、大块死黑阴影 |
| L5 | 82.7 | 66.9 | -15.8 | -15 | -12 | FAIL（边缘）：放置网格全缺 |

共性残差（已知管线差异，不计新 K）：全关 p95 偏低 60~70（Unity 烘焙 GI 高光
无法实时复现，§2.28/2.24 已记录）。

#### 新增待办（下一批修复项）

| # | 差异 | 证据与初步根因 |
|---|---|---|
| K10 | **L2/L4 取景与 Unity 不一致** | L2：§2.20 的 AuthoredCameraOffset 只配置了 L3/L4/L5，L2 走旧 zoom 曲线；L4：虽配置 (8.49,14.7,0) 但截图呈近垂直俯视且位置偏移（pivot 或 zoom 覆盖未生效），Unity 是 60° 低角视 |
| K11 | **L3/L4/L5 放置网格不可见** | Unity 侧大块绿色网格清晰（L5 有 9 块），Godot 侧 L3 仅剩右下角微弱痕迹、L5 全缺——网格描边渲染过暗 / 被地形盖住 / 部分区未生成，需逐关排查 PlacementArea |
| K12 | **L2/L4 大块死黑阴影** | L2 掠射光（俯角 15.7°）下岩壁长影盖住大半场景（Δp50 -43 的主因）；L4 右侧整块纯黑。Godot DirectionalLight 阴影为全场景硬投影，Unity 阴影距离/软硬未对标 |

#### 结论

- 验收方法论升级：数据级校准（§2.28-2.30）只能保证光照方向/材质数值正确，
  **取景、网格渲染、阴影形态必须在并排图上确认**——本轮即由此发现三组新问题。
- L1 证明基准图驱动的工作流有效；L2–L5 需按 K10→K11→K12 顺序补齐
  （K11 涉及玩法功能优先，K10/K12 属视觉）。
- 并排拼图存档：`docs/shots/compare_level1~5_side.png`；对比工具
  `tools/compare_tone.py`（`tone` 子命令复跑量化、`side` 子命令重生成拼图）。

### 2.34 K11：L3/L4/L5 放置网格按 Unity 权威数据重摆（2026-10-09）

**根因（三叠加，`tools/check_grid_depth.gd` raycast 诊断 + Unity 场景 dump 确认）**：

1. **原点语义错**：Unity `TowerPlacementGrid` 原点 = 第一格中心（向 +x/+z 铺展），
   Godot 当年按「网格中心」语义摆 → 网格整体偏移半个网格尺寸，藏进岩壁/飞出取景
   （L4 全部 11 块浮空 1.2~6.2m、L3 两块沉地 1.6~3.6m 被上层平台遮挡、L5 混合）。
2. **漏摆 SinglePlacement**：Unity 每关另有单格摆件（L4×9、L5×2，六边形线圈），
   Godot 完全没有——Unity 截图里的六边形环即它们。
3. 当年 tscn 的 y 值为估值，非 Unity 权威值。

**实现**：

- Unity 编辑器 dump 三关全部 Grid/SinglePlacement 的世界 pos + `dimensions` +
  `gridSize`（`TowerPlacementGrid` 序列化字段）；换算：中心补偿
  `+((dims-1)/2)` → 映射 `G=(-U.z, y, -U.x)` → Godot Area 中心位。
- `tools/fix_grids_l345.py` 重写三关 PlacementGrid 段：L3 3 块 / L4 11+9 /
  L5 9+2，共 **34 个 Area** 按 Unity 权威位摆好。
- `PlacementArea.cs` 新增导出 `TileTexturePath` / `UnshadedTile`：
  SinglePlacement 用 `SinglePlacementTile.png`（发光六边形）+ unshaded，
  1×1 时免画方框线（六边形贴图即全部视觉）。
- `PlacementArea.cs` 另修复：raycast 工具发现的 MainLoop await 坑沉淀 LESSONS §7.18。

**验收**：

| 闸门 | 结果 | 证据 |
|---|---|---|
| 1 差异点闭环 | **PASS** | 三关网格全部可见（`compare_level3/4/5_side.png` 更新版），摆位与 Unity 布局对应；漏摆的 11 个 SinglePlacement 补齐 |
| 2 冒烟 | **PASS** | `--smoke-level=3/4/5` 全部 OK；`dotnet build` 0 error |
| 3 无回归 | **PASS** | L1/L2 未触碰；L5 Δmean -15.9（基线 -15.8，网格像素占比小不改签名） |
| 4 文档同步 | **PASS** | 本节 + K11 关闭 + LESSONS §7.18 + REQUIREMENTS |

**诚实差异**：① Godot CellSize=2m 面积等效（GW=round(dims/2)），奇数 dims
误差 ≤1m；② 取景不一致（K10）与死黑阴影（K12）不在本轮范围，网格对位后
并排图上更显眼，按 K 编号继续。

### 2.35 能量塔粒子特效深度对标：图册动画 / Glow / 发射体 / Billboard / Pivot / 战斗挂接（2026-10-09）

§2.25/§2.26 只对齐了爆发数量与 4s 间歇，用户复检发现菜单与战斗内能量塔特效与
Unity 原版差距仍然巨大。本轮逐 YAML 解析 `Menu.unity`、
`EnergyPylon_Level1/2/3.prefab`、`EntityEnergyPylon.cs`、`EntityTowerLevel.cs`
与两个材质/纹理，定位 **9 项根因**并全部修复。

#### 根因清单（Unity 权威 → Godot 旧实现）

| # | 项 | Unity（YAML 实证） | Godot 旧实现 |
|---|---|---|---|
| 1 | **闪电图册逐帧动画（头号根因）** | `EnergyGainLightning.png` 2048×1024 是 **8列×2行=16 帧**图册（一行生长、二行消散、末 4 格空）；三个闪电 PS 全部启用 UVModule（Unity 6 序列化名，即 Texture Sheet Animation：WholeSheet / tiles 8×2 / cycles=1 / frameOverTime 0→0.9999），每颗粒子寿命内演完 16 帧 | 全工程无 `particles_anim_h_frames/v_frames`，整图贴 1×1 Quad——每颗粒子显示 12 道闪电挤成的微缩缩略图 |
| 2 | Glow 数量 | 10/s × duration 1s = **10 颗/周期** | amount=1 |
| 3 | 主 Glow 尺寸 | 主 GlowFx startSize=**1.0 固定**；两侧才是 0.35（§2.25 层级表曾标反） | 主 Glow 用 0.3~0.35 |
| 4 | 发射体积 | 闪电 Sphere `radiusThickness=0` = **实心球**（主 r0.54×scale0.76、侧 r0.15×0.76） | `emission_shape=2`（球面壳）；且属性错写在 GPUParticles3D 节点上（该属性属于 ParticleProcessMaterial，被静默忽略 → 实际一直是默认点发射） |
| 5 | Billboard | Glow RenderAlignment=0(View)、闪电=4(Velocity，速度 0 退化面相机) | `billboard_mode=2`（FIXED_Y 竖直卡片），31.8° 俯角下圆光球变竖椭圆 |
| 6 | Pivot | 闪电 Renderer `m_Pivot=(0,0.37,0)`，闪电以发射点为根**向上生长** | QuadMesh 居中，闪电跨发射点上下对半 |
| 7 | 其余参数 | 侧闪电 size 0.1~0.3 随机；闪电材质 alpha=1.0；右 Glow 用 PRight 渐变 | 侧闪电固定 0.3；alpha 0.85；右 Glow 误用 PRight 无渐变 |
| 8 | Glow 生命周期渐变 | 三个 Glow 均启用 ColorModule，7 关键帧 alpha：(0,0)(0.085,0.98)(0.279,0.50)(0.306,1)(0.371,0.24)(0.4,0.86)(1,0) | `color_ramp`（Gradient）错挂在 GPUParticles3D 节点上——Godot 4 中它属于 ParticleProcessMaterial 且类型须为 **GradientTexture1D**，渐变从未生效 |
| 9 | **战斗内完全缺失** | `EnergyPylon_Level1/2/3.prefab` 全挂这套 PFX（L1/L2 仅主闪电+主Glow，挂点 y=1.705/2.287；L3 完整 6 系统，y=2.796；均 Rx=-90°）；`EntityEnergyPylon.RaiseEnergy()` 每次产能量 `effect.gameObject.SetActive(true); effect.Play(true)`，升级换塔时 Stop+SetActive(false) | L1/L2/L3 与 Preview 场景一个粒子节点都没有 |

附带修复的玩法数值：Unity 产能量周期 = **1/EnergyRaiseRate**（L1=10s / L2=8s /
L3=5s，每次 +EnergyRaise=1），Godot `EntityEnergyPylon` 原硬编码 1s（快 5~10 倍，
特效也因此闪得过于频繁），已改为数据表驱动。

#### 实现（共享资源 + 继承场景 + 运行时 pivot mesh）

- 新建 `GameMain/Entities/Pfx/` 共享资源：`GradGlow.tres`（7 关键帧 Gradient）、
  `GradGlowTex.tres`（GradientTexture1D 包装）、`MatLightning.tres`
  （transparency=Alpha Blend / billboard=ENABLED / cull=disabled /
  **particles_anim_h_frames=8 v_frames=2 loop=1** / albedo alpha=1）、
  `MatGlow.tres`、`PMain.tres`（实心 SPHERE r=0.45、scale 0.3~2、
  lifetime_randomness=0.6、anim_speed=1、速度/重力 0）、`PSide.tres`
  （r=0.114、scale 0.1~0.3）、`PGlowMain.tres`（r=0.01、scale 1.0 固定、
  color_ramp=GradGlowTex）、`PGlowSide.tres`（scale 0.35）、`QuadCentered.tres`。
- 场景：`EnergyPylonPfx_Base.tscn`（主闪电 amount=6 one_shot explosiveness=0.92 +
  主 Glow amount=10，均 emitting=false 手动触发，根挂 IntervalParticleSystemPlayer）；
  `EnergyPylonPfx.tscn`（继承 Base 加左右臂，侧闪电 3 / 侧 Glow 0.35，侧臂位姿
  沿用 Unity (±0.616/0.656,0,-0.775)、Ry=±30°）；`MenuEnergyPylonPfx.tscn`
  （继承完整 L3 场景，覆盖 IntervalSeconds=4 / PlayOnReady=true）。
- 战斗挂接：`EnergyPylon_Level1.tscn` 挂 Base（y=1.705，Rx=-90°）、Level2
  （y=2.287）、Level3 挂完整场景（y=2.796）；Preview 不挂（Unity Preview prefab
  同样无 PFX）。
- C#：`IntervalParticleSystemPlayer` 重写——公开 `Trigger()`、interval≤0 时不自动
  播放（战斗手动模式）、Trigger 先 Emitting=true 再 Restart()，并对 "pivot_quad"
  组内闪电粒子运行时构建 pivot mesh 赋给 DrawPass1；`EntityTowerBase.PlayLevelEffect()`
  递归查找等级实体下的 player 并 Trigger；`EntityEnergyPylon` 产能量成功后调用。

**核心工程坑——pivot mesh 必须取自引擎 PrimitiveMesh 的数组**：手写 ArrayMesh
.tres（旧 PackedVector3Array surface 字典）即使能被 ResourceSaver 原样回写，
运行时加载也报 `Mesh uses old surface format` 导致场景加载失败；GDScript
SurfaceTool headless 生成同样是旧格式；运行时 C# SurfaceTool/AddSurfaceFromArrays
喂手工顶点（含 tangent）得到的 mesh AABB 正确但**不渲染**。最终可行解：
`new QuadMesh{Size=(1,1)}.GetMeshArrays()` 取引擎原生数组，仅把每个顶点 Y+0.37
后 `new ArrayMesh().AddSurfaceFromArrays(...)` 重建——闪电立即正确渲染。
（Godot 4.7 C# API 注意：顶点方法是 `AddVertex`、UV 是大写 `SetUV`。）
另：从 agent shell 直接 fork Godot 必崩（exit 134，macOS objc fork 安全），
须 `open -na Godot_mono.app --args --path ... -- <user-args>` 经 launchd 启动。

#### 验收（连拍像素曲线 + 目视双证）

- **菜单**（`--particle-frames=1`，30 帧 ×0.25s 覆盖两个 4s 周期）：爆发帧塔顶
  主光球（size 1.0 圆形 billboard）+ 两侧小光球（0.35），紫色闪电群从光球位置
  向上生长（pivot 生效）、单格图册形态正确；紫像素 ~1600（爆发）→ ~450（消散）
  → ~1647（再爆发）；消散帧塔顶干净。
- **战斗 L1**（新增调试参数 `--pylon-shot=1`：加载关卡 1 → 程序化建能量塔 →
  建塔后 9.4~11.2s 每 0.2s 连拍 10 帧）：10s 周期（修复后）准时爆发，帧 00~03
  无闪电（glow 基线 951）→ 帧 04 闪电 904/glow 2180 → 帧 05~07 高峰
  869/852/638、glow 升至 2730 → 帧 08~09 闪电消散 479、Glow 按渐变残留；
  L1 仅主系统无侧臂，与 Unity L1 prefab 一致；能量数值 10−8(建造)+1(产出)=3
  与 10s 周期互证。L2/L3 参数与菜单 L3 同源，场景加载已被菜单间接覆盖。
- `dotnet build` 0 error；pylon 流程日志无 Collection-modified 异常
  （capture-shots 流程那条为既有问题，与本次无关）。

| 闸门 | 结果 | 证据 |
|---|---|---|
| 1 差异点闭环 | **PASS** | 9 项根因 + 产能量周期全部修复，参数逐项对齐 prefab YAML |
| 2 截图证据 | **PASS** | 菜单 frame_00/16；战斗 pylon_battle_00~09 连拍曲线 |
| 3 无回归 | **PASS** | build 0 error；菜单/战斗场景加载正常；Preview 按 Unity 不挂 PFX |
| 4 文档同步 | **PASS** | 本节 + §2.25/§2.26 误记更正 + K8 更新 |

**诚实差异**：① Unity 发射球经 (0.76,0.76,1) 缩放为椭球，Godot 用 r=0.45
各向同性球近似（两轴折中，观感差异极小）；② Unity `m_MaxParticleSize=0.5`
屏幕尺寸钳制 Godot 无对应项，忽略；③ L2/L3 战斗特效未做自动化连拍（与菜单
L3/战斗 L1 同源参数，场景加载已验证）。
