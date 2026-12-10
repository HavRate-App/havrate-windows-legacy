# Windows 10 版 (`editions/Windows10`)

本目录包含面向 **Windows 10** 的两个兼容版本，共享根目录 [`Core/HavRate.Core`](../../Core/HavRate.Core) 离线折算核心。

## 版本说明

| 目录 | 技术栈 | 目标系统 | 分发形态 | 说明 |
| :--- | :--- | :--- | :--- | :--- |
| **[`Desktop/`](Desktop)** | WPF · `.NET Framework 4.8` | Windows 10 (1903+) / 11 | 独立便携版（单包支持 `x86`/`x64`/`ARM64`） | 免安装、零第三方依赖，支持系统深浅色与窗口置顶 |
| **[`UWP/`](UWP)** | UWP + WinUI 2.8 (`Version1`) | Windows 10 (1809 / 17763+) / 11 | `.msix`（`x64` / `ARM64` / `x86`） | 零网络权限沙盒，支持 `CompactOverlay` 画中画置顶 |

## 快捷键

- `Ctrl + 1 ~ 5`：切换页面（纯币折算 / 进阶折算 / 折算历史 / 实验室 / 设置）
- `Ctrl + Shift + C`：复制折算金额
- `Ctrl + Alt + C`：复制结构化交易备注
- `Ctrl + Shift + R`：重置当前折算页
- `Ctrl + Shift + T`：切换窗口置顶 / 画中画置顶

## 本地构建

### Desktop 便携版（`.NET 4.8 WPF`）
```powershell
dotnet build editions/Windows10/Desktop/HavRate.Win10.Desktop/HavRate.Win10.Desktop.csproj -c Release
```

### UWP 安装包（需安装 Visual Studio UWP 工作负载）
```powershell
msbuild editions/Windows10/UWP/HavRate.Win10.UWP.sln /t:Restore /p:Configuration=Release /p:Platform=x64
msbuild editions/Windows10/UWP/HavRate.Win10.UWP.sln /p:Configuration=Release /p:Platform=x64 /p:GenerateAppxPackageOnBuild=true /p:AppxBundle=Never /p:UapAppxPackageBuildMode=SideloadOnly /p:AppxPackageSigningEnabled=false
```
