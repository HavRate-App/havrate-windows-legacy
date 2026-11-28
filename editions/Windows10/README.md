# Era 1 · Windows 10 — Fluent Design 1.0 (MDL2)

本目录收录 **哈夫币折算器** 严格遵循 **Windows 10 官方 Fluent Design 1.0 (MDL2)** 设计规范构建的两个原生版本，共享仓库根目录的 [`Core/HavRate.Core`](../../Core/HavRate.Core) 离线高精度折算引擎。

---

## 视觉与交互还原要点

- **0px 硬朗直角**：全界面按钮、卡片、输入框、下拉框与标签均坚持 Windows 10 时代标志性的直角几何语言（与 Windows 11 的圆角 Fluent 2 明显区分）。
- **Acrylic 亚克力毛玻璃**：左侧导航栏与 32px 标题栏呈现真实的 Windows 10 亚克力半透明磨砂层次。
- **Reveal Highlight 探照灯边框**：鼠标悬停控件边缘高亮反馈。
- **Segoe MDL2 Assets**：原汁原味的 Windows 10 系统图标字体。
- **极简标题栏 + 侧栏置顶**：标题栏仅保留品牌徽标与「哈夫币折算器」，将置顶/画中画开关收纳在左侧导航栏底部。

---

## 双版本对比

| 目录 | 技术栈 | 目标系统 | 分发形态 | 特色能力 |
| :--- | :--- | :--- | :--- | :--- |
| **[`Desktop/`](Desktop)** | WPF · `.NET Framework 4.8` | Windows 10 (1903+) / 11 | 独立便携 `.exe`（免证书免安装，单包原生适配 `x86`/`x64`/`ARM64`） | 原生 `SetWindowCompositionAttribute` Acrylic、拖动防卡顿回退、系统深浅色与强调色同步、窗口置顶 |
| **[`UWP/`](UWP)** | UWP + WinUI 2.8 (`ControlsResourcesVersion="Version1"`) | Windows 10 (1809 / 17763+) / 11 | `.msix`（`x64` / `ARM64` / `x86`） | 真正 UWP 零网络权限沙盒、原生 Reveal Highlight、**`CompactOverlay` 画中画置顶**、Windows 10 纯蓝直角磁贴 |

---

## 快捷键

- `Ctrl + 1 ~ 5`：切换页面（纯币折算 / 进阶折算 / 折算历史 / 实验室 / 设置）
- `Ctrl + Shift + C`：复制折算金额
- `Ctrl + Alt + C`：复制结构化交易备注
- `Ctrl + Shift + R`：重置当前折算页
- `Ctrl + Shift + T`：切换窗口置顶 / `CompactOverlay` 画中画置顶

---

## 本地构建

### 1. Desktop 便携版（`.NET 4.8 WPF`）
```powershell
dotnet build editions/Windows10/Desktop/HavRate.Win10.Desktop/HavRate.Win10.Desktop.csproj -c Release
```

### 2. UWP 安装包（需安装 Visual Studio UWP 工作负载）
```powershell
msbuild editions/Windows10/UWP/HavRate.Win10.UWP.sln /t:Restore /p:Configuration=Release /p:Platform=x64
msbuild editions/Windows10/UWP/HavRate.Win10.UWP.sln /p:Configuration=Release /p:Platform=x64 /p:GenerateAppxPackageOnBuild=true /p:AppxBundle=Never /p:UapAppxPackageBuildMode=SideloadOnly /p:AppxPackageSigningEnabled=false
```
