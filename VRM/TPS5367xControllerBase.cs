// LGA3647-VrmModTool - https://github.com/error7904/LGA3647-VrmModTool
// Original work Copyright (C) 2023-2025 剧毒的KCN (JDDKCN) - https://github.com/JDDKCN/KCNVrmModTool
// Modified by error7904 on 2026-12-25: extracted shared TPS53678/TPS53679 logic into base class.
//
// This program is free software: you can redistribute it and/or modify it under the terms of
// the GNU Affero General Public License as published by the Free Software Foundation, version 3.
// This program is distributed WITHOUT ANY WARRANTY. See the LICENSE file for details.

using LGA3647VrmModTool.Hardware;

namespace LGA3647VrmModTool.VRM
{
    public abstract class TPS5367xControllerBase : AbstractVrmController
    {
        private const byte RegDeviceId = 0xAD;
        private const byte RegIccMax = 0xDA;
        private const byte CmdStore = 0x11;

        protected abstract byte ExpectedIdByte0 { get; }
        protected abstract byte ExpectedIdByte1 { get; }

        protected TPS5367xControllerBase(II2cAdapter device) : base(device)
        {
        }

        public override bool DetectDevice(byte address)
        {
            byte i2cAddress = GetI2CAddress(address);
            byte[] idData = new byte[4];

            int result = I2CHelper.ReadBlock(i2cAddress, idData, 2, DefaultSpeed, 0x00, RegDeviceId);
            return result == 0 && idData[0] == ExpectedIdByte0 && idData[1] == ExpectedIdByte1;
        }

        public override int SetIccMaxToMaximum(byte address)
        {
            byte i2cAddress = GetI2CAddress(address);
            int currentIccMax = 0;
            byte[] data = new byte[8];
            byte[] idData = new byte[4];

            Console.WriteLine($"[0x{address:X2}] 校验 {ModelName}...");

            int result = I2CHelper.ReadBlock(i2cAddress, idData, 2, DefaultSpeed, 0x00, RegDeviceId);
            if (result == 0)
                LogReadSuccess("Page00", "cmdAD", idData, 2);
            else
                LogReadError("Page00", "cmdAD", 2);

            if (result != 0 || idData[0] != ExpectedIdByte0 || idData[1] != ExpectedIdByte1)
            {
                Console.WriteLine($"[0x{address:X2}] 未检测到 {ModelName}，已跳过。\n");
                return -1;
            }

            Console.WriteLine($"[0x{address:X2}] 已确认 {ModelName}，开始修改...");

            // 读取当前 ICC_MAX
            Array.Clear(data, 0, data.Length);
            result = I2CHelper.ReadBlock(i2cAddress, data, 2, DefaultSpeed, 0x00, RegIccMax);
            currentIccMax = data[0];
            if (result == 0)
                LogReadSuccess("Page00", "cmdDA", data, 2);
            else
                LogReadError("Page00", "cmdDA", 2);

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
                data[2] = 0x00;
                result = I2CHelper.WriteBlock(i2cAddress, data, 3, DefaultSpeed, 0x00);

                if (result == 0)
                    LogWriteSuccess("Page00", "cmdDA", "FF 00");
                else
                    LogWriteError("Page00", "cmdDA", "FF 00");
            }

            // 回读校验
            if (result == 0)
            {
                Array.Clear(data, 0, data.Length);
                result = I2CHelper.ReadBlock(i2cAddress, data, 2, DefaultSpeed, 0x00, RegIccMax);

                if (result == 0)
                    LogReadSuccess("Page00", "cmdDA", data, 2);
                else
                    LogReadError("Page00", "cmdDA", 2);
            }

            // 保存到 NVM
            if (result == 0)
            {
                data[0] = CmdStore;
                result = I2CHelper.WriteBlock(i2cAddress, data, 1, DefaultSpeed, 0x00);

                if (result == 0)
                    LogWriteSuccess("Page00", "cmd11", "");
                else
                    LogWriteError("Page00", "cmd11", "");

                ExecuteStoreCommand();
            }

            if (result != 0)
            {
                Console.WriteLine($"[0x{address:X2}] {ModelName} 修改失败。\n");
                return -1;
            }

            Console.WriteLine($"[0x{address:X2}] {ModelName} 修改成功。\n");
            return 0;
        }
    }
}
