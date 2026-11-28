# 哈夫币折算器 · Windows 历史经典版 (`havrate-windows-legacy`)

> **这不是简单的“向下兼容移植”，而是一座致敬 Microsoft Windows 各时代官方设计规范与原生技术栈的历史博物馆。**  
> 每一代版本都坚持采用**那个时代真实的微软设计语言 + 那个时代主流的原生开发框架**独立构建，同时共享统一、零误差、纯本地离线的折算核心。

如果您正在使用 **Windows 11**，请前往现代旗舰版仓库：  
👉 **[HavRate-App/havrate-windows](https://github.com/HavRate-App/havrate-windows)**（Windows 11 原生版 · WinUI 3 / Fluent 2 · Mica 材质）

---

## 时代版本一览

| 时代 | 目标系统 | 微软官方设计规范 | 原生技术栈 | 标志性视觉与交互还原 | 状态 |
| :--- | :--- | :--- | :--- | :--- | :---: |
| **Era 1A** | Windows 10 (1809+) | **Fluent Design 1.0 (MDL2)** | **UWP + WinUI 2.8 (`Version1`)** | 0px 硬朗直角、真实 Acrylic 毛玻璃侧栏、Reveal Highlight 探照灯边框、Segoe MDL2 Assets、**CompactOverlay 画中画置顶** | ✅ 已完成 |
| **Era 1B** | Windows 10 (1903+) | **Fluent Design 1.0 (MDL2)** | **WPF · `.NET Framework 4.8`** | 独立便携 `.exe`（免证书免安装）、0px 硬朗直角、原生 `SetWindowCompositionAttribute` Acrylic、系统强调色与深浅色同步、窗口置顶 | ✅ 已完成 |
| **Era 2** | Windows Vista / 7 | **Windows Aero** | **WPF · `.NET Framework 4.5.2`** | `PresentationFramework.Aero` 玻璃光泽控件 + `DwmExtendFrameIntoClientArea` 原生毛玻璃标题栏 | 🔜 规划中 |
| **Era 3** | Windows XP | **Luna Visual Styles** | **WinForms · `.NET Framework 4.0`** | 经典蓝/橄榄绿/银灰主题、`ComCtl32 v6` 视觉样式清单、传统高信息密度选项卡布局 | 🔜 规划中 |
| **Era 4** | Windows 95 / 98 / 2000 | **Windows Classic** | **纯 C · Win32 API (x86)** | 经典灰立体倒角 (`3DFACE` / `EDGE_RAISED`)、零运行库依赖、单文件原生 `.exe` | 🔜 规划中 |

---

## 本期收录：Era 1 — Windows 10 · Fluent 1.0 (MDL2)

Windows 10 引入了第一代 **Fluent Design System (MDL2)**，其鲜明特征与 Windows 11 的圆角 Fluent 2 截然不同：

- **0px 锐利直角**：按钮、卡片、输入框、下拉菜单、标签全部保持 Windows 10 时代标志性的硬朗直角。
- **Acrylic 亚克力毛玻璃**：左侧导航栏与 32px 扩展标题栏透出桌面模糊层次，主内容区保持清晰高对比度。
- **Reveal Highlight 探照灯光效**：鼠标悬停时边缘显现清晰的高亮边框反馈。
- **Segoe MDL2 Assets**：原汁原味的 Windows 10 线性图标体系。
- **双分发形态**：
  1. **[`editions/Windows10/Desktop/`](editions/Windows10/Desktop)**：独立便携 `.exe`（基于 Windows 10 1903+ 系统预装的 `.NET Framework 4.8`），单一份便携包同时原生支持 `x86` / `x64` / `ARM64`，**双击即用，无需证书**。
  2. **[`editions/Windows10/UWP/`](editions/Windows10/UWP)**：正统 Windows 10 **UWP 应用包**（`.msix`，`x64` / `ARM64` / `x86`），零网络权限清单（真正沙盒离线），内置 Windows 10 标志性的 **`CompactOverlay` 画中画置顶**模式。
  - 详细规范与构建说明见 [Windows 10 时代分馆说明](editions/Windows10/README.md)。

> [!NOTE]
> GitHub Actions 自动构建的 `.msix` 未包含商业代码签名证书。如需直接开箱即用，推荐下载 **Windows 10 Desktop 便携版（`.exe`）**；`.msix` 可用于自签侧载或上架 Microsoft Store。

---

## 全平台统一核心能力

所有时代版本与现代平台版本共用同一套高精度算术规则与数据模型（`Core/HavRate.Core` + `spec/calc_test_vectors.json`）：

- **纯本地离线**：零联网请求、零数据追踪；UWP 清单零网络 Capability。
- **零误差精确算术**：自研 `ExactDecimal`（基于 `BigInteger` 精确有理数），杜绝浮点误差。
- **纯币折算 & 进阶折算**：完整支持无单位 / `K` / `M` / `B`、40 款皮肤图鉴（红皮 / 特殊金皮 / 金皮 / 刀皮）、保险（2x2 / 2x3 / 3x3 + 体验卡）、特勤处（体力 / 负重 / 潜水 / 去污）、特殊物品（A大子弹 / 六套 / 红弹）。
- **结构化交易备注 & 历史记录**：支持自定义小数位、取整方式、分隔符、自动保存历史与搜索。
- **快捷键支持**：`Ctrl+1~5` 切页、`Ctrl+Shift+C` 复制金额、`Ctrl+Alt+C` 复制备注、`Ctrl+Shift+R` 重置、`Ctrl+Shift+T` 置顶/画中画。

---

## 仓库结构

```text
havrate-windows-legacy/
├── Core/
│   ├── HavRate.Core/              # 多目标共享离线计算核心 (netstandard2.0 / net48 / net452 / net40)
│   └── HavRate.Core.Tests/        # xUnit 跨平台测试向量一致性校验
├── spec/
│   └── calc_test_vectors.json     # 跨平台算术与备注黄金测试向量
└── editions/
    ├── Windows10/                 # Era 1: Windows 10 · Fluent 1.0 (MDL2)
    │   ├── UWP/                   #   正统 UWP + WinUI 2.8 (Version1)
    │   └── Desktop/               #   独立便携版 WPF .NET 4.8
    ├── Windows7/                  # Era 2: Windows Vista / 7 · Aero (规划中)
    ├── WindowsXP/                 # Era 3: Windows XP · Luna (规划中)
    └── Windows9x/                 # Era 4: Windows 95 / 98 / 2000 · Classic (规划中)
```

---

## 哈夫币折算器全平台家族

- **Windows 11 旗舰版 (WinUI 3 / Fluent 2)**：[HavRate-App/havrate-windows](https://github.com/HavRate-App/havrate-windows)
- **Windows 历史经典版 (Win10 / Win7 / WinXP / Win9x)**：本仓库
- **Apple 全平台版 (SwiftUI · iOS / iPadOS / macOS)**：[HavRate-App/havrate-apple](https://github.com/HavRate-App/havrate-apple)
- **Android 版 (Kotlin · Jetpack Compose · Material 3)**：[HavRate-App/havrate-android](https://github.com/HavRate-App/havrate-android)

---

*天空属于哈夫克！* · MIT License
