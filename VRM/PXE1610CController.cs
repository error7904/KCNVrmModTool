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
    public sealed class PXE1610CController : AbstractVrmController
    {
        public override string ModelName => "PXE1610C";

        public PXE1610CController(II2cAdapter device) : base(device)
        {
        }

        public override bool DetectDevice(byte address)
        {
            byte i2cAddress = GetI2CAddress(address);
            byte[] cmdFDData = new byte[4];
            byte[] cmd1AData = new byte[4];
            byte[] cmd32Data = new byte[4];

            int result = I2CHelper.ReadBlock(i2cAddress, cmdFDData, 1, DefaultSpeed, 0x00, 0xFD);
            if (result != 0 || cmdFDData[0] != 0xB3)
                return false;

            result = I2CHelper.ReadBlock(i2cAddress, cmd1AData, 1, DefaultSpeed, 0x4F, 0x1A);
            if (result != 0 || cmd1AData[0] != 0x00)
                return false;

            result = I2CHelper.ReadBlock(i2cAddress, cmd32Data, 2, DefaultSpeed, 0x4F, 0x32);
            return result == 0 && cmd32Data[0] == 0x15 && cmd32Data[1] == 0x04;
        }

        public override int SetIccMaxToMaximum(byte address)
        {
            byte i2cAddress = GetI2CAddress(address);
            int currentIccMax = 0;
            byte[] data = new byte[8];
            byte[] cmdFDData = new byte[4];
            byte[] cmd1AData = new byte[4];
            byte[] cmd32Data = new byte[4];

            Console.WriteLine($"[0x{address:X2}] 校验 PXE1610C...");

            int result = I2CHelper.ReadBlock(i2cAddress, cmdFDData, 1, DefaultSpeed, 0x00, 0xFD);
            if (result == 0)
                LogReadSuccess("Page00", "cmdFD", cmdFDData, 1);
            else
                LogReadError("Page00", "cmdFD", 1);

            if (result == 0 && cmdFDData[0] == 0xB3)
            {
                result = I2CHelper.ReadBlock(i2cAddress, cmd1AData, 1, DefaultSpeed, 0x4F, 0x1A);
                if (result == 0)
                    LogReadSuccess("Page4F", "cmd1A", cmd1AData, 1);
                else
                    LogReadError("Page4F", "cmd1A", 1);
            }

            if (result == 0 && cmdFDData[0] == 0xB3 && cmd1AData[0] == 0x00)
            {
                result = I2CHelper.ReadBlock(i2cAddress, cmd32Data, 2, DefaultSpeed, 0x4F, 0x32);
                if (result == 0)
                    LogReadSuccess("Page4F", "cmd32", cmd32Data, 2);
                else
                    LogReadError("Page4F", "cmd32", 2);
            }

            if (result != 0 || cmdFDData[0] != 0xB3 || cmd1AData[0] != 0x00 || cmd32Data[0] != 0x15 || cmd32Data[1] != 0x04)
            {
                Console.WriteLine($"[0x{address:X2}] 未检测到 PXE1610C，已跳过。\n");
                return -1;
            }

            Console.WriteLine($"[0x{address:X2}] 已确认 PXE1610C，开始修改...");

            // 进入编程模式
            data[0] = 0x27;
            data[1] = 0x7C;
            data[2] = 0xB3;
            result = I2CHelper.WriteBlock(i2cAddress, data, 3, DefaultSpeed, 0x3F);
            if (result == 0)
                LogWriteSuccess("Page3F", "cmd27", "7C B3");
            else
                LogWriteError("Page3F", "cmd27", "7C B3");

            // 读取当前 ICC_MAX
            if (result == 0)
            {
                Array.Clear(data, 0, data.Length);
                result = I2CHelper.ReadBlock(i2cAddress, data, 2, DefaultSpeed, 0x20, 0x73);
                currentIccMax = data[0];

                if (result == 0)
                    LogReadSuccess("Page20", "cmd73", data, 2);
                else
                    LogReadError("Page20", "cmd73", 2);
            }

            if (result == 0 && currentIccMax == 0xFF)
            {
                Console.WriteLine($"[0x{address:X2}] ICC_MAX 已经是 255A (0xFF)，无需修改。\n");
                return 0;
            }

            // 写入 ICC_MAX = 0xFF
            if (result == 0)
            {
                data[0] = 0x73;
                data[1] = 0xFF;
                data[2] = 0x00;
                result = I2CHelper.WriteBlock(i2cAddress, data, 3, DefaultSpeed, 0x20);

                if (result == 0)
                    LogWriteSuccess("Page20", "cmd73", "FF 00");
                else
                    LogWriteError("Page20", "cmd73", "FF 00");
            }

            // 回读校验
            if (result == 0)
            {
                Array.Clear(data, 0, data.Length);
                result = I2CHelper.ReadBlock(i2cAddress, data, 2, DefaultSpeed, 0x20, 0x73);

                if (result == 0)
                    LogReadSuccess("Page20", "cmd73", data, 2);
                else
                    LogReadError("Page20", "cmd73", 2);
            }

            // 写入校验数据
            if (result == 0)
            {
                data[0] = 0x29;
                data[1] = 0xD7;
                data[2] = 0xEF;
                result = I2CHelper.WriteBlock(i2cAddress, data, 3, DefaultSpeed, 0x3F);

                if (result == 0)
                    LogWriteSuccess("Page3F", "cmd29", "D7 EF");
                else
                    LogWriteError("Page3F", "cmd29", "D7 EF");
            }

            // 保存到 OTP
            if (result == 0)
            {
                data[0] = 0x34;
                result = I2CHelper.WriteBlock(i2cAddress, data, 1, DefaultSpeed, 0x3F);

                if (result == 0)
                    LogWriteSuccess("Page3F", "cmd34", "");
                else
                    LogWriteError("Page3F", "cmd34", "");

                ExecuteStoreCommand();
            }

            // 退出编程模式
            if (result == 0)
            {
                data[0] = 0x29;
                data[1] = 0x00;
                data[2] = 0x00;
                result = I2CHelper.WriteBlock(i2cAddress, data, 3, DefaultSpeed, 0x3F);

                if (result == 0)
                    LogWriteSuccess("Page3F", "cmd29", "00 00");
                else
                    LogWriteError("Page3F", "cmd29", "00 00");
            }

            if (result != 0)
            {
                Console.WriteLine($"[0x{address:X2}] PXE1610C 修改失败。\n");
                return -1;
            }

            Console.WriteLine($"[0x{address:X2}] PXE1610C 修改成功。\n");
            return 0;
        }
    }
}
