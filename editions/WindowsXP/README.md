# Windows XP 版 (`editions/WindowsXP`)

- **实现方式**：**纯 C99 · 原生 Win32 API (x86 Unicode) + `ComCtl32 v6` Manifest**
- **兼容性说明**：
  - **不依赖 `.NET Framework`**（原版 Windows XP RTM–SP3 默认不预装 `.NET`）。
  - **不依赖 `msvcrt.dll` / `libgcc` / VC++ 运行库**（`-nostdlib` + 自研 `win_crt.c` + 纯 32 位万进制大整数引擎）。
  - **PE Subsystem `5.1`**，仅链接 `KERNEL32.dll`、`USER32.dll`、`GDI32.dll`、`COMCTL32.dll`，经 CI `scripts/verify_pe_compat.py --target winxp` 自动校验。
  - 单文件 `.exe`（约 60 KB），便携 `havrate-winxp.ini` 配置，在裸装 XP 及更高版本 Windows 上均可直接运行。

## 构建与测试

```bash
make test   # 运行 15 项纯 32 位零 CRT 黄金测试向量 + 40 款皮肤图鉴校验
make        # 使用 i686-w64-mingw32-gcc 交叉编译单文件 dist/HavRate-WinXP-Luna.exe
```
