// LGA3647-VrmModTool - https://github.com/error7904/LGA3647-VrmModTool
// Original work Copyright (C) 2023-2025 剧毒的KCN (JDDKCN) - https://github.com/JDDKCN/KCNVrmModTool
// Modified by error7904 on 2026-12-19, 2026-12-25: implement II2cAdapter & IDisposable, add error out parameter.
//
// This program is free software: you can redistribute it and/or modify it under the terms of
// the GNU Affero General Public License as published by the Free Software Foundation, version 3.
// This program is distributed WITHOUT ANY WARRANTY. See the LICENSE file for details.

namespace LGA3647VrmModTool.Hardware
{
    public sealed class MCP2221Device : II2cAdapter
    {
        public bool IsConnected { get; private set; }

        public string Name => "MCP2221a";

        public bool Initialize(out string error)
        {
            error = string.Empty;
            try
            {
                if (!NativeDllLoader.LoadDllFromResources(out string dllError))
                {
                    error = string.IsNullOrEmpty(dllError) ? "无法加载 MCP2221a 驱动 DLL。" : dllError;
                    return false;
                }

                NativeDllLoader.DllInit!();
                IsConnected = NativeDllLoader.GetConnectionStatus!();
                if (!IsConnected)
                {
                    error = "MCP2221a 设备未连接。";
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                error = $"MCP2221a 初始化出错: {ex.Message}";
                return false;
            }
        }

        public void SelectDevice(int deviceIndex)
        {
            NativeDllLoader.SelectDev!(deviceIndex);
        }

        public int WriteBlock(byte address, byte[] data, uint length, uint speed, byte usesPec)
        {
            return NativeDllLoader.SmbWriteBlock!(address, data, length, speed, usesPec);
        }

        public int ReadBlock(byte address, byte[] data, uint length, uint speed, byte usesPec, byte regIndex)
        {
            return NativeDllLoader.SmbReadBlock!(address, data, length, speed, usesPec, regIndex);
        }

        public void Dispose()
        {
            // MCP2221DLL-UM_x86 的释放由 NativeDllLoader.ProcessExit 统一处理
        }
    }
}
