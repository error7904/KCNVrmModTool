// KCNVrmModTool-CH341 - https://github.com/error7904/KCNVrmModTool
// Original work Copyright (C) 2023-2025 剧毒的KCN (JDDKCN) - https://github.com/JDDKCN/KCNVrmModTool
// Modified by error7904 on 2026-12-19: implement II2cAdapter.
//
// This program is free software: you can redistribute it and/or modify it under the terms of
// the GNU Affero General Public License as published by the Free Software Foundation, version 3.
// This program is distributed WITHOUT ANY WARRANTY. See the LICENSE file for details.
namespace KCNVrmModTool.Hardware
{
    public class MCP2221Device : II2cAdapter
    {
        public bool IsConnected { get; private set; }

        public string Name => "MCP2221a";

        public bool Initialize()
        {
            try
            {
                // 加载DLL并获取函数指针
                if (!NativeDllLoader.LoadDllFromResources())
                {
                    Console.WriteLine("无法加载驱动Dll。");
                    return false;
                }

                // 使用加载的函数
                NativeDllLoader.DllInit();
                IsConnected = NativeDllLoader.GetConnectionStatus();
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"初始化出错：{ex.Message}\n");
                return false;
            }
        }

        public void SelectDevice(int deviceIndex)
        {
            NativeDllLoader.SelectDev(deviceIndex);
        }

        public int WriteBlock(byte address, byte[] data, uint length, uint speed, byte usesPec)
        {
            return NativeDllLoader.SmbWriteBlock(address, data, length, speed, usesPec);
        }

        public int ReadBlock(byte address, byte[] data, uint length, uint speed, byte usesPec, byte regIndex)
        {
            return NativeDllLoader.SmbReadBlock(address, data, length, speed, usesPec, regIndex);
        }
    }
}