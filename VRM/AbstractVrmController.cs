// LGA3647-VrmModTool - https://github.com/error7904/LGA3647-VrmModTool
// Original work Copyright (C) 2023-2025 剧毒的KCN (JDDKCN) - https://github.com/JDDKCN/KCNVrmModTool
// Modified by error7904 on 2026-12-19, 2026-12-25: use II2cAdapter/I2cHelper, added ModelName, updated namespace.
//
// This program is free software: you can redistribute it and/or modify it under the terms of
// the GNU Affero General Public License as published by the Free Software Foundation, version 3.
// This program is distributed WITHOUT ANY WARRANTY. See the LICENSE file for details.

using LGA3647VrmModTool.Hardware;

namespace LGA3647VrmModTool.VRM
{
    public abstract class AbstractVrmController : IVrmController
    {
        protected readonly II2cAdapter Device;
        protected readonly I2cHelper I2CHelper;
        protected const uint DefaultSpeed = 400000;

        protected AbstractVrmController(II2cAdapter device)
        {
            Device = device;
            I2CHelper = new I2cHelper(device);
        }

        public abstract string ModelName { get; }
        public abstract bool DetectDevice(byte address);
        public abstract int SetIccMaxToMaximum(byte address);

        protected static byte GetI2CAddress(byte address) => (byte)(address << 1);

        protected static void LogReadSuccess(string page, string cmd, byte[] data, int length)
        {
            string hex = string.Concat(data.Take(length).Select(b => b.ToString("X2")));
            Console.WriteLine($"  ReadBlock({page}, {cmd}, {length}) = {hex}");
        }

        protected static void LogReadError(string page, string cmd, int length)
        {
            Console.WriteLine($"  ReadBlock({page}, {cmd}, {length}) = Error");
        }

        protected static void LogWriteSuccess(string page, string cmd, string data)
        {
            Console.WriteLine($"  WriteBlock({page}, {cmd}, {data}) = OK");
        }

        protected static void LogWriteError(string page, string cmd, string data)
        {
            Console.WriteLine($"  WriteBlock({page}, {cmd}, {data}) = Error");
        }

        protected static void ExecuteStoreCommand(int delayMs = 1000)
        {
            Thread.Sleep(delayMs);
        }
    }
}
