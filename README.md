# 基于游戏引擎的实景三维仿真系统——庐山

> 以 Unity 2022 URP 与 Cesium for Unity 为底座，把真实地理坐标下的庐山搬进实时三维场景：真实地形、真实影像、真实三维建筑，叠加可交互的游览路线、景点低空飞行与地形坡度分析。

![Unity](https://img.shields.io/badge/Unity-2022.3.55f1-000000?logo=unity&logoColor=white)
![URP](https://img.shields.io/badge/URP-14.0.11-3D7EAA)
![Cesium for Unity](https://img.shields.io/badge/Cesium%20for%20Unity-1.23.1-6BAA75)
![Platform](https://img.shields.io/badge/Platform-Windows%20%7C%20macOS-blue)
![Language](https://img.shields.io/badge/Code-C%23-239120?logo=csharp&logoColor=white)

---

## 目录

- [项目简介](#项目简介)
- [效果预览](#效果预览)
- [核心功能](#核心功能)
- [技术架构](#技术架构)
- [工程结构](#工程结构)
- [快速开始](#快速开始)
- [使用指南](#使用指南)
- [关键实现说明](#关键实现说明)
- [数据说明](#数据说明)
- [性能优化建议](#性能优化建议)
- [已知限制与后续规划](#已知限制与后续规划)

---

## 项目简介

本项目是一个面向实景三维地理仿真的综合演示系统，以**江西庐山**为仿真区域，探索"游戏引擎 + 真实地理数据"的融合路径：

| 维度 | 说明 |
| --- | --- |
| 仿真区域 | 庐山风景区，约 东经 115.93°–115.99°、北纬 29.54°–29.57° |
| 地理原点 | 经度 `115.9856625`，纬度 `29.5563932`，高程 `1724.44 m` |
| 渲染管线 | Unity 2022.3.55f1 + Universal Render Pipeline 14.0.11 |
| 地理引擎 | Cesium for Unity 1.23.1（Cesium World Terrain + Cesium OSM Buildings） |
| 交互形态 | 桌面端实时三维漫游、路线可视化、景点飞行、坡度分析 |
| 主场景 | `Assets/Scenes/MountainLuScene.unity` |

系统不依赖任何预烘焙的地形网格，而是在运行时按视锥与层级流式加载全球地形与建筑瓦片，因此既能在米级精度下观察山体细节，也能一键飞出庐山俯瞰区域地貌。

## 效果预览

> 本节效果图与后文的架构/流程图集均整理自项目配套毕业论文《基于复合三维引擎的庐山地理实景平台设计与研发》。

### 研究区概况

<p align="center">
  <img src="docs/images/screenshots/study-area.png" alt="庐山研究区区位与高程概况图" width="88%">
</p>
<p align="center"><sub>图 1.2　研究区概况：庐山位于江西省北部，主峰汉阳峰一带高程约 1530 m，山体呈东北—西南走向的地垒式断块山</sub></p>

### 平台主界面与路线总览

<table>
  <tr>
    <td width="50%"><img src="docs/images/screenshots/route-lulin-ruqin.png" alt="如琴湖—芦林湖线路总览"></td>
    <td width="50%"><img src="docs/images/screenshots/route-wangjiapo-2.png" alt="王家坡路线与牯岭镇全景"></td>
  </tr>
  <tr>
    <td align="center"><sub>图 4.6　如琴湖—芦林湖线路：蓝色路线贴合真实地形与湖面展布</sub></td>
    <td align="center"><sub>图 4.8　王家坡路线视角 2：绿色路线沿山脊延伸，左下为牯岭镇建筑群</sub></td>
  </tr>
</table>

### 实习路线细节

<p align="center">
  <img src="docs/images/screenshots/route-wulaofeng.png" alt="五老峰附近黄色路线细节" width="32%">
  <img src="docs/images/screenshots/route-dayueshan-reservoir.png" alt="大月山水库附近红色路线与节点" width="32%">
  <img src="docs/images/screenshots/route-wangjiapo-1.png" alt="王家坡附近绿色路线近景" width="32%">
</p>
<p align="center"><sub>图 4.4 / 图 4.5 / 图 4.7　五老峰（黄）、大月山水库（红）、王家坡（绿）附近路线细节，路点以球体节点标记并抬升于地表之上</sub></p>

### 地形坡度热力分析

<table>
  <tr>
    <td width="50%"><img src="docs/images/screenshots/slope-heatmap-overview.png" alt="庐山 20km×20km 矩形坡度热力总览"></td>
    <td width="50%"><img src="docs/images/screenshots/slope-heatmap-detail.png" alt="庐山山顶坡度热力渲染细节"></td>
  </tr>
  <tr>
    <td align="center"><sub>图 4.13　庐山 20 km × 20 km 矩形坡度热力总览（绿→黄→橙→红表示坡度升高）</sub></td>
    <td align="center"><sub>图 4.14　山顶区域坡度分析与热力渲染细节，热力网格与路线叠加显示</sub></td>
  </tr>
</table>

### 景点子场景飞行

<p align="center">
  <img src="docs/images/screenshots/subscene-ruqinhu.png" alt="如琴湖子场景飞行效果" width="85%">
</p>
<p align="center"><sub>图 4.17　如琴湖子场景效果：通过 CesiumFlyToController 在 ECEF 坐标系下平滑飞抵景点锚点，湖面、路线与景点标注同屏呈现</sub></p>

## 核心功能

### 1. 真实地理场景与流式加载
- 基于 `CesiumGeoreference` 建立庐山本地坐标系，所有物体均以**经纬度高程**定位，脱离硬编码的世界坐标。
- 地形来自 Cesium World Terrain，建筑来自 Cesium OSM Buildings，均以 3D Tiles 方式按需加载。
- URP 高质量渲染配置，配合平行光与全局 Volume 完成光照、阴影与色调控制。

### 2. 游览路线可视化
- 从 `Assets/GISData/routePoints/` 读取 4 条路线（L1–L4）的 CSV 坐标点，每 10 行抽稀一次，每条约 80 个采样点。
- 每个路点生成带 `CesiumGlobeAnchor` 的节点对象，精确锚定在地表上方（默认抬高 10 m，避免被地形遮挡）。
- `LineRenderer` 每帧跟随节点刷新，形成贴合地形的彩色路线；4 条路线分别以红、蓝、绿、黄区分。

### 3. 景点飞行漫游
- `flyToController` 内置三个景点子场景：**芦林湖**、**如琴湖**、**大月山**。
- 调用 `CesiumFlyToController.FlyToLocationEarthCenteredEarthFixed` 在 ECEF 坐标系下做平滑飞行，俯仰角默认 `-45°`，兼顾镜头视野与地形沉浸感。

### 4. 地形坡度分析
- 以地理原点为中心、默认 `10 km` 半径、`500 m` 间隔构建 `41 × 41` 采样网格。
- 调用 `Cesium3DTileset.SampleHeightMostDetailed` 分批（每批 50 点）异步采样最精细层级的地形高程。
- 计算每个格网点的坡度（度），生成动态网格并交给自定义 URP Shader 渲染热力图。
- 同步绘制**坡度剖面曲线**：沿路线逐段计算坡度，在 UI 面板中以折线图展示（最大刻度 45°）。

## 技术架构

```mermaid
flowchart TB
    subgraph Data["地理数据层"]
        CSV["路线 CSV<br/>GISData/routePoints"]
        ION["Cesium ion<br/>World Terrain / OSM Buildings"]
    end

    subgraph Runtime["Cesium 运行时"]
        GEO["CesiumGeoreference<br/>庐山原点"]
        TS["Cesium3DTileset<br/>流式加载 / 高程采样"]
        FLY["CesiumFlyToController<br/>ECEF 平滑飞行"]
    end

    subgraph Logic["业务逻辑层"]
        LC["lineController<br/>路点生成 + 折线刷新"]
        SLOPE["SlopeVisualizer<br/>网格采样 + 坡度计算"]
        FC["flyToController<br/>景点飞行调度"]
    end

    subgraph Render["表现层"]
        LINE["LineRenderer<br/>彩色路线"]
        MESH["动态坡度网格<br/>Custom/SlopeHeatmap"]
        UI["Canvas UI<br/>路线 / 景点 / 坡度面板"]
    end

    CSV --> LC
    ION --> TS
    GEO --> LC
    GEO --> SLOPE
    TS --> SLOPE
    LC --> LINE
    SLOPE --> MESH
    FC --> FLY
    UI --> LC
    UI --> FC
    UI --> SLOPE
```

### 架构与流程图集

以下图集摘自毕业论文第 1、3、4 章，可与上图及 `Assets/Scripts/` 源码对照阅读。

**① 技术路线总览（图 1.1）**——从平台架构、多源数据集成、核心功能实现到应用输出的四阶段研究路线：

<p align="center">
  <img src="docs/images/architecture/tech-roadmap.png" alt="技术路线图：平台架构、数据集成、功能实现、应用输出" width="96%">
</p>

**② 双引擎耦合总体架构（图 3.1–3.2）**——GIS 引擎与游戏引擎的空间语义对齐、数据互操作层与双向数据流，以及松/紧耦合范式对比和 Cesium for Unity 插件式集成方案：

<p align="center">
  <img src="docs/images/architecture/dual-engine-coupling.png" alt="双擎耦合总体架构、松耦合与紧耦合架构对比、Cesium for Unity 插件式集成方案" width="100%">
</p>

**③ 系统总体架构（图 3.8）**——数据层、服务层、引擎层、表现层四层结构及数据流向：

<p align="center">
  <img src="docs/images/architecture/system-architecture.png" alt="庐山三维地理实景平台系统总体架构示意图" width="96%">
</p>

**④ 双模式数据加载策略（图 3.9）**——Cesium ion 云端 3D Tiles 流式加载与本地 CSV / 模型静态加载两条链路，在统一数据对象层汇入渲染管线：

<p align="center">
  <img src="docs/images/architecture/dual-mode-loading.png" alt="云端流式加载与本地静态加载双模式架构" width="92%">
</p>

**⑤ 实习路线数据解析流程（图 4.2）**——两步路 App 采集 KML、ArcGIS 处理导出 CSV、Unity 中按步长采样为 `List<LatLngPoint>` 的完整数据管线：

<p align="center">
  <img src="docs/images/architecture/route-data-pipeline.png" alt="路线数据从两步路 KML 到 Unity CSV 解析的技术逻辑架构" width="100%">
</p>

**⑥ 路线渲染流程（图 4.3）**——CSV 采样、椭球体节点实例化循环、`LineRenderer` 与每帧更新协程构成的贴合地形渲染机制：

<p align="center">
  <img src="docs/images/architecture/route-rendering-flow.png" alt="实习路线渲染流程：节点实例化循环与帧率更新机制" width="92%">
</p>

**⑦ 坡度分析与热力渲染全流程（图 4.9）**——高程采样、规则网格重建、Horn 算子梯度估计、坡度图生成、网格 UV 编码到 Shader 热力渲染的六步流水线：

<p align="center">
  <img src="docs/images/architecture/slope-analysis-flow.png" alt="基于 Cesium for Unity 的实时坡度分析与热力渲染六步流程" width="100%">
</p>

**⑧ 热力图 Shader 渲染流程（图 4.12）**——URP 透明混合状态配置、顶点 UV 传递、片元着色器五级坡度颜色映射与透明度曲线：

<p align="center">
  <img src="docs/images/architecture/slope-shader-flow.png" alt="坡度梯度热力图 URP 自定义 Shader 渲染流程" width="100%">
</p>

## 工程结构

```text
MountLuUpLoad_副本/
├── Assets/
│   ├── Scenes/
│   │   └── MountainLuScene.unity      # 主场景（地形、建筑、相机、UI、全部控制器）
│   ├── Scripts/
│   │   ├── LineController.cs          # CSV 路点读取、路线折线、坡度剖面
│   │   ├── SlopeVisualizer.cs         # 地形高程采样、坡度计算、热力图网格
│   │   └── flyToController.cs         # 景点子场景飞行
│   ├── Shaders/
│   │   └── SlopeHeatmap.shader        # URP 坡度热力图着色器
│   ├── GISData/routePoints/           # L1–L4 路线 CSV
│   ├── buildingModels/                # 庐山会议旧址三维模型与贴图（大文件需自行放置）
│   ├── material/                      # 路线与热力图材质
│   ├── prefabs/                       # 路点预制体
│   ├── UI/                            # UI 图片资源
│   ├── Settings/                      # URP 管线、Renderer、后处理配置
│   └── CesiumSettings/                # Cesium ion 服务与缓存配置
├── docs/images/                       # 论文配套架构图与效果截图（README 引用）
├── Packages/manifest.json             # 依赖（Cesium for Unity、URP、TMP 等）
└── ProjectSettings/                   # Unity 工程设置
```

## 快速开始

### 环境要求
- Unity **2022.3.55f1**（其他 2022.3 LTS 版本通常兼容）
- Cesium for Unity **1.23.1**（通过 `https://unity.pkg.cesium.com` 作用域注册表安装）
- 可访问 Cesium ion 与瓦片服务的网络环境

### 步骤
1. 克隆仓库并直接用 Unity Hub 打开工程目录。
2. 首次打开时 Unity 会依据 `Packages/manifest.json` 自动还原依赖。
3. **配置 Cesium ion 令牌**（本仓库出于安全考虑未提交令牌文件）：
   - 打开 `Window > Cesium`，登录自己的 Cesium ion 账号；或
   - 新建 `Assets/CesiumSettings/Resources/CesiumIonServers/ion.cesium.com.asset` 并填入你的访问令牌。
   - 账号需具备 World Terrain 与 OSM Buildings 资源的访问权限。
4. 打开 `Assets/Scenes/MountainLuScene.unity`，点击 Play。

## 使用指南

场景左侧为路线面板，右侧为景点与坡度分析面板：

| 控件 | 功能 |
| --- | --- |
| `Btn_Line1` ~ `Btn_Line4` | 加载对应路线，按红/蓝/绿/黄绘制贴合地形的折线 |
| `Btn_Clr` | 清除当前路线节点与折线 |
| `Btn_flyToLuLinHu` | 飞向芦林湖（115.9343, 29.5450, 1044.4 m） |
| `Btn_flyToRuQinHu` | 飞向如琴湖（115.9705, 29.5509, 1160.9 m） |
| `Btn_flyToDaYueShan` | 飞向大月山（115.9857, 29.5564, 1724.4 m） |
| `Btn_CalculateSlope` | 计算当前路线坡度并生成地形坡度热力图与剖面曲线 |
| `Btn_ClearSlope` | 关闭热力图并清空剖面曲线 |

## 关键实现说明

### 地理坐标到引擎坐标
所有空间对象都通过 `CesiumGlobeAnchor.longitudeLatitudeHeight` 直接使用经纬度高程定位，由 Cesium 内部完成 WGS84 → ECEF → Unity 世界坐标的变换，避免手工换算带来的累积误差。

### 路线渲染流程
1. `lineController` 按路径读取 CSV，每 10 行取 1 个采样点以控制节点数量。
2. 每个采样点实例化预制体，挂载 `CesiumGlobeAnchor` 并抬升 `heightOffset`（默认 10 m）。
3. 一个常驻协程每帧把节点世界坐标写入 `LineRenderer`，保证路线在相机移动与瓦片流式加载时始终贴合地表。

### 坡度计算
- 格网坡度：`slope = atan(√(dx² + dz²) / interval)`，其中 `dx`、`dz` 为相邻格点高差。
- 路线坡度：逐段取相邻节点高程差与水平距离求 `atan`，得到每段坡度角。
- 采样失败时使用回退高程，避免整块热力图因个别瓦片缺失而中断。

### 热力图着色
`SlopeHeatmap.shader` 为透明叠加 Pass，按坡度分段映射颜色：`<5°` 深蓝、`5–15°` 绿→黄、`15–25°` 黄→橙、`25–35°` 橙→红、`>35°` 红，并用 `smoothstep` 控制过渡带透明度。

## 数据说明

### 路线 CSV
文件位于 `Assets/GISData/routePoints/L1CSV.csv` ~ `L4CSV.csv`，前三列有效：

| 列 | 含义 | 示例 |
| --- | --- | --- |
| `POINT_X` | 经度 | `115.972767` |
| `POINT_Y` | 纬度 | `29.570316` |
| `POINT_Z` | 高程（m） | `1062.75` |

### 三维模型（未随仓库提交）
`Assets/buildingModels/` 中的原始模型文件体积超出 GitHub 单文件限制，已加入 `.gitignore`。克隆后如需完整的庐山会议旧址模型，请将以下文件放回原目录：

- `LuShanHuiYi.obj`（约 452 MB）
- `Meshy_AI_lushanhuiyi_0402071713_texture.glb`（约 162 MB）
- `Meshy_AI_lushanhuiyi_0402071713_texture.bin`（约 152 MB）

对应的 `.mtl`、`.gltf` 与贴图仍在仓库中，缺失时场景其余功能不受影响。

## 性能优化建议

- **控制采样规模**：坡度分析的采样点数按 `(2 × radius / interval + 1)²` 增长，优先调整半径而非减小采样间隔。
- **分批异步采样**：保持每批 50 点的节奏，避免一次性阻塞主线程。
- **瓦片预算**：在 `Cesium3DTileset` 上调节最大屏幕空间误差与缓存大小，平衡画质与显存占用。
- **路线节点复用**：切换路线时先 `ClearNodes()`，防止节点与协程累积。
- **按需启停热力图**：分析完成后可关闭网格对象，仅保留剖面曲线。

## 已知限制与后续规划

- 当前坡度采样以矩形网格覆盖区域，后续可改为沿路线缓冲区生成条带网格，减少无效采样。
- 坡度热力图使用固定 45° 上限映射，后续可开放为运行时参数并在 UI 中显示图例。
- 路线节点按固定步长抽稀，后续可根据曲率自适应抽稀，兼顾精度与性能。
- 计划补充：第一人称/无人机视角切换、景点图文信息面板、多路线叠加对比、飞行轨迹录制与回放。

---

本项目用于实景三维仿真与地理可视化技术的研究与展示，配套毕业论文为《基于复合三维引擎的庐山地理实景平台设计与研发》，README 中的架构图与效果图均整理自该论文。地理数据归 Cesium ion 及各原始数据提供方所有，使用前请遵守相应授权条款。
