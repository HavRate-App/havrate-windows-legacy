# 哈夫币折算器 · 旧版 Windows 兼容版 (`havrate-windows-legacy`)

以下內容由Gemini貓貓編寫xd

**哈夫币折算器** 的旧版 Windows 向下兼容版本仓库，覆盖 **Windows 95 / 98 / 2000 / XP / Vista / 7 / 10**。  
各版本尽量采用对应系统自带或零外部依赖的原生技术栈构建，在对应旧版系统的默认环境下也能直接离线运行，并与主版本共享一致的高精度折算核心。

如果您正在使用 **Windows 11**，请前往主仓库：  
👉 **[HavRate-App/havrate-windows](https://github.com/HavRate-App/havrate-windows)**

---

## 版本一览

| 版本目录 | 适用系统 | 实现方式 | 运行环境说明 |
| :--- | :--- | :--- | :--- |
| [`editions/Windows10/Desktop`](editions/Windows10/Desktop) | Windows 10 (1903+) / 11 | WPF (`.NET Framework 4.8`) | 便携版，系统预装运行库，解压即用 |
| [`editions/Windows10/UWP`](editions/Windows10/UWP) | Windows 10 (1809+) / 11 | UWP + WinUI 2.8 | `.msix` 侧载包（`x64` / `ARM64` / `x86`），支持画中画置顶 |
| [`editions/Windows7`](editions/Windows7) | Windows Vista / 7 & Win10/11 | WPF (`.NET Framework 3.5`) | 便携版，Win7 裸机系统自带 `.NET 3.5.1` 即开；附带双 CLR 配置，Win10/11 直接走 `.NET 4.x` 免弹窗 |
| [`editions/WindowsXP`](editions/WindowsXP) | Windows XP (RTM–SP3) & 更高版本 | 纯 C99 Win32 + `ComCtl32 v6` | 单文件 `.exe`（约 60 KB），零 `.NET`、零 `msvcrt.dll`、零 `libgcc`，PE Subsystem `5.1` |
| [`editions/Windows9x`](editions/Windows9x) | Windows 95 / 98 / ME | 纯 C99 Win32 ANSI (`A`) + GBK | 单文件 `.exe`（约 55 KB），零 CRT、零 `W` API、零 `unicows`，PE `4.0` |
| [`editions/Windows9x`](editions/Windows9x) | Windows NT 4.0 / 2000 & 更高版本 | 纯 C99 Win32 Unicode (`W`) | 单文件 `.exe`（约 55 KB），零 CRT、不限系统区域设置，PE `4.0` |

---

## 共同功能与校验

所有版本（C# 共享 `Core/HavRate.Core` 与纯 C `Core/HavRate.NativeC`）均通过同一套黄金测试向量 `spec/calc_test_vectors.json` 校验：

- **纯本地离线**：无联网请求、不收集个人数据，配置与历史仅保存于本机。
- **高精度算术**：C# 版内置 `.NET 3.5` 兼容大整数；纯 C 版采用 32 位万进制（`BASE = 10000`）大整数，避免 64 位软除与额外运行库依赖。
- **完整功能**：纯币折算与进阶折算、无单位 / `K` / `M` / `B`、40 款皮肤多选（红皮 / 刀皮及实验室特殊金皮 / 常规金皮）、保险（2/4/6/9 格 + 9格体验卡）、特勤处（体力 / 负重 / 潜水中心 / 洗消舱）、特殊物品计价（A大子弹 / 六套 / 红弹）、历史记录与搜索、实验室开关、偏好设置。
- **统一快捷键**：`Ctrl+1~5` 切页、`Ctrl+Shift+C` 复制金额、`Ctrl+Alt+C` 复制备注、`Ctrl+Shift+R` 重置、`Ctrl+Shift+T` 置顶。
- **CI 兼容性检查**：
  - Win7 版在 CI 中执行 Windows 实机启动 `--smoke-test`，验证主窗口与全部 5 个页面可正常加载。
  - WinXP / Win95 / Win2000 单文件 `.exe` 经 `scripts/verify_pe_compat.py` 自动解析 PE 头与导入表，确认架构、Subsystem 版本号及所有导入函数均在目标系统白名单内。

---

## 仓库结构

```text
havrate-windows-legacy/
├── Core/
│   ├── HavRate.Core/              # C# 共享核心 (netstandard2.0 / net48 / net452 / net40 / net35)
│   ├── HavRate.Core.Tests/        # xUnit 黄金测试向量校验
│   └── HavRate.NativeC/           # 纯 C99 零 CRT 32 位共享核心 (havoc_core.c + win_crt.c + GBK 转换器)
├── scripts/
│   └── verify_pe_compat.py        # PE 头版本号 + IAT 导入表白名单自动化兼容校验
├── spec/
│   └── calc_test_vectors.json     # 跨平台算术与备注黄金测试向量
└── editions/
    ├── Windows10/                 # Windows 10 (UWP + Desktop WPF .NET 4.8)
    ├── Windows7/                  # Windows Vista / 7 (WPF .NET 3.5 + 双 CLR 配置)
    ├── WindowsXP/                 # Windows XP (纯 C99 Win32 + ComCtl32 v6 单文件)
    └── Windows9x/                 # Windows 95 / 98 / 2000 (GBK + Unicode 双单文件)
```

---

## 哈夫币折算器全平台仓库

- **Windows 11 版**：[HavRate-App/havrate-windows](https://github.com/HavRate-App/havrate-windows)
- **旧版 Windows 兼容版 (Win10 / Win7 / WinXP / Win9x)**：本仓库
- **Apple 全平台版 (iOS / iPadOS / macOS)**：[HavRate-App/havrate-apple](https://github.com/HavRate-App/havrate-apple)
- **Android 版**：[HavRate-App/havrate-android](https://github.com/HavRate-App/havrate-android)

---

*天空属于哈夫克！* · MIT License
