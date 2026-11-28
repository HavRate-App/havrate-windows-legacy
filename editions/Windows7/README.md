# Era 2 · Windows Vista / 7 Aero 版 (`editions/Windows7`)

- **设计规范**：Microsoft Windows Vista / 7 **Windows Aero**（2007–2012）
- **原生技术栈**：WPF (`PresentationFramework.Aero`) · **`.NET Framework 3.5`** + 双 CLR `App.config`
- **零外部运行库 / 原版裸机即开**：
  - **2009 原版 Windows 7 RTM / SP1 裸机**：系统光盘自带 `.NET Framework 3.5.1`（CLR `v2.0.50727`），解压即开、无需联网安装任何运行库！
  - **现代 Windows 10 / 11**：同目录附带的 `HavRate.Win7.Aero.exe.config` 优先声明 `<supportedRuntime version="v4.0" />`，自动由系统内置 `.NET 4.8` 运行，不会弹出“下载 .NET 3.5”提示！
  - `Core/HavRate.Core` 内置 `net35` 专属无依赖任意精度 `BigInteger`，保持 100% 跨平台零误差算术一致。

## 时代视觉特征

- **真实 Aero Glass**：在开启 DWM 透明的 Windows Vista / 7 上通过 `DwmExtendFrameIntoClientArea` 将顶部玻璃无缝延伸入窗口顶栏；在 Basic 主题或 Win10/11 上自动呈现精致的冰蓝镜面玻璃高光横幅。
- **双段镜面玻璃按钮**、冰蓝渐变左侧控制面板窗格、`#003399` Main Instruction 主指令蓝色大标题。
- **纯矢量 XAML 图标**：不依赖 Win10+ 字体图标，在 Windows Vista / 7 上绝无方块乱码。

## 构建

在 Windows (Visual Studio 2022 / MSBuild) 上：

```powershell
msbuild HavRate.Win7.Aero\HavRate.Win7.Aero.csproj /t:Restore /p:Configuration=Release /p:Platform=AnyCPU
msbuild HavRate.Win7.Aero\HavRate.Win7.Aero.csproj /t:Build /p:Configuration=Release /p:Platform=AnyCPU
```
