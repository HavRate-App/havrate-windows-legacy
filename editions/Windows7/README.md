# Era 2 · Windows Vista / 7 — Windows Aero

本目录收录 **哈夫币折算器** 遵循 **Windows Vista / 7 官方 Windows Aero UX 指南** 构建的原生 **WPF (`.NET Framework 4.5.2`)** 版本。

## 设计与精简亮点

- **零第三方运行库**：仅依赖系统框架与内置的 `PresentationFramework.Aero.dll`，构建产物仅 `HavRate.Win7.Aero.exe` + `HavRate.Core.dll`（约 180 KB），免安装免证书双击即用。
- **真实 DWM Aero Glass**：在真实 Windows Vista / 7 上启用 `DwmExtendFrameIntoClientArea` 将系统毛玻璃延伸至顶部命令栏；在 Windows 10 / 11 上自动回退为高还原度 Aero 蓝晶玻璃高光横幅。
- **100% Vista / 7 原生视觉语言**：`#003399` Main Instruction 皇家蓝主标题、双段玻璃高光按钮、蓝宝石玻璃主按钮、冰蓝控制面板导航栏、圆形玻璃折叠箭头、底部详情状态栏、纯矢量 WPF 图标（不依赖 Win10 字体，在老系统零方块缺字）。
- **全功能一致**：完整支持纯币折算、进阶折算（40 款皮肤 / 保险 / 特勤处 / 特殊物品）、历史搜索、实验室开关、17 项设置与快捷键。

## 本地构建

```powershell
dotnet build editions/Windows7/HavRate.Win7.Aero/HavRate.Win7.Aero.csproj -c Release
```
