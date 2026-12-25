// LGA3647-VrmModTool - https://github.com/error7904/LGA3647-VrmModTool
// Original work Copyright (C) 2023-2025 剧毒的KCN (JDDKCN) - https://github.com/JDDKCN/KCNVrmModTool
// Modified by error7904 on 2026-12-19, 2026-12-25: use II2cAdapter, hex register constants, updated namespace.
//
// This program is free software: you can redistribute it and/or modify it under the terms of
// the GNU Affero General Public License as published by the Free Software Foundation, version 3.
// This program is distributed WITHOUT ANY WARRANTY. See the LICENSE file for details.

using LGA3647VrmModTool.Hardware;

namespace LGA3647VrmModTool.VRM
{
    public sealed class MP2955AController : AbstractVrmController
    {
        private const byte RegDeviceId = 0xBF;
        private const byte RegIccMax = 0xEF;
        private const byte CmdStore = 0x15;

        public override string ModelName => "MP2955A";

        public MP2955AController(II2cAdapter device) : base(device)
        {
        }

        public override bool DetectDevice(byte address)
        {
            byte i2cAddress = GetI2CAddress(address);
            byte[] idData = new byte[4];

            int result = I2CHelper.ReadBlock(i2cAddress, idData, 2, DefaultSpeed, 0x00, RegDeviceId);
            return result == 0 && idData[0] == 0x55 && idData[1] == 0x25;
        }

        public override int SetIccMaxToMaximum(byte address)
        {
            byte i2cAddress = GetI2CAddress(address);
            int currentIccMax = 0;
            byte[] data = new byte[8];
            byte[] idData = new byte[4];

            Console.WriteLine($"[0x{address:X2}] 校验 MP2955A...");

            int result = I2CHelper.ReadBlock(i2cAddress, idData, 2, DefaultSpeed, 0x00, RegDeviceId);
            if (result == 0)
                LogReadSuccess("Page00", "cmdBF", idData, 2);
            else
                LogReadError("Page00", "cmdBF", 2);

            if (result != 0 || idData[0] != 0x55 || idData[1] != 0x25)
            {
                Console.WriteLine($"[0x{address:X2}] 未检测到 MP2955A，已跳过。\n");
                return -1;
            }

            Console.WriteLine($"[0x{address:X2}] 已确认 MP2955A，开始修改...");

            // 读取当前 ICC_MAX
            Array.Clear(data, 0, data.Length);
            result = I2CHelper.ReadBlock(i2cAddress, data, 1, DefaultSpeed, 0x00, RegIccMax);
            currentIccMax = data[0];
            if (result == 0)
                LogReadSuccess("Page00", "cmdEF", data, 1);
            else
                LogReadError("Page00", "cmdEF", 1);

            if (result == 0 && currentIccMax == 0xFF)
            {
                Console.WriteLine($"[0x{address:X2}] ICC_MAX 已经是 255A (0xFF)，无需修改。\n");
                return 0;
            }

            // 写入 ICC_MAX = 0xFF
            if (result == 0)
            {
                data[0] = RegIccMax;
                data[1] = 0xFF;
                result = I2CHelper.WriteBlock(i2cAddress, data, 2, DefaultSpeed, 0x00);

                if (result == 0)
                    LogWriteSuccess("Page00", "cmdEF", "FF");
                else
                    LogWriteError("Page00", "cmdEF", "FF");
            }

            // 回读校验
            if (result == 0)
            {
                Array.Clear(data, 0, data.Length);
                result = I2CHelper.ReadBlock(i2cAddress, data, 1, DefaultSpeed, 0x00, RegIccMax);

                if (result == 0)
                    LogReadSuccess("Page00", "cmdEF", data, 1);
                else
                    LogReadError("Page00", "cmdEF", 1);
            }

            // 保存到非易失性存储
            if (result == 0)
            {
                data[0] = CmdStore;
                result = I2CHelper.WriteBlock(i2cAddress, data, 1, DefaultSpeed, 0x00);

                if (result == 0)
                    LogWriteSuccess("Page00", "cmd15", "");
                else
                    LogWriteError("Page00", "cmd15", "");

                ExecuteStoreCommand();
            }

            if (result != 0)
            {
                Console.WriteLine($"[0x{address:X2}] MP2955A 修改失败。\n");
                return -1;
            }

            Console.WriteLine($"[0x{address:X2}] MP2955A 修改成功。\n");
            return 0;
        }
    }
}
