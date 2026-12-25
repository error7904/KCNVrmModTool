// LGA3647-VrmModTool - https://github.com/error7904/LGA3647-VrmModTool
// Original work Copyright (C) 2023-2025 剧毒的KCN (JDDKCN) - https://github.com/JDDKCN/KCNVrmModTool
// Modified by error7904 on 2026-12-19, 2026-12-25: renamed to LGA3647-VrmModTool, auto-detect adapter, parse-first CLI,
//   pre-flash confirmation, -detect command, proper exit codes.
//
// This program is free software: you can redistribute it and/or modify it under the terms of
// the GNU Affero General Public License as published by the Free Software Foundation, version 3.
// This program is distributed WITHOUT ANY WARRANTY. See the LICENSE file for details.

using System.Text;
using LGA3647VrmModTool.Hardware;
using LGA3647VrmModTool.Models;
using LGA3647VrmModTool.Services;
using LGA3647VrmModTool.VRM;

namespace LGA3647VrmModTool
{
    internal static class Program
    {
        private const string Version = "2.0.0";
        private static readonly string Title = $"LGA3647-VrmModTool v{Version} - LGA3647 服务器 VRM 功率墙解锁工具 (CH341A / MCP2221a)";

        private static int Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.InputEncoding = Encoding.UTF8;
            try { Console.Title = Title; } catch { /* 忽略非交互终端 */ }

            PrintBanner();

            var options = CommandLineParser.Parse(args, out string? parseError);
            if (options == null)
            {
                Console.WriteLine($"参数错误: {parseError}\n");
                PrintUsage();
                WaitIfNeeded(noPause: args.Any(a => a.Equals("-nopause", StringComparison.OrdinalIgnoreCase) || a.Equals("--no-pause", StringComparison.OrdinalIgnoreCase)));
                return 1;
            }

            if (options.Command == Command.Help)
            {
                PrintUsage();
                WaitIfNeeded(options.NoPause);
                return 0;
            }

            using II2cAdapter? device = ConnectAdapter(options);
            if (device == null)
            {
                WaitIfNeeded(options.NoPause);
                return 1;
            }

            int exitCode = ExecuteCommand(options, device);
            WaitIfNeeded(options.NoPause);
            return exitCode;
        }

        private static void PrintBanner()
        {
            Console.WriteLine(Title);
            Console.WriteLine("https://github.com/error7904/LGA3647-VrmModTool");
            Console.WriteLine("Copyright (C) 2026 error7904. Derivative of JDDKCN/KCNVrmModTool (C) 2023-2025 剧毒的KCN.");
            Console.WriteLine("License: GNU AGPL-3.0 | WITHOUT ANY WARRANTY | 仅限 LGA3647 平台\n");
        }

        private static void WaitIfNeeded(bool noPause)
        {
            if (noPause || Console.IsInputRedirected)
                return;

            Console.WriteLine("\n请按任意键退出程序...");
            Console.ReadKey(intercept: true);
        }

        private static II2cAdapter? ConnectAdapter(CommandOptions options)
        {
            if (options.Adapter == AdapterMode.Ch341)
            {
                var ch = TryOpenCh341(options, out string err);
                if (ch == null)
                {
                    Console.WriteLine(err);
                    Console.WriteLine("CH341PAR 驱动下载: https://www.wch.cn/downloads/CH341PAR_ZIP.html");
                }
                return ch;
            }

            if (options.Adapter == AdapterMode.Mcp2221)
            {
                var mcp = TryOpenMcp2221(options, out string err);
                if (mcp == null)
                {
                    Console.WriteLine(err);
                    Console.WriteLine("MCP2221a 驱动下载: https://ww1.microchip.com/downloads/aemDocuments/documents/OTH/ProductDocuments/SoftwareLibraries/Firmware/MCP2221_Windows_Driver_2021-02-22.zip");
                }
                return mcp;
            }

            // Auto 模式：优先尝试 CH341A，未连接时自动回退到 MCP2221a
            var autoCh = TryOpenCh341(options, out string chErr);
            if (autoCh != null)
                return autoCh;

            var autoMcp = TryOpenMcp2221(options, out string mcpErr);
            if (autoMcp != null)
                return autoMcp;

            Console.WriteLine("未检测到已连接的 USB-I²C 编程器（已自动尝试 CH341A 与 MCP2221a）：");
            Console.WriteLine($"  - CH341A  : {chErr}");
            Console.WriteLine($"  - MCP2221a: {mcpErr}");
            Console.WriteLine("\n驱动下载地址：");
            Console.WriteLine("  - CH341PAR 驱动: https://www.wch.cn/downloads/CH341PAR_ZIP.html");
            Console.WriteLine("  - MCP2221a 驱动: https://ww1.microchip.com/downloads/aemDocuments/documents/OTH/ProductDocuments/SoftwareLibraries/Firmware/MCP2221_Windows_Driver_2021-02-22.zip");
            return null;
        }

        private static CH341Device? TryOpenCh341(CommandOptions options, out string error)
        {
            var dev = new CH341Device(options.DeviceIndex)
            {
                SpeedMode = options.Ch341SpeedMode,
                NakMask = options.Ch341NakMask,
                Verbose = options.Verbose
            };

            if (!dev.Open(out error))
                return null;

            Console.WriteLine($"已连接 {dev.Name} | I²C 速度: {dev.SpeedLabel} | NAK 掩码: 0x{dev.NakMask:X2}\n");
            return dev;
        }

        private static MCP2221Device? TryOpenMcp2221(CommandOptions options, out string error)
        {
            var dev = new MCP2221Device();
            if (!dev.Initialize(out error))
                return null;

            dev.SelectDevice((int)options.DeviceIndex);
            Console.WriteLine($"已连接 {dev.Name} (#{options.DeviceIndex})\n");
            return dev;
        }

        private static int ExecuteCommand(CommandOptions options, II2cAdapter device)
        {
            if (options.Command == Command.Detect)
            {
                RunDetect(device, options.StartAddress, options.EndAddress);
                return 0;
            }

            if (options.Command == Command.Scan)
            {
                var scanner = new VrmScannerService(device);
                scanner.ScanRange(options.StartAddress, options.EndAddress, options.Verbose);
                return 0;
            }

            IVrmController controller = options.Command switch
            {
                Command.MP2955A => new MP2955AController(device),
                Command.PXE1610C => new PXE1610CController(device),
                Command.TPS53679 => new TPS53679Controller(device),
                Command.TPS53678 => new TPS53678Controller(device),
                _ => throw new InvalidOperationException($"不支持的命令: {options.Command}")
            };

            if (!ConfirmWrite(device, controller.ModelName, options))
            {
                Console.WriteLine("已取消操作，未写入任何数据。");
                return 1;
            }

            int failed = 0;
            foreach (byte addr in options.Addresses)
            {
                if (controller.SetIccMaxToMaximum(addr) != 0)
                    failed++;
            }

            if (failed > 0)
            {
                Console.WriteLine($"执行结束：{options.Addresses.Count - failed}/{options.Addresses.Count} 个地址成功，{failed} 个失败。");
                return 1;
            }

            Console.WriteLine($"全部 {options.Addresses.Count} 个目标地址处理完成。请将服务器完全断电后重新上电生效。");
            return 0;
        }

        private static bool ConfirmWrite(II2cAdapter device, string modelName, CommandOptions options)
        {
            if (options.AssumeYes)
                return true;

            string addrList = string.Join(", ", options.Addresses.Select(a => $"0x{a:X2}"));
            Console.WriteLine("⚠ 即将修改 VRM 寄存器并写入非易失性存储（NVM/OTP）：");
            Console.WriteLine($"  适配器  : {device.Name}");
            Console.WriteLine($"  目标芯片: {modelName}");
            Console.WriteLine($"  目标地址: {addrList}");
            Console.WriteLine("  重要警告: 仅限 LGA3647 平台！请勿用于 LGA4189/4677/7529/4710，否则可能导致主板变砖。");
            Console.Write("确认继续请输入 y 后回车（输入其他内容取消，或使用 -y 跳过确认）: ");

            string? input = Console.ReadLine();
            Console.WriteLine();
            return input != null && input.Trim().Equals("y", StringComparison.OrdinalIgnoreCase);
        }

        private static void RunDetect(II2cAdapter device, byte start, byte end)
        {
            Console.WriteLine($"只读检测 I²C 地址 0x{start:X2} - 0x{end:X2}（读取寄存器 0x00，不写入任何数据）：");
            int found = 0;
            int total = 0;
            var buf = new byte[4];

            for (int a = start; a <= end; a++)
            {
                total++;
                if (device.ReadBlock((byte)(a << 1), buf, 1, 100000, 0, 0x00) == 0)
                {
                    Console.WriteLine($"  [0x{a:X2}] 有应答 (reg00 = 0x{buf[0]:X2})");
                    found++;
                }
            }

            Console.WriteLine($"\n检测完成：共 {found} 个地址有应答。");
            if (total > 8 && found == total)
                Console.WriteLine("警告：所有地址都有应答，可能是总线未上拉、接线错误或 -ackmask 不匹配。");
            else if (found == 0)
                Console.WriteLine("提示：没有任何应答。请检查 SDA/SCL/GND 接线、3.3V 电平、驱动模式及服务器 BMC 是否加载完毕。");
        }

        private static void PrintUsage()
        {
            Console.WriteLine("用法:");
            Console.WriteLine("  LGA3647-VrmModTool [全局选项] <命令> [地址...]\n");
            Console.WriteLine("命令（不区分大小写，地址为十六进制，支持 0x 前缀）:");
            Console.WriteLine("  -detect [start] [end]      只读列出有应答的 I²C 地址（默认 08 77）");
            Console.WriteLine("  -scan [start] [end]        扫描受支持的 VRM 控制器（默认 20 7F）");
            Console.WriteLine("  -PXE1610C <addr1> [addr2]  解锁 PXE1610C IccMax");
            Console.WriteLine("  -TPS53679 <addr1> [addr2]  解锁 TPS53679 IccMax");
            Console.WriteLine("  -TPS53678 <addr1> [addr2]  解锁 TPS53678 IccMax");
            Console.WriteLine("  -MP2955A  <addr1> [addr2]  解锁 MP2955A  IccMax\n");
            Console.WriteLine("全局选项:");
            Console.WriteLine("  -auto                      自动检测适配器（默认：优先 CH341A，其次 MCP2221a）");
            Console.WriteLine("  -ch341                     强制使用 CH341A");
            Console.WriteLine("  -mcp2221                   强制使用 MCP2221a");
            Console.WriteLine("  -index N                   多设备时指定设备序号（0-15，默认 0）");
            Console.WriteLine("  -speed N                   CH341A I²C 速度: 20 / 100 / 400 / 750 kHz（默认 100）");
            Console.WriteLine("  -ackmask XX                CH341A NAK 位掩码，十六进制（默认 80）");
            Console.WriteLine("  -y, --yes                  刷写前跳过交互确认");
            Console.WriteLine("  -v, --verbose              打印详细调试日志 / CH341A 原始收发字节");
            Console.WriteLine("  -nopause                   结束时不等待按键");
            Console.WriteLine("  -h, --help                 显示此帮助信息\n");
            Console.WriteLine("示例:");
            Console.WriteLine("  LGA3647-VrmModTool -detect");
            Console.WriteLine("  LGA3647-VrmModTool -scan");
            Console.WriteLine("  LGA3647-VrmModTool -PXE1610C 40 42");
            Console.WriteLine("  LGA3647-VrmModTool -ch341 -v -detect 28");
        }
    }
}
