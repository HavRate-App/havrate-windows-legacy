# 哈夫币折算器 · Windows 历史经典版 (`havrate-windows-legacy`)

> **这不是简单的“向下兼容移植”，而是一座致敬 Microsoft Windows 各时代官方设计规范与原生技术栈、且能在各个时代原版裸机系统里真正即开即用的历史博物馆。**  
> 每一代版本都坚持采用**那个时代真实的微软设计语言 + 那个时代裸机预装或零依赖的原生技术栈**独立构建，共享统一、零误差、纯本地离线的折算核心。

如果您正在使用 **Windows 11**，请前往现代旗舰版仓库：  
👉 **[HavRate-App/havrate-windows](https://github.com/HavRate-App/havrate-windows)**（Windows 11 原生版 · WinUI 3 / Fluent 2 · Mica 材质）

---

## 全四代历史经典版一览（原版裸机即开即用矩阵）

| 时代 | 原版裸机目标系统 | 微软官方设计规范 | 原生技术栈 | 裸机运行库要求 & PE 门禁 | 分馆入口 | 状态 |
| :--- | :--- | :--- | :--- | :--- | :--- | :---: |
| **Era 1A** | Windows 10 (1809+) | **Fluent Design 1.0 (MDL2)** | **UWP + WinUI 2.8 (`Version1`)** | 零网络权限沙盒 `.msix` (`x64`/`ARM64`/`x86`)，含 `CompactOverlay` 画中画置顶 | [`editions/Windows10/UWP`](editions/Windows10/UWP) | ✅ 已完成 |
| **Era 1B** | Windows 10 (1903+) | **Fluent Design 1.0 (MDL2)** | **WPF · `.NET Framework 4.8`** | Win10 1903+ **系统预装**，零第三方 DLL，原生 Acrylic 毛玻璃 | [`editions/Windows10/Desktop`](editions/Windows10/Desktop) | ✅ 已完成 |
| **Era 2** | **裸装 Windows 7 RTM/SP1** & Win10/11 | **Windows Aero** | **WPF · `.NET Framework 3.5` + 双 CLR `App.config`** | 2009 原版 Win7 光盘**内置 `.NET 3.5.1` 即开**；Win10/11 自动走内置 CLR 4.0 免弹窗 | [`editions/Windows7`](editions/Windows7) | ✅ 已完成 |
| **Era 3** | **裸装 Windows XP RTM/SP1/SP2/SP3** (2001+) | **Luna Visual Styles** | **纯 C99 Win32 + `ComCtl32 v6` Manifest** | **零 `.NET` · 零 `msvcrt.dll` · 零 `libgcc`**，单文件约 60 KB `.exe`，PE Subsystem `5.1` 自动审计 | [`editions/WindowsXP`](editions/WindowsXP) | ✅ 已完成 |
| **Era 4A** | **裸装 Windows 95 RTM / 98 / 98 SE / ME** (1995+) | **Windows Classic** | **纯 C99 Win32 ANSI (`A`) + GBK (CP936)** | **零 CRT / 零 `msvcrt.dll` / 零 `W` API / 零 `unicows`**，单文件约 55 KB `.exe`，PE `4.0` 自动审计 | [`editions/Windows9x`](editions/Windows9x) | ✅ 已完成 |
| **Era 4B** | **裸装 Windows NT 4.0 / 2000** & XP/7/10/11 | **Windows Classic** | **纯 C99 Win32 Unicode (`W`) + 纯 C UTF-8/16** | **零 CRT / 零 `msvcrt.dll` / 全语种通用**，单文件约 55 KB `.exe`，PE `4.0` 自动审计 | [`editions/Windows9x`](editions/Windows9x) | ✅ 已完成 |

---

## 各时代代表性视觉还原

- **Era 1 · Windows 10（[分馆详情](editions/Windows10/README.md)）**：0px 锐利直角、Acrylic 亚克力毛玻璃侧栏、Reveal Highlight 探照灯边框、Segoe MDL2 Assets、UWP `CompactOverlay` 画中画置顶。
- **Era 2 · Windows Vista / 7（[分馆详情](editions/Windows7/README.md)）**：面向 Win7 原生预装的 `.NET 3.5` WPF 重制，支持真实 `DwmExtendFrameIntoClientArea` Aero 玻璃延伸、双段镜面玻璃高光按钮、`#003399` Main Instruction 皇家蓝主标题、纯矢量 WPF 图标；自带双 CLR `App.config`，在裸装 Win7 与 Win10/11 上都零弹窗启动。
- **Era 3 · Windows XP（[分馆详情](editions/WindowsXP/README.md)）**：纯 C99 Win32 零运行库单文件 + `ComCtl32 v6` 视觉样式清单，在真实 XP 下由 `uxtheme.dll` 渲染原生 Luna 控件；内置经典 Royal Blue 渐变顶栏（`#0054E3 → #5793F8` + `#F9B119` 暖橙底线）、Explorer 蓝渐变左侧任务窗格（`#7BA2E7 → #6375D6`）、`#ECE9D8` Luna 米灰工作区与暖橙高光按钮。
- **Era 4 · Windows 95 / 98 / 2000（[分馆详情](editions/Windows9x/README.md)）**：纯 C99 `-nostdlib` 零 CRT（不链接 `msvcrt.dll` / `libgcc`），纯 32 位大整数引擎，同源双构建：
  - `HavRate-Win95-98-Classic-GBK.exe`：100% ANSI (`A`) API + 构建期转码 GBK (CP936)，直跑 1995 年原版中文 Win95 / Win98 / ME；
  - `HavRate-Win2000-Classic-Unicode.exe`：100% Unicode (`W`) API + 自研 UTF-8/UTF-16 转换，直跑 NT 4.0 / Win2000 及所有现代 Windows（无视系统区域设置）。

---

## 全平台统一核心能力与 CI 自动化门禁

所有时代版本（C# 共享 `Core/HavRate.Core` 与纯 C 自研 `Core/HavRate.NativeC`）均与黄金测试向量 `spec/calc_test_vectors.json` 保持 100% 一致：

- **纯本地离线**：零联网请求、零数据追踪。
- **零误差精确算术**：C# 版内置 `.NET 3.5` 兼容大整数；纯 C 版采用纯 32 位万进制（`BASE = 10000`）大整数，完全不触发 64 位软除（零 `libgcc` 依赖）。
- **完整业务功能**：纯币折算 & 进阶折算、无单位 / `K` / `M` / `B`、全套 40 款皮肤图鉴多选（红皮 / 特殊金皮 / 金皮 / 刀皮）、保险（2/4/6/9 格 + 9格体验卡）、特勤处（体力 / 负重 / 潜水中心 / 洗消舱）、特殊物品（A大子弹 / 六套 / 红弹）、历史记录与搜索、实验室开关、17 项偏好设置。
- **统一快捷键**：`Ctrl+1~5` 切页、`Ctrl+Shift+C` 复制金额、`Ctrl+Alt+C` 复制备注、`Ctrl+Shift+R` 重置、`Ctrl+Shift+T` 置顶。
- **自动化 PE 裸机门禁（`scripts/verify_pe_compat.py`）**：CI 每次构建完 Win95/98、Win2000、WinXP 单文件 `.exe` 后，直接解析 PE32 头与导入表（IAT），强制校验架构为 `i386`、Subsystem/OS 版本号合规、只链接 `KERNEL32/USER32/GDI32/COMCTL32` 且所有导入函数均在对应时代原版系统白名单内。

---

## 仓库结构

```text
havrate-windows-legacy/
├── Core/
│   ├── HavRate.Core/              # C# 多时代共享核心 (netstandard2.0 / net48 / net452 / net40 / net35)
│   ├── HavRate.Core.Tests/        # xUnit 跨平台黄金测试向量校验
│   └── HavRate.NativeC/           # 纯 C99 零 CRT 32 位共享核心 (havoc_core.c + win_crt.c + GBK 转换器)
├── scripts/
│   └── verify_pe_compat.py        # PE 头版本号 + IAT 导入表白名单自动化兼容门禁
├── spec/
│   └── calc_test_vectors.json     # 跨平台算术与备注黄金测试向量
└── editions/
    ├── Windows10/                 # Era 1: Windows 10 · Fluent 1.0 (MDL2)
    │   ├── UWP/                   #   正统 UWP + WinUI 2.8 (Version1)
    │   └── Desktop/               #   独立便携版 WPF .NET 4.8
    ├── Windows7/                  # Era 2: Windows Vista / 7 · Aero (WPF .NET 3.5 + 双 CLR 配置)
    ├── WindowsXP/                 # Era 3: Windows XP · Luna (纯 C99 Win32 + ComCtl32 v6 单文件)
    └── Windows9x/                 # Era 4: Windows 95 / 98 / 2000 · Classic (GBK + Unicode 双单文件)
```

---

## 哈夫币折算器全平台家族

- **Windows 11 旗舰版 (WinUI 3 / Fluent 2)**：[HavRate-App/havrate-windows](https://github.com/HavRate-App/havrate-windows)
- **Windows 历史经典版 (Win10 / Win7 / WinXP / Win9x)**：本仓库
- **Apple 全平台版 (SwiftUI · iOS / iPadOS / macOS)**：[HavRate-App/havrate-apple](https://github.com/HavRate-App/havrate-apple)
- **Android 版 (Kotlin · Jetpack Compose · Material 3)**：[HavRate-App/havrate-android](https://github.com/HavRate-App/havrate-android)

---

*天空属于哈夫克！* · MIT License
