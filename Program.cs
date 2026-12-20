// KCNVrmModTool-CH341 - https://github.com/error7904/KCNVrmModTool
// Original work Copyright (C) 2023-2025 剧毒的KCN (JDDKCN) - https://github.com/JDDKCN/KCNVrmModTool
// Modified by error7904 on 2026-12-19: added CH341A adapter selection, global options and -detect command.
//
// This program is free software: you can redistribute it and/or modify it under the terms of
// the GNU Affero General Public License as published by the Free Software Foundation, version 3.
// This program is distributed WITHOUT ANY WARRANTY. See the LICENSE file for details.
using KCNVrmModTool.Hardware;
using KCNVrmModTool.Models;
using KCNVrmModTool.Services;
using KCNVrmModTool.VRM;
using System.Globalization;
using System.Text;

namespace KCNVrmModTool
{
    internal class Program
    {
        private static readonly string Title = "KCNVrmModTool-CH341 V1.0.0 - VRM修改程序 (MCP2221a / CH341A)";

        private static bool _useCh341;
        private static bool _verbose;
        private static uint _ch341Speed = 1;     // 100kHz
        private static byte _ackMask = 0x80;
        private static bool _noPause;

        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.InputEncoding = Encoding.UTF8;
            Console.Title = Title;
            Console.WriteLine(Title);
            Console.WriteLine("https://github.com/error7904/KCNVrmModTool");
            Console.WriteLine("Modified version (C) 2026 error7904. Based on:");
            Console.WriteLine("https://github.com/JDDKCN/KCNVrmModTool");
            Console.WriteLine("Copyright 2023-2025 剧毒的KCN, All Rights Reserved.");
            Console.WriteLine("本程序以 GNU AGPL-3.0 协议发布，不提供任何担保 (WITHOUT ANY WARRANTY)，详见 LICENSE。\n");

            if (!ParseGlobalOptions(ref args))
            {
                Exit();
                return;
            }

            II2cAdapter? device = _useCh341 ? OpenCh341() : OpenMcp2221();
            if (device == null)
            {
                Exit();
                return;
            }

            try
            {
                if (args.Length >= 1 && args[0].Equals("-detect", StringComparison.OrdinalIgnoreCase))
                {
                    RunDetect(device, args);
                }
                else
                {
                    var commandOptions = CommandLineParser.Parse(args);
                    if (commandOptions == null)
                        PrintUsage();
                    else
                        ProcessCommand(commandOptions, device);
                }
            }
            finally
            {
                (device as CH341Device)?.Close();
            }

            Exit();
        }

        private static void Exit()
        {
            if (_noPause) return;
            Console.WriteLine("\n请按任意键退出程序。\n");
            Console.ReadKey();
        }

        private static bool ParseGlobalOptions(ref string[] args)
        {
            var rest = new List<string>();
            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i].ToLowerInvariant();
                switch (a)
                {
                    case "-ch341":
                        _useCh341 = true;
                        break;
                    case "-mcp2221":
                        _useCh341 = false;
                        break;
                    case "-v":
                        _verbose = true;
                        break;
                    case "-nopause":
                        _noPause = true;
                        break;
                    case "-speed":
                        if (i + 1 >= args.Length) { Console.WriteLine("-speed 缺少参数 (20/100/400/750)。"); return false; }
                        switch (args[++i])
                        {
                            case "20": _ch341Speed = 0; break;
                            case "100": _ch341Speed = 1; break;
                            case "400": _ch341Speed = 2; break;
                            case "750": _ch341Speed = 3; break;
                            default: Console.WriteLine("-speed 只支持 20/100/400/750。"); return false;
                        }
                        break;
                    case "-ackmask":
                        if (i + 1 >= args.Length ||
                            !byte.TryParse(args[++i], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out _ackMask) ||
                            _ackMask == 0)
                        {
                            Console.WriteLine("-ackmask 需要非零十六进制参数，例如 01 或 80。");
                            return false;
                        }
                        break;
                    default:
                        rest.Add(args[i]);
                        break;
                }
            }
            args = rest.ToArray();
            return true;
        }

        private static II2cAdapter? OpenCh341()
        {
            var dev = new CH341Device(0)
            {
                SpeedMode = _ch341Speed,
                NakMask = _ackMask,
                Verbose = _verbose
            };

            if (!dev.Open(out string err))
            {
                Console.WriteLine(err);
                Console.WriteLine("CH341PAR 驱动下载: https://www.wch.cn/downloads/CH341PAR_ZIP.html");
                return null;
            }

            string[] speedName = { "20kHz", "100kHz", "400kHz", "750kHz" };
            Console.WriteLine($"CH341A 设备已连接。I2C 速度 {speedName[_ch341Speed]}，NAK 掩码 0x{_ackMask:X2}。\n");
            return dev;
        }

        private static II2cAdapter? OpenMcp2221()
        {
            var mcp2221Device = new MCP2221Device();
            if (!mcp2221Device.Initialize())
            {
                Console.WriteLine("初始化程序时出错。");
                return null;
            }

            if (!mcp2221Device.IsConnected)
            {
                Console.WriteLine("MCP2221a设备未连接。\n" +
                    "若您还没有安装MCP2221a设备驱动，访问此链接以下载: \n" +
                    "https://ww1.microchip.com/downloads/aemDocuments/documents/OTH/ProductDocuments/SoftwareLibraries/Firmware/MCP2221_Windows_Driver_2021-02-22.zip\n" +
                    "使用 CH341A 请在命令中加入 -ch341 参数。");
                return null;
            }

            Console.WriteLine("MCP2221a设备已连接。\n");
            mcp2221Device.SelectDevice(0);
            return mcp2221Device;
        }

        private static void PrintUsage()
        {
            Console.WriteLine("程序用法:");
            Console.WriteLine("  KCNVrmModTool [全局选项] <命令> [参数]\n");
            Console.WriteLine("命令:");
            Console.WriteLine("  -detect [start_addr] [end_addr] - 仅列出有应答的 I2C 地址 (只读，用于验证接线/ACK)");
            Console.WriteLine("  -scan [start_addr] [end_addr]   - 扫描 VRM 设备");
            Console.WriteLine("  -MP2955A [addr1] [addr2]        - 修改 MP2955A 设备");
            Console.WriteLine("  -PXE1610C [addr1] [addr2]       - 修改 PXE1610C 设备");
            Console.WriteLine("  -TPS53679 [addr1] [addr2]       - 修改 TPS53679 设备");
            Console.WriteLine("  -TPS53678 [addr1] [addr2]       - 修改 TPS53678 设备\n");
            Console.WriteLine("全局选项:");
            Console.WriteLine("  -ch341            使用 CH341A (默认使用 MCP2221a)");
            Console.WriteLine("  -speed N          CH341A I2C 速度: 20/100/400/750 (kHz)，默认 100");
            Console.WriteLine("  -ackmask XX       CH341A 应答字节中 NAK 位掩码 (十六进制)，默认 80");
            Console.WriteLine("  -v                打印 CH341A 原始收发字节");
            Console.WriteLine("  -nopause          结束时不等待按键\n");
            Console.WriteLine("示例:");
            Console.WriteLine("  KCNVrmModTool -ch341 -detect 08 77");
            Console.WriteLine("  KCNVrmModTool -ch341 -scan 20 7f");
            Console.WriteLine("  KCNVrmModTool -ch341 -PXE1610C 40 42");
        }

        private static void RunDetect(II2cAdapter device, string[] args)
        {
            byte start = 0x08, end = 0x77;
            if (args.Length > 1 && !byte.TryParse(args[1], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out start)) start = 0x08;
            if (args.Length > 2 && !byte.TryParse(args[2], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out end)) end = 0x77;
            if (end > 0x7F) end = 0x7F;

            Console.WriteLine($"检测 I2C 地址 {start:X2} - {end:X2} (读取寄存器 00，不写入任何数据):");
            int found = 0, total = 0;
            var buf = new byte[4];
            for (int a = start; a <= end; a++)
            {
                total++;
                if (device.ReadBlock((byte)(a << 1), buf, 1, 100000, 0, 0) == 0)
                {
                    Console.WriteLine($"  addr {a:X2} 有应答 (reg00={buf[0]:X2})");
                    found++;
                }
            }
            Console.WriteLine($"共 {found} 个地址有应答。");
            if (total > 8 && found == total)
                Console.WriteLine("警告: 所有地址都有应答，ACK 判断可能不正确，请检查上拉/接线或尝试其他 -ackmask。");
            else if (found == 0)
                Console.WriteLine("提示: 没有任何应答。请检查接线 (SDA/SCL/GND)、电平、BMC 是否已启动。");
        }

        private static void ProcessCommand(CommandOptions options, II2cAdapter device)
        {
            if (options.Command == Command.Scan && options.Address1 > 0 && options.Address2 > 0)
            {
                var scanner = new VrmScannerService(device);
                scanner.ScanRange(options.Address1, options.Address2);
                return;
            }

            IVrmController controller;

            switch (options.Command)
            {
                case Command.MP2955A:
                    controller = new MP2955AController(device);
                    break;
                case Command.PXE1610C:
                    controller = new PXE1610CController(device);
                    break;
                case Command.TPS53679:
                    controller = new TPS53679Controller(device);
                    break;
                case Command.TPS53678:
                    controller = new TPS53678Controller(device);
                    break;
                default:
                    Console.WriteLine("无效命令");
                    return;
            }

            if (options.Address1 > 0)
            {
                controller.SetIccMaxToMaximum(options.Address1);
            }

            if (options.Address2 > 0)
            {
                controller.SetIccMaxToMaximum(options.Address2);
            }
        }
    }
}
