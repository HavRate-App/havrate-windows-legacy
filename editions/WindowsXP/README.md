# Era 3 · Windows XP Luna 版 (`editions/WindowsXP`)

- **设计规范**：Microsoft Windows XP **Luna Visual Styles**（2001–2008）
- **原生技术栈**：**纯 C99 · 原生 Win32 API (x86 Unicode) + `ComCtl32 v6` 视觉样式清单**
- **原版裸机零依赖**：
  - **不依赖 `.NET Framework`**（2001 原版 Windows XP RTM/SP1/SP2/SP3 光盘默认不带任何 `.NET`）！
  - **不依赖 `msvcrt.dll` / `libgcc` / VC++ 运行库**（`-nostdlib` + 自研精简 `win_crt.c` + 纯 32 位万进制大整数引擎）。
  - **PE Subsystem `5.1`**，仅链接 `KERNEL32.dll`、`USER32.dll`、`GDI32.dll`、`COMCTL32.dll`，经 CI `scripts/verify_pe_compat.py --target winxp` 强制审计。
  - 单文件 `.exe`（约 60 KB），便携 `havrate-winxp.ini` 配置，在裸装 XP 与 Win7/10/11 上均可直接双击即开。

## 时代视觉特征

- 嵌入 `Microsoft.Windows.Common-Controls 6.0.0.0` 清单，在真实 Windows XP 上由 `uxtheme.dll` 自动绘制正统圆角立体 Luna 控件。
- 顶部 Royal Blue Luna 渐变横幅（`#0054E3 → #5793F8`）配 `#F9B119` 暖橙底线与置顶/重置胶囊按钮。
- 左侧经典 Windows XP Explorer 蓝渐变任务窗格（`#7BA2E7 → #6375D6`）与三组圆角蓝白任务卡（导航、快捷操作、时代铭牌）。
- 右侧 `#ECE9D8` Luna 米灰工作区、`#FFFFFF` 圆角结果白卡与自绘 `#F9B119` 暖橙光晕主按钮。

## 构建与核心测试

```bash
make test   # 本机运行 15 项纯 32 位零 CRT 黄金测试向量 + 40 款皮肤图鉴校验
make        # 使用 i686-w64-mingw32-gcc 交叉编译单文件 dist/HavRate-WinXP-Luna.exe
```
