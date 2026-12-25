# LGA3647-VrmModTool

[![License: AGPL v3](https://img.shields.io/badge/License-AGPL%20v3-blue.svg)](LICENSE)
[![Platform](https://img.shields.io/badge/Platform-Windows%20x86-lightgrey.svg)]()
[![.NET](https://img.shields.io/badge/.NET-8.0-purple.svg)]()
[![Adapters](https://img.shields.io/badge/USB--I2C-CH341A%20%7C%20MCP2221a-green.svg)]()

一个用于解除 **LGA3647** 服务器主板 VRM（电压调节模块）电流/功率墙限制（`IccMax`）的命令行工具，支持 **CH341A** 与 **MCP2221a** 两种 USB 转 I²C 编程器。

> 本项目基于 [JDDKCN/KCNVrmModTool](https://github.com/JDDKCN/KCNVrmModTool) 独立衍生与维护（by **error7904**），遵循原项目 **GNU AGPL-3.0** 协议开源。使用问题与功能建议请直接在本仓库提交 Issue，勿打扰原项目作者。

---

## 重要警告（操作前必读）

> [!CAUTION]
> 1. **仅限 LGA3647 平台使用！** 请勿对 **LGA4189、LGA4677、LGA7529、LGA4710** 等后续平台强刷。新平台 VRM 控制器已启用加密或保护机制，强刷会导致主板变砖。
> 2. **CH341A 电平警告：** 常见黑色 CH341A 编程器默认 I²C 电平为 **5V**，而服务器 VRM PMBus 总线通常为 **3.3V**。直接连接可能损坏 VRM 芯片或 BMC！使用前**必须将 CH341A 改装为 3.3V 电平，或串联双向 I²C 电平转换模块**。
> 3. **禁止连接 VCC：** 仅连接 **SDA、SCL、GND** 三根线，切勿将编程器的 3.3V / 5V 供电脚接到主板排针上。
> 4. **风险自负：** 修改 VRM 固件/NVM（部分型号如 PXE1610C 为有限次数 OTP）存在失去原厂保修与硬件损坏风险。本程序按 AGPL-3.0 协议以“现状”提供，不提供任何担保（WITHOUT ANY WARRANTY）。

---

## 特性概览

- **双编程器支持 & 自动识别**：同时支持廉价易得的 **CH341A** 与原版 **MCP2221a**；默认自动检测已连接设备（优先 CH341A，其次 MCP2221a），也可通过 `-ch341` / `-mcp2221` 手动指定。
- **可靠的 CH341A ACK 检测**：基于 CH341 I²C 原始命令流（`CMD_I2C_STREAM`）逐字节采集 ACK/NAK 状态，避免 `CH341StreamI2C` 无法检测无应答导致扫描误判的问题（默认 100kHz，兼顾不支持时钟拉伸的特性）。
- **只读检测与智能扫描**：内置纯只读 `-detect` 命令验证接线；`-scan` 结束后自动汇总识别结果，直接生成参考刷写命令（PXE1610C 同步显示当前 `ICC_MAX` 与剩余可写次数）。
- **刷写前二次确认**：写入 VRM 非易失性存储前会列出目标芯片与地址并要求输入 `y` 确认（脚本场景可用 `-y` 跳过），减少误操作。
- **开箱即用**：Release 提供 32 位自包含单文件可执行程序，目标电脑无需安装 .NET 运行时，随包附带所需 DLL 与驱动。

---

## 硬件准备与接线

从 [Releases 页面](https://github.com/error7904/LGA3647-VrmModTool/releases) 下载最新压缩包并解压。

### 方案 A：使用 CH341A（推荐）

1. **硬件确认**：将编程器跳线帽置于 **I2C/SPI（编程器）模式**（切勿放在串口模式），并确认已做好 **3.3V 电平改装** 或接好 **3.3V/5V I²C 电平转换模块**。
2. **安装驱动**：运行 Release 包内的 `CH341PAR_Driver\SETUP.EXE`（或从 [WCH 官网下载 CH341PAR](https://www.wch.cn/downloads/CH341PAR_ZIP.html)）。安装完成后，设备管理器中应出现 `USB-EPP/I2C... CH341A`（注意：**不是** `CH341SER` 串口驱动）。
3. **文件位置**：确保 32 位 `CH341DLL.DLL` 与 `LGA3647-VrmModTool.exe` 位于同一目录（Release 包内已配好）。
4. **接线**：将 CH341A 的 **SDA、SCL、GND** 分别接到主板 VRM 编程排针（**VCC 悬空不接**）。

### 方案 B：使用 MCP2221a

1. 准备 **MCP2221a** 开发板与 **JST-SH 1.0 4pin 转杜邦母头** 线材：

| MCP2221a 开发板 | JST-SH 4pin 转换线 |
| :---: | :---: |
| ![MCP2221a](./Docs/images/MCP2221a.png) | ![JST-SH4pin](./Docs/images/JST.png) |

2. 安装 [MCP2221a Windows 驱动](https://ww1.microchip.com/downloads/aemDocuments/documents/OTH/ProductDocuments/SoftwareLibraries/Firmware/MCP2221_Windows_Driver_2021-02-22.zip)。
3. 线序参考（以浪潮 SA5212M5 主板 `2C0_PWR` 3 针公头为例，带小箭头一端为第 1 针；开发板母座从左侧起为第 1 针）：
   - 开发板第 1 针（GND） → 主板第 3 针
   - 开发板第 2 针（VCC） → **不连接**
   - 开发板第 3 针（SDA） → 主板第 1 针
   - 开发板第 4 针（SCL） → 主板第 2 针

> 不同品牌/型号主板排针定义与丝印位置可能不同，动手前请先用万用表确认 GND 与 3.3V 信号脚。

---

## 操作步骤

1. **断电接线**：将服务器完全断电，按上文接好 **SDA / SCL / GND**。
2. **通电待机**：插上服务器电源线（**不要按开机键**），等待 1–2 分钟直至服务器 **BMC 完全启动完毕**（降低与 BMC 争抢总线的概率）。
3. **只读验证接线**（不写入任何数据）：
   ```powershell
   LGA3647-VrmModTool.exe -detect
   ```
   正常情况下应看到总线上有若干个地址应答（例如 `0x40`、`0x42`）。若无任何应答或所有地址全部应答，请先排查接线与驱动，**不要继续刷写**。
4. **扫描识别 VRM 芯片**：
   ```powershell
   LGA3647-VrmModTool.exe -scan
   ```
   扫描完成后程序会列出识别到的控制器型号、地址以及建议执行的刷写命令。
5. **解除功率墙（写入 `IccMax = 0xFF`）**：
   根据上一步扫描结果（并核对下表机型），执行对应芯片命令，按提示输入 `y` 确认：
   ```powershell
   LGA3647-VrmModTool.exe -PXE1610C 40 42
   ```
6. **断电重启生效**：刷写完成后拔掉编程器，将服务器**彻底断电（拔掉交流电源线等待 10 秒以上）**，再重新通电开机即可生效。

---

## 支持的 VRM 芯片与常见机型参考

> 下表为社区常见 LGA3647 机型参考，同型号不同批次主板地址可能存在差异，**请务必以实际 `-scan` 扫描结果为准**。

| 常见机型 | VRM 控制器 | 参考命令 |
| :--- | :---: | :--- |
| 浪潮 SA5112M5 / SA5212M5 | `PXE1610C` | `LGA3647-VrmModTool -PXE1610C 40 42` |
| 超微 X11DPU | `PXE1610C` | `LGA3647-VrmModTool -PXE1610C 50 52` |
| Intel S2600WF | `PXE1610C` | `LGA3647-VrmModTool -PXE1610C 28 38` |
| Intel S2600BP | `PXE1610C` | `LGA3647-VrmModTool -PXE1610C 30 38` |
| Dell Precision 7820 / 7920 | `PXE1610C` | `LGA3647-VrmModTool -PXE1610C 60 62` |
| 超微 X11DPL / X11DPLH | `TPS53679` | `LGA3647-VrmModTool -TPS53679 58 60` |
| 超微 X11SPM / X11DPi | `MP2955A` | `LGA3647-VrmModTool -MP2955A 20 21` |
| 其他搭载 TPS53678 的 LGA3647 主板 | `TPS53678` | `LGA3647-VrmModTool -TPS53678 <addr1> [addr2]` |

---

## 命令行参考

```text
LGA3647-VrmModTool [全局选项] <命令> [地址...]
```

### 命令（不区分大小写，地址支持 `40` 或 `0x40`）

| 命令 | 说明 |
| :--- | :--- |
| `-detect [start] [end]` | 只读检测 I²C 总线上有应答的地址（默认 `08 77`，也可只填单个地址） |
| `-scan [start] [end]` | 扫描识别受支持的 VRM 控制器（默认 `20 7F`） |
| `-PXE1610C <addr1> [addr2...]` | 将指定地址的 PXE1610C `IccMax` 修改为最大值 (`0xFF`) 并保存 |
| `-TPS53679 <addr1> [addr2...]` | 将指定地址的 TPS53679 `IccMax` 修改为最大值 (`0xFF`) 并保存 |
| `-TPS53678 <addr1> [addr2...]` | 将指定地址的 TPS53678 `IccMax` 修改为最大值 (`0xFF`) 并保存 |
| `-MP2955A <addr1> [addr2...]` | 将指定地址的 MP2955A `IccMax` 修改为最大值 (`0xFF`) 并保存 |

### 全局选项

| 选项 | 说明 |
| :--- | :--- |
| `-auto` | 自动识别已连接的编程器（默认：先 CH341A，后 MCP2221a） |
| `-ch341` | 强制使用 CH341A |
| `-mcp2221` | 强制使用 MCP2221a |
| `-index N` | 多设备接入时指定设备序号（`0`–`15`，默认 `0`） |
| `-speed N` | CH341A I²C 时钟频率：`20` / `100` / `400` / `750` kHz（默认 `100`，CH341 不支持时钟拉伸，不建议调高） |
| `-ackmask XX` | CH341A 应答状态字节的 NAK 位掩码，十六进制（默认 `80`，已实测） |
| `-y`, `--yes` | 刷写前跳过交互确认（用于自动化脚本） |
| `-v`, `--verbose` | 输出详细扫描日志与 CH341A 原始 TX/RX 字节流 |
| `-nopause`, `--no-pause` | 程序结束时不等待按键直接退出 |
| `-h`, `--help` | 显示帮助信息 |

### 常用示例

```powershell
# 查看帮助
LGA3647-VrmModTool -h

# 自动识别编程器并只读探测总线
LGA3647-VrmModTool -detect

# 调试单个地址 (如 0x28)，打印 CH341A 原始收发字节
LGA3647-VrmModTool -ch341 -v -detect 28

# 扫描 VRM 并自动给出参考命令
LGA3647-VrmModTool -scan

# 强制使用 CH341A 20kHz 低速扫描（总线干扰大时可用）
LGA3647-VrmModTool -ch341 -speed 20 -scan

# 刷写两颗 PXE1610C（地址 0x40 与 0x42）
LGA3647-VrmModTool -PXE1610C 40 42
```

---

## 常见问题排查

- **提示“CH341A 设备未找到”**：
  1. 确认安装的是 **CH341PAR**（并口/I2C/SPI 驱动），而不是 `CH341SER`（串口驱动）。
  2. 检查 CH341A 板上跳线是否插在 **1-2 脚（I2C/SPI 模式）**，而非串口模式。
- **`-detect` 没有任何地址应答**：
  - 检查 SDA / SCL 是否接反、是否共地（GND）、电平转换模块两侧参考电源是否正常，以及服务器是否已通电并等待 BMC 加载完成。
  - 若总线存在干扰，可尝试降速：`LGA3647-VrmModTool -ch341 -speed 20 -detect`。
- **`-detect` 所有地址都提示有应答**：
  - 通常是总线缺少上拉电阻、电平转换异常或线路短路；可用 `-v` 查看原始 RX 字节辅助定位。
- **PXE1610C 的 `剩余可写次数`（`remaining attempts`）**：
  - PXE1610C 内部采用 OTP 存储，写入次数有限；若扫描显示当前 `ICC_MAX` 已经是 `0xFF (255A)`，程序会自动跳过写入，不会浪费次数。

---

## 工作原理与项目结构

服务器主板上的 VRM 控制器（PXE1610C / TPS53679 / TPS53678 / MP2955A）通过 PMBus（基于 SMBus / I²C）对外暴露配置寄存器，其中 `IccMax` 决定了单路 CPU 供电允许的最大电流上限。本工具通过 USB-I²C 桥接器校验目标芯片 ID 后，将 `IccMax` 寄存器写入最大值 `0xFF`（255A）并触发控制器内部 NVM/OTP 保存命令，从而让主板支持更高 TDP 的处理器（如 8259CL / 8272CL / 8275CL 等，需配合满足规格的散热与电源）。

```text
LGA3647-VrmModTool/
├── Program.cs                        # 入口、适配器自动发现、刷写二次确认
├── Hardware/
│   ├── II2cAdapter.cs                # USB-I²C 桥接器抽象接口 (IDisposable)
│   ├── I2cHelper.cs                  # PMBus PAGE 切换与读写重试封装
│   ├── CH341Device.cs                # CH341A 原始 I²C 命令流实现 (逐字节 ACK)
│   ├── MCP2221Device.cs              # MCP2221a 适配器封装
│   └── NativeDllLoader.cs            # 内嵌 MCP2221DLL-UM_x86.dll 动态加载
├── Models/
│   └── CommandOptions.cs             # 命令行与适配器选项模型
├── Services/
│   ├── CommandLineParser.cs          # 参数解析与合法性校验
│   └── VrmScannerService.cs          # VRM 芯片探测、汇总与命令建议
├── VRM/
│   ├── IVrmController.cs             # VRM 控制器接口
│   ├── AbstractVrmController.cs      # VRM 控制器公共基类
│   ├── PXE1610CController.cs         # Infineon/Primarion PXE1610C 实现
│   ├── MP2955AController.cs          # MPS MP2955A 实现
│   ├── TPS5367xControllerBase.cs     # TI TPS5367x 公共实现
│   ├── TPS53678Controller.cs         # TI TPS53678
│   └── TPS53679Controller.cs         # TI TPS53679
└── Resources/
    ├── CH341DLL.DLL                  # WCH 官方 32 位库（见 NOTICE.md）
    └── MCP2221DLL-UM_x86.dll         # Microchip 官方 32 位库（见 NOTICE.md）
```

---

## 从源码构建

需要 **.NET 8.0 SDK**（Windows）：

```powershell
# 普通编译（32 位 x86，零警告校验）
dotnet build LGA3647-VrmModTool.sln -c Release -p:TreatWarningsAsErrors=true

# 发布 32 位自包含单文件（目标电脑无需安装 .NET）
dotnet publish LGA3647-VrmModTool.csproj -c Release -r win-x86 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true -o dist\LGA3647-VrmModTool
```

---

## 来源、协议与第三方声明

- **原项目**：[**JDDKCN/KCNVrmModTool**](https://github.com/JDDKCN/KCNVrmModTool)，Copyright (C) 2023-2025 剧毒的KCN，感谢原作者的开源贡献。
- **独立衍生与修改**：**LGA3647-VrmModTool**，Copyright (C) 2026 error7904。完整变更记录见 [CHANGELOG.md](CHANGELOG.md)，所有修改/新增源码文件头部均已标注修改信息。
- **开源协议**：本项目沿用原项目的 [**GNU Affero General Public License v3.0 (AGPL-3.0)**](LICENSE)。你可以按相同协议自由使用、修改与再分发，但必须保留版权声明并公开修改后的源代码。
- **免费声明**：本项目完全免费开源，谨防付费倒卖骗局。
- **第三方二进制组件**：`CH341DLL.DLL`（WCH）、`MCP2221DLL-UM_x86.dll`（Microchip）及 Release 附带驱动的归属与官方下载源见 [NOTICE.md](NOTICE.md)。
