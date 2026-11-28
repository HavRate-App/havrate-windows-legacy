# Era 4 · Windows 95 / 98 / 2000 — Windows Classic (Pure C Win32 API)

本目录收录 **哈夫币折算器** 致敬 **Windows 95 / 98 / 2000 经典灰立体倒角界面（Windows Classic）** 的终极精简版 —— **纯 C99 + 原生 Win32 API 单文件可执行程序**！

## 极致精简与时代还原

- **零外部运行库依赖**：不依赖 `.NET`、不依赖 `VC++ Redistributable`、不依赖 `msimg32.dll` 或 `shell32.dll` 扩展，仅链接系统最核心的 `kernel32` / `user32` / `gdi32` / `comctl32` / `msvcrt`，编译产物是**单个约 100 KB 的 `.exe`**！
- **原汁原味 Windows Classic 3D 倒角视觉**：刻意不嵌入 `ComCtl32 v6` 现代主题清单，因此在 Windows 10 / 11 上也会自动以真实的经典灰立体 3D 倒角风格呈现，搭配 Windows 98 经典的 `#000080 → #1084D0` 深蓝渐变标题横幅、传统菜单栏、3D 属性选项卡（`SysTabControl32`）与凹陷状态栏。
- **纯 C 高精度算术核心**：[`src/havoc_core.c`](src/havoc_core.c) 独立实现基于 `10^9` 进制大整数的 `ExactDecimal` 精确有理数引擎，与全平台黄金测试向量（`spec/calc_test_vectors.json`）及 40 款皮肤图鉴保持 100% 比特级一致。
- **便携式 INI 配置**：配置与历史自动保存为程序同目录的 `havrate-win9x.ini`（只读目录自动回退 `%APPDATA%\HavRate\havrate-win9x.ini`）。

## 编译与测试

```bash
# 运行纯 C 核心一致性单元测试（macOS / Linux / Windows 均可）
make test

# 交叉编译 Windows 32 位经典单文件 .exe（需要 mingw-w64）
make
```
