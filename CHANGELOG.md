# CHANGELOG

本文件记录 KCNVrmModTool-CH341 相对原项目 [JDDKCN/KCNVrmModTool](https://github.com/JDDKCN/KCNVrmModTool)（基于提交 `c2710ee`）的修改。

## v1.0.0-ch341 (2026-12-19)

### 新增
- 支持 **CH341A** USB 转 I²C 编程器（`-ch341`）。
- 新增 `Hardware/II2cAdapter.cs`：I²C 适配器接口。
- 新增 `Hardware/CH341Device.cs`：用 I²C 原始命令流组包，每个字节都检查 ACK；NAK 掩码默认 `0x80`（已实测）。
- 新增全局选项：`-speed`、`-ackmask`、`-v`、`-nopause`。
- 新增只读命令 `-detect`，列出总线上有应答的地址。
- 附带 WCH 官方 `CH341DLL.DLL`（32 位），见 [NOTICE.md](NOTICE.md)。

### 修改
- `MCP2221Device` 改为实现 `II2cAdapter`；`I2CommunicationHelper`、`VrmScannerService`、`AbstractVrmController` 以及各 VRM 控制器改为依赖 `II2cAdapter`。VRM 读写逻辑没有改动。
- `Program.cs`：增加适配器选择、参数解析和版权/协议提示。
- 目标框架从 `net9.0-windows` 改为 `net8.0-windows`（LTS）。
- README：新增 CH341A 使用说明以及来源与协议说明。
