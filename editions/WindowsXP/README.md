# Era 3 · Windows XP — Luna

本目录收录 **哈夫币折算器** 致敬 **Windows XP 官方 Luna Visual Styles** 时代构建的原生 **WinForms (`.NET Framework 4.0`)** 版本。

## 设计与精简亮点

- **极致精简、零第三方运行库**：仅输出 `HavRate.WinXP.Luna.exe` + `HavRate.Core.dll`（约 140 KB），内嵌 `ComCtl32 v6` 视觉样式清单（`app.manifest`），在真实 Windows XP 上自动激活原生 Luna 主题。
- **原汁原味 Windows XP Luna 视觉**：
  - 标志性的 **Explorer 蓝色渐变任务窗格**（`#7BA2E7 → #6375D6`）与圆顶浅蓝任务卡片；
  - **皇家蓝高光标题横幅** + 经典 `#F9B119` Luna 暖橙点缀；
  - 经典的 **`#ECE9D8` Luna 米灰对话底色** 与带暖橙悬停高光边框的圆角按钮；
  - 经典 XP 详情列表（`ListView`）折算历史与底部状态栏。
- **全功能一致**：完整支持纯币折算、进阶折算（40 款皮肤图鉴 / 保险 / 特勤处 / 特殊物品）、历史搜索、实验室、17 项设置与快捷键。

## 本地构建

```powershell
dotnet build editions/WindowsXP/HavRate.WinXP.Luna/HavRate.WinXP.Luna.csproj -c Release
```
