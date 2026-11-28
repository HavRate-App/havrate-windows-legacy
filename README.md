# 哈夫币折算器 · Windows 历史经典版 (`havrate-windows-legacy`)

> **这不是简单的“向下兼容移植”，而是一座致敬 Microsoft Windows 各时代官方设计规范与原生技术栈的历史博物馆。**  
> 每一代版本都坚持采用**那个时代真实的微软设计语言 + 那个时代主流的原生开发框架**独立构建，同时追求**极简依赖与轻量体积**，共享统一、零误差、纯本地离线的折算核心。

如果您正在使用 **Windows 11**，请前往现代旗舰版仓库：  
👉 **[HavRate-App/havrate-windows](https://github.com/HavRate-App/havrate-windows)**（Windows 11 原生版 · WinUI 3 / Fluent 2 · Mica 材质）

---

## 全四代历史经典版一览

| 时代 | 目标系统 | 微软官方设计规范 | 原生技术栈 | 依赖与体积精简度 | 分馆入口 | 状态 |
| :--- | :--- | :--- | :--- | :--- | :--- | :---: |
| **Era 1A** | Windows 10 (1809+) | **Fluent Design 1.0 (MDL2)** | **UWP + WinUI 2.8 (`Version1`)** | 零网络权限沙盒 `.msix` (`x64`/`ARM64`/`x86`)，含 `CompactOverlay` 画中画置顶 | [`editions/Windows10/UWP`](editions/Windows10/UWP) | ✅ 已完成 |
| **Era 1B** | Windows 10 (1903+) | **Fluent Design 1.0 (MDL2)** | **WPF · `.NET Framework 4.8`** | 零第三方 DLL，约 200 KB 独立便携版，原生 Acrylic 毛玻璃 | [`editions/Windows10/Desktop`](editions/Windows10/Desktop) | ✅ 已完成 |
| **Era 2** | Windows Vista / 7 | **Windows Aero** | **WPF · `.NET Framework 4.5.2`** | 零第三方 DLL，约 180 KB 便携版，真实 `DwmExtendFrameIntoClientArea` Aero 玻璃 | [`editions/Windows7`](editions/Windows7) | ✅ 已完成 |
| **Era 3** | Windows XP | **Luna Visual Styles** | **WinForms · `.NET Framework 4.0`** | 零第三方 DLL，约 140 KB 便携版，`ComCtl32 v6` + Explorer 蓝渐变任务窗格 | [`editions/WindowsXP`](editions/WindowsXP) | ✅ 已完成 |
| **Era 4** | Windows 95 / 98 / 2000 | **Windows Classic** | **纯 C99 · 原生 Win32 API (x86)** | **零运行库依赖**（不依赖 `.NET` / `VC++`），**单文件约 100 KB `.exe`** | [`editions/Windows9x`](editions/Windows9x) | ✅ 已完成 |

---

## 各时代代表性视觉还原

- **Era 1 · Windows 10（[分馆详情](editions/Windows10/README.md)）**：0px 锐利直角、Acrylic 亚克力毛玻璃侧栏、Reveal Highlight 探照灯边框、Segoe MDL2 Assets、UWP `CompactOverlay` 画中画置顶。
- **Era 2 · Windows Vista / 7（[分馆详情](editions/Windows7/README.md)）**：真实 DWM Aero 玻璃延伸、双段镜面玻璃高光按钮、`#003399` Main Instruction 皇家蓝主标题、冰蓝控制面板导航窗格、纯矢量 WPF 图标。
- **Era 3 · Windows XP（[分馆详情](editions/WindowsXP/README.md)）**：Explorer 经典蓝渐变左侧任务窗格（`#7BA2E7 → #6375D6`）、`#ECE9D8` Luna 米灰底色、标志性 `#F9B119` 暖橙悬停按钮高光与经典 `ListView` 历史详情表。
- **Era 4 · Windows 95 / 98 / 2000（[分馆详情](editions/Windows9x/README.md)）**：纯 C 原生 Win32 零依赖单文件，经典灰 3D 立体倒角（`ComCtl32 v5`）、Win98 `#000080 → #1084D0` 深蓝标题渐变横幅、传统菜单栏、3D 属性选项卡与便携 `INI` 存储。

> [!TIP]
> 想要最省心、免证书双击直接体验？
> - **Win10 / Win7 / WinXP 便携版** 均无任何第三方运行库 DLL，解压直接运行 `.exe`；
> - **Win9x 经典单文件版** 更是零运行库单 `.exe`，从上世纪的 Windows 95/98/2000 到最新的 Windows 11 均可直接双击启动。

---

## 全平台统一核心能力

所有时代版本（C# 共享 `Core/HavRate.Core` 与纯 C 自研 `havoc_core.c`）均与黄金测试向量 `spec/calc_test_vectors.json` 保持 100% 一致：

- **纯本地离线**：零联网请求、零数据追踪。
- **零误差精确算术**：基于任意精度大整数的精确有理数运算，杜绝浮点误差。
- **纯币折算 & 进阶折算**：完整支持无单位 / `K` / `M` / `B`、40 款皮肤图鉴（红皮 / 特殊金皮 / 金皮 / 刀皮）、保险（2/4/6/9 格 + 9格体验卡）、特勤处（体力 / 负重 / 潜水中心 / 洗消舱）、特殊物品（A大子弹 / 六套 / 红弹）。
- **结构化交易备注 & 历史记录**：支持自定义小数位、取整方式、分隔符、自动保存历史与搜索。
- **统一快捷键**：`Ctrl+1~5` 切页、`Ctrl+Shift+C` 复制金额、`Ctrl+Alt+C` 复制备注、`Ctrl+Shift+R` 重置、`Ctrl+Shift+T` 置顶。

---

## 仓库结构

```text
havrate-windows-legacy/
├── Core/
│   ├── HavRate.Core/              # 多目标共享离线核心 (netstandard2.0 / net48 / net452 / net40)
│   └── HavRate.Core.Tests/        # xUnit 跨平台黄金测试向量校验
├── spec/
│   └── calc_test_vectors.json     # 跨平台算术与备注黄金测试向量
└── editions/
    ├── Windows10/                 # Era 1: Windows 10 · Fluent 1.0 (MDL2)
    │   ├── UWP/                   #   正统 UWP + WinUI 2.8 (Version1)
    │   └── Desktop/               #   独立便携版 WPF .NET 4.8
    ├── Windows7/                  # Era 2: Windows Vista / 7 · Aero (WPF .NET 4.5.2)
    ├── WindowsXP/                 # Era 3: Windows XP · Luna (WinForms .NET 4.0)
    └── Windows9x/                 # Era 4: Windows 95 / 98 / 2000 · Classic (纯 C Win32 单文件)
```

---

## 哈夫币折算器全平台家族

- **Windows 11 旗舰版 (WinUI 3 / Fluent 2)**：[HavRate-App/havrate-windows](https://github.com/HavRate-App/havrate-windows)
- **Windows 历史经典版 (Win10 / Win7 / WinXP / Win9x)**：本仓库
- **Apple 全平台版 (SwiftUI · iOS / iPadOS / macOS)**：[HavRate-App/havrate-apple](https://github.com/HavRate-App/havrate-apple)
- **Android 版 (Kotlin · Jetpack Compose · Material 3)**：[HavRate-App/havrate-android](https://github.com/HavRate-App/havrate-android)

---

*天空属于哈夫克！* · MIT License
