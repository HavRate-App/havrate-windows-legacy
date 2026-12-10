# Windows Vista / 7 版 (`editions/Windows7`)

- **实现方式**：WPF · **`.NET Framework 3.5`** + 双 CLR `App.config`
- **兼容性说明**：
  - **原版 Windows 7 RTM / SP1 裸机**：系统默认内置 `.NET Framework 3.5.1`（CLR `v2.0.50727`），解压即开，无需额外安装运行库。
  - **Windows 10 / 11**：同目录附带的 `HavRate.Win7.Aero.exe.config` 优先声明 `<supportedRuntime version="v4.0" />`，直接由系统内置 `.NET 4.8` 运行，不会弹出下载 `.NET 3.5` 的提示。
  - `Core/HavRate.Core` 内置 `net35` 兼容大整数实现，与新版保持一致的精确算术结果；界面图标均为纯矢量 XAML，不依赖 Win10+ 字体图标。

## 构建

在 Windows (Visual Studio 2022 / MSBuild) 上：

```powershell
msbuild HavRate.Win7.Aero\HavRate.Win7.Aero.csproj /t:Restore /p:Configuration=Release /p:Platform=AnyCPU
msbuild HavRate.Win7.Aero\HavRate.Win7.Aero.csproj /t:Build /p:Configuration=Release /p:Platform=AnyCPU
```
