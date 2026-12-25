// LGA3647-VrmModTool - https://github.com/error7904/LGA3647-VrmModTool
// Original work Copyright (C) 2023-2025 剧毒的KCN (JDDKCN) - https://github.com/JDDKCN/KCNVrmModTool
// Modified by error7904 on 2026-12-25: fixed LoadLibrary SetLastError, nullable annotations, updated namespace.
//
// This program is free software: you can redistribute it and/or modify it under the terms of
// the GNU Affero General Public License as published by the Free Software Foundation, version 3.
// This program is distributed WITHOUT ANY WARRANTY. See the LICENSE file for details.

using System.Runtime.InteropServices;

namespace LGA3647VrmModTool.Hardware
{
    public static class NativeDllLoader
    {
        private static IntPtr _dllHandle = IntPtr.Zero;
        private static string _tempFileName = string.Empty;
        private static bool _exitHookRegistered;

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern IntPtr LoadLibrary(string dllToLoad);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Ansi)]
        private static extern IntPtr GetProcAddress(IntPtr hModule, string procedureName);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool FreeLibrary(IntPtr hModule);

        [UnmanagedFunctionPointer(CallingConvention.StdCall, CharSet = CharSet.Unicode)]
        public delegate void DllInitDelegate();

        [UnmanagedFunctionPointer(CallingConvention.StdCall, CharSet = CharSet.Unicode)]
        public delegate bool GetConnectionStatusDelegate();

        [UnmanagedFunctionPointer(CallingConvention.StdCall, CharSet = CharSet.Unicode)]
        public delegate int SelectDevDelegate(int whichDevice);

        [UnmanagedFunctionPointer(CallingConvention.StdCall, CharSet = CharSet.Unicode)]
        public delegate int SmbWriteBlockDelegate(
            byte smbAddress,
            byte[] smbDataToSend,
            uint numberOfBytesToWrite,
            uint smbSpeed,
            byte usesPEC);

        [UnmanagedFunctionPointer(CallingConvention.StdCall, CharSet = CharSet.Unicode)]
        public delegate int SmbReadBlockDelegate(
            byte smbAddress,
            byte[] smbDataToRead,
            uint numberOfBytesToRead,
            uint smbSpeed,
            byte usesPEC,
            byte readRegIndex);

        public static DllInitDelegate? DllInit { get; private set; }
        public static GetConnectionStatusDelegate? GetConnectionStatus { get; private set; }
        public static SelectDevDelegate? SelectDev { get; private set; }
        public static SmbWriteBlockDelegate? SmbWriteBlock { get; private set; }
        public static SmbReadBlockDelegate? SmbReadBlock { get; private set; }

        public static bool LoadDllFromResources(out string error)
        {
            error = string.Empty;
            if (_dllHandle != IntPtr.Zero)
                return true;

            try
            {
                byte[] dllData = Properties.Resources.MCP2221DLL_UM_x86;
                _tempFileName = Path.Combine(Path.GetTempPath(), $"lga3647-vrmmodtool-mcp2221-{Guid.NewGuid():N}.dll");
                File.WriteAllBytes(_tempFileName, dllData);

                _dllHandle = LoadLibrary(_tempFileName);
                if (_dllHandle == IntPtr.Zero)
                {
                    int win32Err = Marshal.GetLastWin32Error();
                    throw new InvalidOperationException($"无法加载 MCP2221 DLL（Win32 错误码: {win32Err}）。");
                }

                IntPtr pDllInit = GetProcAddress(_dllHandle, "DllInit");
                IntPtr pGetConnectionStatus = GetProcAddress(_dllHandle, "GetConnectionStatus");
                IntPtr pSelectDev = GetProcAddress(_dllHandle, "SelectDev");
                IntPtr pSmbWriteBlock = GetProcAddress(_dllHandle, "SmbWriteBlock");
                IntPtr pSmbReadBlock = GetProcAddress(_dllHandle, "SmbReadBlock");

                if (pDllInit == IntPtr.Zero || pGetConnectionStatus == IntPtr.Zero ||
                    pSelectDev == IntPtr.Zero || pSmbWriteBlock == IntPtr.Zero || pSmbReadBlock == IntPtr.Zero)
                {
                    throw new InvalidOperationException("无法获取 MCP2221 DLL 中的导出函数指针。");
                }

                DllInit = Marshal.GetDelegateForFunctionPointer<DllInitDelegate>(pDllInit);
                GetConnectionStatus = Marshal.GetDelegateForFunctionPointer<GetConnectionStatusDelegate>(pGetConnectionStatus);
                SelectDev = Marshal.GetDelegateForFunctionPointer<SelectDevDelegate>(pSelectDev);
                SmbWriteBlock = Marshal.GetDelegateForFunctionPointer<SmbWriteBlockDelegate>(pSmbWriteBlock);
                SmbReadBlock = Marshal.GetDelegateForFunctionPointer<SmbReadBlockDelegate>(pSmbReadBlock);

                if (!_exitHookRegistered)
                {
                    AppDomain.CurrentDomain.ProcessExit += (_, _) => CleanupDll();
                    _exitHookRegistered = true;
                }

                return true;
            }
            catch (Exception ex)
            {
                error = $"加载 MCP2221 DLL 资源失败: {ex.Message}";
                CleanupDll();
                return false;
            }
        }

        private static void CleanupDll()
        {
            try
            {
                if (_dllHandle != IntPtr.Zero)
                {
                    FreeLibrary(_dllHandle);
                    _dllHandle = IntPtr.Zero;
                }

                if (!string.IsNullOrEmpty(_tempFileName) && File.Exists(_tempFileName))
                {
                    try
                    {
                        File.Delete(_tempFileName);
                        _tempFileName = string.Empty;
                    }
                    catch
                    {
                        // 忽略退出时的临时文件删除异常
                    }
                }
            }
            catch
            {
                // 忽略退出清理异常
            }
        }
    }
}
