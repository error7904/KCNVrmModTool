// LGA3647-VrmModTool - https://github.com/error7904/LGA3647-VrmModTool
// Original work Copyright (C) 2023-2025 剧毒的KCN (JDDKCN) - https://github.com/JDDKCN/KCNVrmModTool
// Modified by error7904 on 2026-12-19, 2026-12-25: use II2cAdapter/I2cHelper, added scan summary & suggested command.
//
// This program is free software: you can redistribute it and/or modify it under the terms of
// the GNU Affero General Public License as published by the Free Software Foundation, version 3.
// This program is distributed WITHOUT ANY WARRANTY. See the LICENSE file for details.

using LGA3647VrmModTool.Hardware;

namespace LGA3647VrmModTool.Services
{
    public sealed record DiscoveredVrm(byte Address, string Model, string? Details = null);

    public class VrmScannerService
    {
        private readonly II2cAdapter _device;
        private readonly I2cHelper _i2cHelper;
        private const uint DefaultSpeed = 400000;

        public VrmScannerService(II2cAdapter device)
        {
            _device = device;
            _i2cHelper = new I2cHelper(device);
        }

        public IReadOnlyList<DiscoveredVrm> ScanRange(byte startAddress, byte endAddress, bool verbose = false)
        {
            var found = new List<DiscoveredVrm>();

            Console.WriteLine($"正在扫描 I²C 地址 0x{startAddress:X2} - 0x{endAddress:X2}...\n");

            for (int addr = startAddress; addr <= endAddress; addr++)
            {
                if (verbose)
                    Console.WriteLine($"Scanning at addr: {addr:X2}");

                ScanAddress((byte)addr, found);
            }

            PrintSummary(found);
            return found;
        }

        private void ScanAddress(byte address, List<DiscoveredVrm> found)
        {
            byte i2cAddress = (byte)(address << 1);
            byte[] data = new byte[4];

            // 检查该地址是否有设备应答
            if (_device.ReadBlock(i2cAddress, data, 1, DefaultSpeed, 0, 0x00) != 0)
                return;

            // 1. 检查 TPS53679 / TPS53678
            Array.Clear(data, 0, data.Length);
            if (_i2cHelper.ReadBlockScan(i2cAddress, data, 2, DefaultSpeed, 0x00, 0xAD) == 0)
            {
                if (data[0] == 0x01 && data[1] == 0x79)
                {
                    Console.WriteLine($"  [0x{address:X2}] 发现 TPS53679 (ID=01 79)");
                    found.Add(new DiscoveredVrm(address, "TPS53679"));
                    return;
                }
                if (data[0] == 0x01 && data[1] == 0x78)
                {
                    Console.WriteLine($"  [0x{address:X2}] 发现 TPS53678 (ID=01 78)");
                    found.Add(new DiscoveredVrm(address, "TPS53678"));
                    return;
                }
            }

            // 2. 检查 MP2955A
            Array.Clear(data, 0, data.Length);
            if (_i2cHelper.ReadBlockScan(i2cAddress, data, 2, DefaultSpeed, 0x00, 0xBF) == 0 &&
                data[0] == 0x55 && data[1] == 0x25)
            {
                Console.WriteLine($"  [0x{address:X2}] 发现 MP2955A (ID=55 25)");
                found.Add(new DiscoveredVrm(address, "MP2955A"));
                return;
            }

            // 3. 检查 PXE1610C 系列 (Primarion / Infineon)
            Array.Clear(data, 0, data.Length);
            if (_i2cHelper.ReadBlockScan(i2cAddress, data, 1, DefaultSpeed, 0x00, 0xFD) == 0 && data[0] == 0xB3)
            {
                byte[] cmd1AData = new byte[4];
                if (_i2cHelper.ReadBlockScan(i2cAddress, cmd1AData, 1, DefaultSpeed, 0x4F, 0x1A) == 0 && cmd1AData[0] == 0x00)
                {
                    byte[] cmd32Data = new byte[4];
                    if (_i2cHelper.ReadBlockScan(i2cAddress, cmd32Data, 2, DefaultSpeed, 0x4F, 0x32) == 0 &&
                        cmd32Data[0] == 0x15 && cmd32Data[1] == 0x04)
                    {
                        byte[] remainingData = new byte[4];
                        int remOk = _i2cHelper.ReadBlockScan(i2cAddress, remainingData, 2, DefaultSpeed, 0x50, 0x82);
                        byte remaining = (byte)((remainingData[1] << 2) | (remainingData[0] >> 6));

                        byte[] iccMaxData = new byte[4];
                        int iccOk = _i2cHelper.ReadBlockScan(i2cAddress, iccMaxData, 2, DefaultSpeed, 0x20, 0x73);
                        int iccMax = iccMaxData[0];

                        string remStr = remOk == 0 ? $"0x{remaining:X2} ({remaining})" : "读取失败";
                        string iccStr = iccOk == 0 ? $"0x{iccMax:X2} ({iccMax}A)" : "读取失败";
                        string details = $"ICC_MAX={iccStr}, 剩余可写次数={remStr}";

                        Console.WriteLine($"  [0x{address:X2}] 发现 PXE1610C ({details})");
                        found.Add(new DiscoveredVrm(address, "PXE1610C", details));
                        return;
                    }

                    Console.WriteLine($"  [0x{address:X2}] 发现 Primarion 系列控制器（非 PXE1610C，跳过）");
                }
            }
        }

        private static void PrintSummary(List<DiscoveredVrm> found)
        {
            Console.WriteLine();
            if (found.Count == 0)
            {
                Console.WriteLine("扫描完成：未识别到受支持的 VRM 控制器。");
                Console.WriteLine("提示：可先运行 LGA3647-VrmModTool -detect 确认总线上是否有应答地址，并检查接线与 BMC 状态。");
                return;
            }

            Console.WriteLine($"扫描完成：共识别到 {found.Count} 个受支持的 VRM 控制器。");
            Console.WriteLine("\n参考刷写命令（执行前请务必核对主板型号，且仅限 LGA3647 平台）：");
            foreach (var group in found.GroupBy(v => v.Model))
            {
                string addrs = string.Join(' ', group.Select(v => v.Address.ToString("X2")));
                Console.WriteLine($"  LGA3647-VrmModTool -{group.Key} {addrs}");
            }
        }
    }
}
