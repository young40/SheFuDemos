# 移植对标经验与教训（Lessons Learned）

> 2026-09-25 对标批次（结算/暂停/设置/塔控制面板 + K2 + Level2~5 空间对齐）的
> 可复用经验汇总。批次明细见 `PARITY.md`，MCP 驱动操作手册见 `UNITY-MCP.md` / `GODOT-MCP.md`。

## 1. Unity 资产数据解析

### 1.1 Prefab / 场景 YAML 解析
- Unity YAML 按 chunk 组织：`--- !u!<classid> &<fileid>\n<ClassName>:\n  ...`。
  **body 顶层是类名包裹**，取字段要先 `data[CLASS_NAME[classid]]`（最容易犯的错）。
- 常用 classid：1=GameObject、4=Transform、20=Camera、114=MonoBehaviour、224=RectTransform、
  222=CanvasRenderer、1001=PrefabInstance。
- 组件类型用 `m_Script.guid` 识别：Image `fe87c0e1…`、Text `5f7201a1…`、Button `4e29b1a8…`、
  VerticalLayoutGroup `59f8146…`。解析脚本见思路：`tools/measure_env.gd`（GLB 测量）；
  prefab 解析器要点——按名字/rect/组件三表关联后递归 emit 树。
- `m_Name` 为纯数字时（waypoint "1"/"2"…）yaml 会解析成 **int**，匹配前 `str(name)`。
- RectTransform 的 `anchoredPosition` 是**局部坐标**：关卡 waypoint 要沿父链累加（父链一般
  identity，但要验证），根的 `m_Father.fileID = 0`。

### 1.2 Prefab 实例与缺失资源
- 实例化物体可能**没有自己的 Transform**（位置在 prefab 默认值里）→ 世界位 = prefab 默认
  position + PrefabInstance modifications 覆盖值（`m_Modification.m_Modifications` 里搜
  `m_LocalPosition`）。
- 本工程大量 prefab 源文件缺失（End、LevelManager 等 guid 在 Assets 里无 meta）→ **别依赖
  prefab 源文件，从 Unity Play 运行时 dump 是唯一可靠来源**（execute_code 遍历
  MeshRenderer / Button 打印 transform 与 bounds）。

### 1.3 renderer.bounds 的坑
- `renderer.bounds.center` 是**世界 AABB 中心**，物体带旋转时 ≠ 网格几何中心；
  对比 GLB 数据要用 `transform.position` + lossyScale，或确认物体无旋转。

## 2. 坐标映射（Unity → Godot）

### 2.1 基本公式
- 水平映射：`Godot(x, z) = (-Unity.z, -Unity.x)`，y 直接沿用（多层高度关卡逐点带 y，
  Godot 侧可加 0.2~0.5 的落地面补偿）。已用 Level1 六个路径点全量验证。

### 2.2 相机
- Unity 相机注视点反推：`pivot = (camX, 0, camZ + camY × tan(90° − pitch))`，
  pitch = `2·acos(w)`（四元数绕 X）。再套水平映射得 Godot GameCamera（pivot）位置。
  - pitch 72° → 系数 0.3249；60° → 0.5774；69.2° → 0.3806。
- Godot `CameraInput`：pivot 挂 GameCamera，`YawDeg=90`（看 -X），fov 55，
  `MinX/MaxX/MinZ/MaxZ` 按各关地图范围设置。

### 2.3 环境 GLB 校准（核心方法）
1. `godot --headless -s res://tools/measure_env.gd -- level=N` → GLB 各子网格世界中心
   （工具支持任意关）。
2. Unity Play 模式 execute_code dump 同名子网格的世界坐标（名字一一对应，如
   `Level03_Road07`）。
3. 逐块对比求变换：恒定 y 差 → 平移；`U_z = a − G_z` → z 镜像；x 同 → 无旋转。
   L3 结果：`x' = z+2.55, y' = y−55.65, z' = −x`（纯旋转，Transform3D 行主序
   `(0,0,1, 0,1,0, -1,0,0)` + origin）。
4. **变换只作用于 Environment；路径/放置区/相机等数据已用 §2.1 公式映射，勿二次变换。**

### 2.4 GLB 资产本身的坑
- 各关 GLB 内置缩放不统一：L1/L2/L5 节点自带 0.01（identity 即可），L3/L4 曾被占位
  transform 二次缩放——**先查 glTF nodes 的 scale 再定 Environment transform**。
- COL 碰撞 GLB 材质是洋红（Unity `-COL` 命名约定）：`visible = false` 只隐藏渲染、
  **碰撞仍然生效**，放心用。
- ⚠️ L3/L4 的 GLB 内容与 Unity 场景环境不是同一份网格（上游导出错配，见 PARITY §2.17）。
  摆位公式救不了内容错误——遇到"形状/地貌对不上"先怀疑资产，别死调 transform。

## 3. Godot UI（UGUI 对标）

### 3.1 锚点
- **`SetAnchorsPreset` 只改 anchors 不重算 offsets** → anchors 拉伸后 rect 宽度仍为 0，
  文本/子元素从左缘"溢出渲染"，极其隐蔽。做全宽/拉伸布局一律用
  `SetAnchorsAndOffsetsPreset`。
- 按钮内浮动文字不能用 FullRect + 中心偏移（offsets 是边缘语义）；用
  垂直居中锚 `(0, 0.5)-(1, 0.5)` + `OffsetTop/Bottom = 偏移 ∓ 高/2`。

### 3.2 布局还原技巧
- Unity prefab 尺寸 × 1.695 ≈ 1920×1080 像素值；但历史批次是"原值+视觉微调"，
  **以基准图实测像素为准**，prefab 数据做交叉验证（如图标 x=+16.1×1.695≈+27 与实测 987−960 吻合）。
- 切角白条贴图九宫格 margin 从 Unity `spriteBorder` 读（box_white_topright 右/下 55）。
- 白色图标贴图 × 白色按钮底 = 原版不可见（上游如此）——诚实还原，不擅自染色。
- Unity Colors：文字 #323232、hover 橙 #E9916F、pressed #EB4605、滑条蓝 #42BCF7、
  轨道灰 #BABABA；悬停/按下用 `Modulate` 染色（白贴图可任意染色）。

### 3.3 框架行为
- **同 id 表单被 UI 框架去重**：重复 `OpenUIForm` 无效，重开前必须 `CloseUIForm`
  （UIExtension.GetUIForm / CloseUIForm）。
- 静态工具类里用 Godot 嵌套枚举要带 `Control.` 前缀（非 Control 子类无隐式作用域）。
- codedom（Unity 侧 execute_code）对漏分号报错位置会误导——每个 return 都检查分号。

## 4. Godot 场景 / 实体

- 放置区旋转：Unity 带 ±30°/-60° 旋转的格子，Godot `PlacementArea` 是轴对齐网格，
  用 dims 近似（必要时交换宽高），旋转差异记录在案。
- 实体（塔等）挂在 **GameMain 实体根**，不在 `GetTree().CurrentScene` 下——程序化找
  实体要从 `GetTree().Root` 递归。
- 程序化放塔：`FireNow(BuildTowerEventArgs.Create(towerData, area, grid, pos, rot))`；
  area 从场景递归找 `IPlacementArea` 实现，位置用 `GridToWorldPosition`。
- GLB 负缩放（z 镜像）基底会导致光照/法线异常（画面发暗）——优先改用等价**旋转**组合。

## 5. MCP 驱动与自动化

- **基准截图要用运行时真实状态**：PARITY 早期"含失败结算"的图实际是开波画面——
  每张基准图必须人眼确认内容。
- Unity 侧拿不到的基准图，用 `ScreenCapture.CaptureScreenshot(绝对路径)`（等待 1~2 帧再读）；
  场景切换后要重新 Play。
- Godot 侧截图统一走 `ScreenshotDriver`（`--capture-shots=1 [--capture-level=N]`），
  时间线：menu → options → level_select → level → pause → level_wave → gameover_fail/win
  → 放塔 → tower_controller → quit。新增验收画面 = 在时间线插步骤，不要另起炉灶。
- 无头冒烟：`--headless --smoke-level=N` 验证场景加载 + HUD + 开波；RID leak 是已知退出噪音。
- 窗口分辨率可能漂移（1847×1018），启动加 `--resolution 1920x1080` 保证验收图一致。
- `--headless --import` 用于为新增 png 生成 `.import` 元数据（拷图入库后必跑）。

## 6. 工作流

- **一次只做一个对标点**：单个面板/单关独立提交（原子化），截图验收通过才提交；
  PARITY.md 随批次同步更新（截图索引 + 模块明细 + K 系列状态）。
- 差异要诚实分级：可修的（摆位/样式）当场修；修不了的（上游资产错配、K1 放置格 2m
  玩法差异）明确记录原因与后续方向，不硬凑。
- Unity 编辑器是慢资源：后台提前启动；Play 内操作全走 execute_code（点按钮
  `Button.onClick.Invoke()` 比模拟点击可靠）。

## 7. Menu 3D 场景对标（2026-09-27 批次）

### 7.1 "无地平线"的真相
- Unity 菜单背景看似天空渐变，实际是**填满全部视野的大地面 + Exp2 雾**。
  相机 FOV 仅 29.8°、俯仰 24° 全部朝下——根本看不到天空。
- 判断有无天空露出：算相机 top ray 的俯角（pitch − fov/2）。若 &gt; 0（仍朝下），
  地面只需 &gt; 高差/tan(俯角) 即可填满画面。
- Godot ProceduralSky 露出 ≠ Unity 有天空；先验证相机朝向再说"地平线没对齐"。

### 7.2 Gamma vs Linear 色彩补偿
- Unity Gamma 工作流：output_srgb ≈ albedo_srgb × light。
  Godot Linear 管线：output_srgb = encode(decode(albedo_srgb) × light)。
  **同样的数值在 Godot 会明显偏暗**（中灰尤甚）。
- 不能照搬 `.mat` 数值；要按截图采样反推 albedo / 光强 / 雾色。
  经验：albedo 提亮 ~20%，light_energy 提到 1.5+，再用雾色拉渐变。

### 7.3 Unity 内置 mesh fileID
- `fileID=10210` = Quad（1×1，XY 平面）；`10209` = Plane（10×10，XZ 平面）。
  Floor 用 Quad + scale 119.92 + rot 90°X → 120×120 水平地面（不是 1199）。

### 7.4 菜单展示塔的朝向映射
- 坐标映射 M 带反射（det=−1，左右手差异），纯欧拉角不能直接抄。
- 朝向映射：`θ_G = atan2(-cos θ_U, -sin θ_U)`；Unity identity → Godot yaw −90°。
- 展示塔 yaw≈-86° → Godot yaw≈-3.8°（接近 identity），截图核对确认。

### 7.5 OnOpen 里 preset 会清掉 OnInit 的 offsets
- `SetAnchorsAndOffsetsPreset` **整体重置 anchors + offsets**。若 OnOpen 里再次调用，
  OnInit 设置的 OffsetTop/Bottom 会被清零——偏移必须放在 OnOpen 的 preset 调用**之后**。
- VBoxContainer + GrowVertical=Both：内容在 rect 内居中，**位置只取决于
  (OffsetTop+OffsetBottom)/2**（即 rect 中心），两 offset 同时平移不改变内容位置。
  调位置要改变的是**平均值**，不是差值。

### 7.6 按钮等 UI 尺寸：prefab 值 × 1.695 + 截图复核
- Unity prefab 单位 × 1.695 ≈ 1920×1080 像素。按钮 80 units → 136px、字号 33 → 56px。
- 但**必须用运行截图实测复核**（LESSONS §3.2 原则）：本轮按钮间距 prefab 算 8.5px，
  实测 10px，以截图为准。历史批次「560px 宽」就是没做截图复核的反例。

### 7.7 全局调光会连带冲淡塔/道具
- 为匹配地面色调而提高 ambient/light，会把展示塔暗部也冲掉（暗像素 7%→0.5%）。
- 正确做法：**降低 ambient + 提高地面 albedo** 解耦——地面 albedo 可控，塔贴图不可控。
- 验证指标不要只看地面采样点，要同时看**暗像素占比（gray<80）**和**最暗 2% 均值**。

### 7.8 Godot fog ≠ Unity Exp2
- Godot `fog_density`：`1-exp(-d·x)`（线性指数）；Unity FogMode.Exp2：`1-exp(-(d·x)²)`。
- 近距（塔 ~15m）雾量差 2~3 倍——Godot 雾会过度洗白近物。
- 调 fog 必须在**两个距离点**核对：近物（塔）和远景（地面尽头）。
- **解法（2026-09-28）**：Godot `fog_mode=1`（depth）可自定义曲线
  `((d−begin)/(end−begin))^curve` 拟合 Exp2「近平缓/远陡峭」——
  begin=10/end=45/curve=0.88 对 Unity Exp2 0.03 全点位 |Δ|≤9。
  ⚠️ depth 模式下 `fog_density` 是**整体不透明度系数**（0.018≈没雾，须设 1.0）。

### 7.9 Unity m_LocalRotation 才是权威，euler hint 会过期
- `m_LocalEulerAnglesHint` 只是编辑器缓存，脚本/undo 改过旋转后就不同步。
  Menu 相机 hint 24.09° vs 四元数真值 31.80°（`2·acos(w)`），差 7.7° 曾把右塔
  投出画幅、连带阴影"消失"。
- 场景 YAML 提取旋转一律用四元数换算；投影交叉验证（把物体 y 投到像素行）
  是发现此类偏差的可靠手段。

### 7.10 GLB 枢轴 ≠ FBX 枢轴：组装件必须做"落座检查"
- glTF 导出会丢 FBX pivot（如炮塔 pivot 在网格中部→GLB 变网格底部），
  单独看每个 GLB 都"正常"，组装后炮塔悬浮 2.24。
- 排查工具 `tools/inspect_tower_glb.gd`（无头 dump 实例空间 AABB）：
  网格相对节点的 y 范围与 Unity 侧（子节点位姿反推）不一致即为枢轴偏移，
  数值 = 两侧 y-min 之差。修复后用投影（总高 px ÷ px/单位）交叉验证。

### 7.11 macOS 把窗口钳制在可见区：离屏停靠 + ForceDraw 截标准分辨率
- 初始窗口被 macOS 裁到可见区（1920×1080 屏上只得 1830×1018），
  `--borderless`/`--fullscreen` 都躲不开。
- 解法（同 mcp_bridge.gd）：borderless + no-focus + `WindowSetPosition(-9999,-9999)`
  完全离屏后 `WindowSetSize(1920,1080)` 就能生效；被遮挡后引擎停渲染，
  取纹理前 `RenderingServer.ForceDraw(false)` 手动驱动一帧。
  已固化进 ScreenshotDriver（ApplyResolutionLock + Capture）。
- 运行时 `WindowSetSize` 可绕过初始钳制，但窗口仍与可见区相交时高度仍被裁
  （宽度可以超）——必须完全离屏。

### 7.12 Unity 粒子 one_shot 换算：看 lengthInSec，别只看 rateOverTime
- Unity 突发粒子总量 = rateOverTime × `lengthInSec`（系统时长），不是 ×lifetime。
  Menu 主 PFX rate 60/s 但 duration 0.1s → 每次爆发仅 ~6 颗；
  按「rate×lifetime」估成 75 颗会密 12 倍。
- Godot one_shot 对应：`amount = rate×duration`、`explosiveness = 1−duration/lifetime`
  （0.1s/1.25s → 0.92），`lifetime_randomness = 1−min/max` 还原寿命区间；
  `emission_shape=2`（球面）对应 Unity `radiusThickness=0`（贴壳）。

### 7.13 Unity 敌人 prefab 的 Visuals 缩放包装
- Unity 敌人 prefab 把原始 FBX 模型包在 `Visuals` 子节点下做整体缩放
  （Buggy ×0.306 / Tank ×0.375 / Boss ×0.321 / Copter ×1.0），血条挂点高度
  （1.0/1.5/2.0/2.5）是相对 prefab 空间而非模型空间。
- 直接 1:1 实例化 GLB 会让敌人放大约 3 倍，且把按 Unity 高度放的血条
  埋进车体（血条"消失"的真正原因）。
- 排查手段：对照 prefab 各节点 scale（python 解析 YAML）+ GLB AABB 实测
  （`tools/inspect_tower_glb.gd`）；`tools/fix_enemy_scales.py` 批量注入。
- hover 载具的 Visuals pos y（0.246/0.327）是**设计悬浮高度**，不是错误。

### 7.14 billboard quad 必须 Cull Disabled（对齐 Unity Sprites/Default）
- `node.basis = camera.basis` 式 billboard 让 quad 的 +Z 背向相机，
  Godot QuadMesh 默认 CULL_BACK → 整面被剔除、完全不可见（BoxMesh 六面体
  不受影响，所以旧实现没暴露）。
- Unity Sprites/Default 本身 `Cull Off`——对齐素材语义用 `cull_mode = 2`
  （CULL_DISABLED）即修复，且与 Unity 行为一致。

### 7.15 运行时截图的两个陷阱：旧帧纹理与相机每帧复位
- `GetViewport().GetTexture().GetImage()` 返回**上一帧已渲染结果**——移动相机后
  同帧截图拿到的是移动前画面；必须等至少一个渲染帧（或用
  `RenderingServer.ForceDraw` 驱动）再取。
- 相机被 CameraInput/流程接管时，一次性 Pause() 会被广播 Resume() 翻回；
  调试性改机位要**每帧重申位姿**（子节点 ProcessPriority 调晚 + 每帧写
  GlobalTransform），用完恢复原位姿再截 parity 帧。

### 7.16 Unity Gamma 工作流的输出不编码 + 分位数对色调
- Unity Gamma 工作流：光照结果**直接写帧缓冲**（0.4 → 102/255），没有 sRGB 编码；
  Godot Linear 管线同物理值会经 encode 变亮。**给 Godot 配色不能在 albedo 与
  light_energy 上双重提亮**（本轮先提 albedo +20% 再提 energy ×1.7，过曝到 143/105）。
  正确换算：目标帧值 v_srgb → linear = decode(v) → energy = linear/(albedo_lin×N·L)。
- 对色调不要拿**点采样**对齐（两图内容布局有偏移，点会打在不同物体上）；
  用**全局分位数**（p5/p25/p50/p75/p95）刻画明暗结构。且必须**剔除 UI 区域**
  （HUD 芯片/建塔面板的白色块会污染 p95，让人误判场景过暗）。
- 环境材质若 `_SpecColor` 全黑即无镜面（Legacy Diffuse）；Godot 侧调
  roughness/specular 造不出 Unity 烘焙 GI 的亮部时，如实记差异即可。

### 7.17 光照方向映射：直接 M·fwd，不要对旋转矩阵共轭取 Z 列
- 世界映射 M 下，光的**射线方向**按线性部分直接变换：d_g = M·d_u
  （被照点的映射 P+t·d → M·P+t·M·d 决定的）。
- 若对旋转矩阵共轭（M·R·M⁻¹）再取 Z 列，会得到 M·R·M⁻¹·ez = −M·(R·ex)，
  与直接法一般**不相等**（反例：竖直向下光在 M(x,y,z)=(−z,y,−x) 下共轭法给出
  水平 +Z，直接法正确保持向下）。§2.19 的「方向 = M·矩阵 Z 列」即直接法。
- 四元数→前向用矩阵列 3 展开式双重核对（2(xz+wy), 2(yz−wx), 1−2(x²+y²)）。
- 无运行基准图的关卡：光照/材质按场景 YAML 权威值做**数据级校准**，
  截图存档 + 冒烟，诚实记录「无法逐点对照」。

### 7.18 Unity TowerPlacementGrid 原点在「第一格中心」，不是网格中心
- Unity `TowerPlacementGrid`：origin = 第一格 (0,0) 的**中心**，格子向 +x/+z 铺
  `dimensions × gridSize` 米（BoxCollider center = size/2 印证）；网格视觉是
  **运行时逐格 Instantiate PlacementTile**（场景里 Grid 对象无 renderer，编辑器
  下看不到任何网格 mesh）。
- 移植到 Godot（Area 原点 = 网格中心）必须做中心补偿：
  U_center = U_pos + ((dims.x-1)/2, 0, (dims.y-1)/2)，再过映射 G=(-U.z, y, -U.x)。
  直接拿 U_pos 当中心摆 → 整体偏移半个网格（K11 根因之一）。
- 排查工具：`tools/check_grid_depth.gd`——对每个 Area 从上空 raycast 地形表面，
  delta<0 = 沉埋、过大 = 悬空。**双向异常都可能出现**（本轮 L3 沉 1.6~3.6m、
  L4 浮 1.2~6.2m 并存），单猜一种方向会漏。
- 补摆遗漏：Unity 每关还有 N 个 `SingleTowerPlacementArea` 单格摆件
  （L4×9、L5×2），Godot 当年只摆了 Grid 区。单格视觉用
  `SinglePlacementTile.png`（发光六边形），1×1 时免画方框线。
- MainLoop 脚本坑：SceneTree `_process` 返回 true = 请求退出；在其中 `await`
  会因下一帧重入提前退出（continuation 永不恢复）。要跨帧就做帧计数器，
  别在 `_process` 里 await。
