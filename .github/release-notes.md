以下内容由Gemini猫猫编写xd

**哈夫币折算器 · 旧版 Windows 兼容版（`havrate-windows-legacy`）** 发布 `v{{VERSION}}`！

本仓库提供面向 **Windows 95 / 98 / 2000 / XP / Vista / 7 / 10** 的向下兼容版本。各版本均按对应系统的默认运行环境构建（免装额外运行库、纯本地离线运行），并共享统一的高精度折算核心与 40 款皮肤图鉴。

> 如果您正在使用 **Windows 11**，请前往主仓库下载：  
> 👉 **[HavRate-App/havrate-windows](https://github.com/HavRate-App/havrate-windows)**

---

## 📦 下载指引（按系统版本选择）

| 适用系统 | 推荐下载文件 | 说明 |
| :--- | :--- | :--- |
| **Windows 10 / 11（便携版，推荐）** | `HavRate-{{VERSION}}-Win10-Desktop-Portable.zip` | WPF `.NET Framework 4.8`，解压即用，零第三方依赖 |
| **Windows 10 / 11（UWP 侧载包）** | `HavRate-{{VERSION}}-Win10-UWP-x64-unsigned.msix`<br>`HavRate-{{VERSION}}-Win10-UWP-ARM64-unsigned.msix`<br>`HavRate-{{VERSION}}-Win10-UWP-x86-unsigned.msix` | UWP + WinUI 2.8，支持画中画置顶（未签名构建产物，日常使用请优先选择上方便携版） |
| **Windows 7 / Vista（亦兼容 Win10/11）** | `HavRate-{{VERSION}}-Win7-Aero-Portable.zip` | WPF `.NET Framework 3.5` + 双 CLR 配置，裸装 Win7 RTM/SP1 直接运行，Win10/11 自动走内置 `.NET 4.x` 免弹窗 |
| **Windows XP（亦兼容 Vista~Win11）** | `HavRate-{{VERSION}}-WinXP-Luna-x86.exe` | 纯 C99 Win32 单文件（零 `.NET`、零 `msvcrt.dll`、零 `libgcc`），通过裸 XP PE 导入表校验 |
| **Windows 95 / 98 / 98 SE / ME** | `HavRate-{{VERSION}}-Win95-98-Classic-GBK-x86.exe` | 纯 C99 Win32 ANSI + GBK 单文件（零 CRT、零 `W` API、零 `unicows`），通过裸 Win95 PE 导入表校验 |
| **Windows NT 4.0 / 2000（亦兼容 XP~Win11）** | `HavRate-{{VERSION}}-Win2000-Classic-Unicode-x86.exe` | 纯 C99 Win32 Unicode 单文件（零 CRT、不限系统区域设置），通过裸 Win2000 PE 导入表校验 |

另附 **`SHA256SUMS.txt`** 用于校验所有发行包完整性。

---

## ✨ 主要功能

- **纯币折算**：自定义折算比例（如 `1:53`）与单位切换（无 / `K` / `M` / `B`），精确有理数算法，零浮点误差，一键复制金额或结构化备注。
- **进阶折算**：内置 **40 款皮肤多选**（红皮 / 刀皮，及实验室开启的特殊金皮 / 常规金皮）、**保险格数与 9 格体验卡**、**特勤处等级**（体力 / 负重 / 潜水中心 / 洗消舱）以及 **特殊物品计价**（A大子弹 / 六套 / 红弹自动累加总价并输出明细）。
- **折算历史与个性化设置**：本地自动记录与搜索历史（支持 `20` / `50` / `100` 条上限）、默认启动页 / 单位 / 比例 / 单价配置、小数位数与取整方式、备注分隔符自定义、实验室功能开关。
- **统一快捷键**：`Ctrl+1~5` 切页、`Ctrl+Shift+C` 复制金额、`Ctrl+Alt+C` 复制备注、`Ctrl+Shift+R` 重置当前页、`Ctrl+Shift+T` 窗口置顶。

---

## 🔒 隐私与说明

- 全版本均为纯本地离线工具，不申请网络能力、不联网、不收集或上传任何个人数据；历史记录与偏好设置仅保存在本机。
- 内置皮肤列表、默认单价与比例仅供参考，请结合实际行情自行调整。

*天空属于哈夫克！*
