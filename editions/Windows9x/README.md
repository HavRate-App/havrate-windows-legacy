# Windows 95 / 98 / 2000 版 (`editions/Windows9x`)

- **实现方式**：**纯 C99 · 原生 Win32 API（32 位 `i486`）· `-nostdlib` 零 CRT**
- **同源双单文件构建（零 `msvcrt.dll` · 零 `libgcc` · 零 `.NET` · 零 `unicows.dll`）**：
  1. **`HavRate-Win95-98-Classic-GBK.exe`**：纯 ANSI (`A`) Win32 API + 构建期转码 GBK (CP936) 字符串 + `CF_TEXT` 剪贴板 + PE `4.0`，适用于原版简体中文 **Windows 95 / 98 / 98 SE / ME**。
  2. **`HavRate-Win2000-Classic-Unicode.exe`**：纯 Unicode (`W`) Win32 API + 纯 C 自研 UTF-8/UTF-16 转换 + `CF_UNICODETEXT` 剪贴板 + PE `4.0`，适用于 **Windows NT 4.0 / 2000** 及所有现代 Windows（不限系统区域设置）。
- 两份单文件均仅链接 `KERNEL32.dll`、`USER32.dll`、`GDI32.dll`、`COMCTL32.dll`，经 CI `scripts/verify_pe_compat.py` 逐符号白名单自动校验，配置保存在便携 `havrate-win9x.ini`。

## 构建与测试

```bash
make test   # 运行 15 项纯 32 位零 CRT 黄金测试向量 + 40 款皮肤图鉴校验
make all    # 交叉编译 GBK (Win95/98) 与 Unicode (Win2000) 双单文件 .exe
```
