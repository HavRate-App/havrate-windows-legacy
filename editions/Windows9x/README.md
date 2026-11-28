# Era 4 · Windows 95 / 98 / 2000 Classic 版 (`editions/Windows9x`)

- **设计规范**：Microsoft Windows 95 / 98 / 2000 **Windows Classic**（1995–2001）
- **原生技术栈**：**纯 C99 · 原生 Win32 API（32 位 `i486`）· `-nostdlib` 零 CRT**
- **同源双单文件构建（零 `msvcrt.dll` · 零 `libgcc` · 零 `.NET` · 零 `unicows.dll`）**：
  1. **`HavRate-Win95-98-Classic-GBK.exe`**：100% 纯 ANSI (`A`) Win32 API + 构建期转码 GBK (CP936) 字符串 + `CF_TEXT` 剪贴板 + PE `4.0`。专为 **1995 原版简体中文 Windows 95 RTM / Windows 98 / 98 SE / ME** 裸机打造！
  2. **`HavRate-Win2000-Classic-Unicode.exe`**：100% 纯 Unicode (`W`) Win32 API + 纯 C 自研 UTF-8/UTF-16 转换（连 `CP_UTF8` 都不依赖）+ `CF_UNICODETEXT` 剪贴板 + PE `4.0`。专为 **Windows NT 4.0 / Windows 2000** 以及所有现代 Windows（任意语言区域设置）打造！
- 两份单文件均仅链接 `KERNEL32.dll`、`USER32.dll`、`GDI32.dll`、`COMCTL32.dll`，经 CI `scripts/verify_pe_compat.py` 逐符号白名单强制审计。

## 时代视觉特征

- 原生系统灰 `COLOR_3DFACE` 与 3D 立体倒角（`ComCtl32 v5`），`Win98` 经典 `#000080 → #1084D0` 深蓝标题渐变横幅。
- 传统顶部菜单栏（文件 / 查看 / 编辑 / 帮助）+ 经典 3D 属性页选项卡 + 底部凹陷状态栏 + 便携 `havrate-win9x.ini` 配置。
- 完整 5 大页面、40 款皮肤弹窗筛选多选、纯 32 位万进制大整数零误差算术引擎。

## 构建与核心测试

```bash
make test   # 本机运行 15 项纯 32 位零 CRT 黄金测试向量 + 40 款皮肤图鉴校验
make all    # 交叉编译 GBK (Win95/98) 与 Unicode (Win2000) 双单文件 .exe
```
