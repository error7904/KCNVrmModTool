// KCNVrmModTool-CH341 - https://github.com/error7904/KCNVrmModTool
// Original work Copyright (C) 2023-2025 剧毒的KCN (JDDKCN) - https://github.com/JDDKCN/KCNVrmModTool
// Modified by error7904 on 2026-12-19: use II2cAdapter instead of MCP2221Device.
//
// This program is free software: you can redistribute it and/or modify it under the terms of
// the GNU Affero General Public License as published by the Free Software Foundation, version 3.
// This program is distributed WITHOUT ANY WARRANTY. See the LICENSE file for details.
using KCNVrmModTool.Hardware;

namespace KCNVrmModTool.VRM
{
    public abstract class AbstractVrmController : IVrmController
    {
        protected readonly II2cAdapter Device;
        protected readonly I2CommunicationHelper I2CHelper;
        protected const uint DefaultSpeed = 400000;

        protected AbstractVrmController(II2cAdapter device)
        {
            Device = device;
            I2CHelper = new I2CommunicationHelper(device);
        }

        public abstract bool DetectDevice(byte address);
        public abstract int SetIccMaxToMaximum(byte address);

        protected byte GetI2CAddress(byte address)
        {
            return Convert.ToByte(address << 1);
        }

        protected void LogReadSuccess(string page, string cmd, byte[] data, int length)
        {
            string dataString = "";
            for (int i = 0; i < length; i++)
            {
                dataString += data[i].ToString("X2");
            }
            Console.WriteLine($"ReadBlock({page},{cmd},{length})={dataString}\n");
        }

        protected void LogReadError(string page, string cmd, int length)
        {
            Console.WriteLine($"ReadBlock({page},{cmd},{length})=Error\n");
        }

        protected void LogWriteSuccess(string page, string cmd, string data)
        {
            Console.WriteLine($"WriteBlock({page},{cmd},{data})=OK");
        }

        protected void LogWriteError(string page, string cmd, string data)
        {
            Console.WriteLine($"WriteBlock({page},{cmd},{data})=Error");
        }

        protected void ExecuteStoreCommand(int delayMs = 1000)
        {
            Thread.Sleep(delayMs);
        }
    }
}
