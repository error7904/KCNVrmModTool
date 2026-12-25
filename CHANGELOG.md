# CHANGELOG

本文件记录 **LGA3647-VrmModTool** 相对原项目 [JDDKCN/KCNVrmModTool](https://github.com/JDDKCN/KCNVrmModTool)（基于提交 `c2710ee`）的全部变更。

## v2.0.0 (2026-12-25)

### 项目更名与独立维护
- 正式更名为 **LGA3647-VrmModTool**（解决方案 `LGA3647-VrmModTool.sln`、工程 `LGA3647-VrmModTool.csproj`、命名空间 `LGA3647VrmModTool.*`、产物 `LGA3647-VrmModTool.exe`），避免与原作者个人标识 `KCN` 混淆，同时保留完整 AGPL-3.0 版权与溯源声明。
- 全面重写 `README.md`，整理双编程器接线说明、机型参考表、命令行文档与常见问题排查，移除了原免责声明中与 AGPL-3.0 冲突的限制性表述。

### 功能与体验优化
- **适配器自动检测（`-auto` 默认）**：无需每次手动指定 `-ch341`，自动优先尝试 CH341A 并回退到 MCP2221a；保留 `-ch341` / `-mcp2221` 强制指定与 `-index N` 多设备选择。
- **刷写前交互确认**：执行任意 VRM 写入命令前展示目标芯片、地址与平台警告，需输入 `y` 确认（支持 `-y` / `--yes` 跳过）。
- **命令行全面增强**：
  - 先解析参数再连接硬件，无参数或 `-h`/`--help` 直接显示用法。
  - 命令与选项不区分大小写，支持 `--` 长参数及 `0x` 十六进制地址前缀。
  - `-detect` 默认 `08 77`，`-scan` 默认 `20 7F`，支持单地址探测与范围合法性检查。
  - 支持标准进程退出码（`0` 成功 / `1` 失败或取消）及非交互管道安全退出。
- **扫描结果汇总**：`-scan` 输出更整洁，结束后汇总发现的 VRM 控制器并直接打印参考刷写命令；修复 PXE1610C 读取失败时可能打印脏数据的问题。

### 代码质量与缺陷修复
- 抽取 `TPS5367xControllerBase`，消除 `TPS53678Controller` 与 `TPS53679Controller` 的重复代码；各控制器统一使用十六进制寄存器常量（底层 PMBus 读写序列与原版完全一致）。
- `II2cAdapter` 继承 `IDisposable`，修复 `CH341Device.Open` 在 `CH341SetStream` 失败时句柄未释放的隐患。
- `I2CommunicationHelper` 更名为 `I2cHelper`，消除内部重复代码。
- 修复 `NativeDllLoader` 中 `LoadLibrary` 缺少 `SetLastError = true` 的 P/Invoke 缺陷。
- 消除全部 11 个可空引用编译警告，通过 `-p:TreatWarningsAsErrors=true` 零警告编译。
- 完善 `.gitattributes`，统一换行符与二进制文件规则。

---

## v1.0.0-ch341 (2026-12-19)

### 新增
- 支持 **CH341A** USB 转 I²C 编程器（`-ch341`）。
- 新增 `Hardware/II2cAdapter.cs` 抽象接口与 `Hardware/CH341Device.cs`（原始 I²C 命令流 + 逐字节 ACK 检查，默认 NAK 掩码 `0x80` 经硬件实测验证）。
- 新增 `-detect` 只读地址探测命令及 `-speed`、`-ackmask`、`-v`、`-nopause` 参数。
- 附带 WCH 官方 32 位 `CH341DLL.DLL` 与 `CH341PAR` 驱动。

### 修改
- 解耦 `MCP2221Device` 与所有 VRM 控制器。
- 目标框架调整为 `net8.0-windows` (LTS)。
- 补充 AGPL-3.0 协议头部、`NOTICE.md`、`CHANGELOG.md` 与启动声明。
