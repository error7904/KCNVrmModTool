// LGA3647-VrmModTool - https://github.com/error7904/LGA3647-VrmModTool
// Copyright (C) 2026 error7904
// Derivative work based on KCNVrmModTool by 剧毒的KCN (JDDKCN) - https://github.com/JDDKCN/KCNVrmModTool
//
// This program is free software: you can redistribute it and/or modify it under the terms of
// the GNU Affero General Public License as published by the Free Software Foundation, version 3.
// This program is distributed WITHOUT ANY WARRANTY. See the LICENSE file for details.

using System.Runtime.InteropServices;

namespace LGA3647VrmModTool.Hardware
{
    /// <summary>
    /// CH341A (USB 1a86:5512, CH341PAR 驱动) I²C 实现。
    /// 所有事务均通过 I²C 原始命令流 (mCH341A_CMD_I2C_STREAM) 组包，
    /// 每个输出字节采用 "STM_OUT 长度 0" 发送以获取逐字节 ACK 状态。
    /// </summary>
    public sealed class CH341Device : II2cAdapter
    {
        private const string Dll = "CH341DLL.DLL"; // 32 位进程使用；随程序附带

        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        private static extern IntPtr CH341OpenDevice(uint iIndex);

        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        private static extern void CH341CloseDevice(uint iIndex);

        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        private static extern bool CH341SetStream(uint iIndex, uint iMode);

        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        private static extern bool CH341WriteRead(
            uint iIndex,
            uint iWriteLength,
            byte[] iWriteBuffer,
            uint iReadStep,
            uint iReadTimes,
            ref uint oReadLength,
            byte[] oReadBuffer);

        // CH341DLL.H 命令定义
        private const byte CMD_I2C_STREAM = 0xAA;
        private const byte I2C_STM_STA = 0x74;
        private const byte I2C_STM_STO = 0x75;
        private const byte I2C_STM_OUT = 0x80; // 长度 0 => 发送 1 字节并返回应答状态字节
        private const byte I2C_STM_IN = 0xC0;  // 低 6 位为长度(带 ACK)，长度 0 => 读 1 字节不应答(NAK)
        private const byte I2C_STM_END = 0x00;
        private const int PacketLength = 32;

        private readonly uint _index;
        private bool _opened;

        public string Name => $"CH341A (#{_index})";

        /// <summary>ACK 状态字节中表示 NAK 的位掩码，默认 0x80 (bit 7，已实测)。</summary>
        public byte NakMask { get; set; } = 0x80;

        /// <summary>打印原始收发字节，用于调试接线与 ACK 判断。</summary>
        public bool Verbose { get; set; }

        /// <summary>SCL 速度模式: 0=20kHz, 1=100kHz (默认), 2=400kHz, 3=750kHz。</summary>
        public uint SpeedMode { get; set; } = 1;

        public string SpeedLabel => (SpeedMode & 0x03) switch
        {
            0 => "20kHz",
            1 => "100kHz",
            2 => "400kHz",
            _ => "750kHz"
        };

        public CH341Device(uint index = 0)
        {
            _index = index;
        }

        public bool Open(out string error)
        {
            error = string.Empty;
            try
            {
                IntPtr h = CH341OpenDevice(_index);
                if (h == IntPtr.Zero || h == new IntPtr(-1))
                {
                    error = $"CH341A 设备 #{_index} 未找到（请确认已安装 CH341PAR 驱动且编程器处于 I2C/SPI 模式）。";
                    return false;
                }

                _opened = true;

                if (!CH341SetStream(_index, SpeedMode & 0x03))
                {
                    Close();
                    error = "CH341SetStream 设置 I²C 速度失败。";
                    return false;
                }

                return true;
            }
            catch (DllNotFoundException)
            {
                error = "找不到 CH341DLL.DLL，请将其与本程序放在同一目录。";
                return false;
            }
            catch (BadImageFormatException)
            {
                error = "CH341DLL.DLL 位数不匹配（本程序为 32 位，需要 32 位 CH341DLL.DLL）。";
                return false;
            }
        }

        public void Close()
        {
            if (_opened)
            {
                CH341CloseDevice(_index);
                _opened = false;
            }
        }

        public void Dispose() => Close();

        public int WriteBlock(byte address, byte[] data, uint length, uint speed, byte usesPec)
        {
            if (!_opened)
                return -9;

            // [AA][STA][OUT0 addrW][OUT0 d0]...[STO][END]
            var cmd = new List<byte>(6 + (int)length * 2)
            {
                CMD_I2C_STREAM,
                I2C_STM_STA,
                I2C_STM_OUT,
                (byte)(address & 0xFE)
            };

            for (int i = 0; i < length; i++)
            {
                cmd.Add(I2C_STM_OUT);
                cmd.Add(data[i]);
            }

            cmd.Add(I2C_STM_STO);
            cmd.Add(I2C_STM_END);

            int ackCount = 1 + (int)length;
            if (cmd.Count > PacketLength)
                return -10;

            if (!Transfer(cmd.ToArray(), ackCount, out byte[] rsp))
                return -2;

            return CheckAcks(rsp, ackCount);
        }

        public int ReadBlock(byte address, byte[] data, uint length, uint speed, byte usesPec, byte regIndex)
        {
            if (!_opened)
                return -9;
            if (length == 0 || length > 20)
                return -10;

            // [AA][STA][OUT0 addrW][OUT0 reg][STA][OUT0 addrR][IN n-1 (ACK)][IN0 (NAK)][STO][END]
            var cmd = new List<byte>(14)
            {
                CMD_I2C_STREAM,
                I2C_STM_STA, I2C_STM_OUT, (byte)(address & 0xFE),
                I2C_STM_OUT, regIndex,
                I2C_STM_STA, I2C_STM_OUT, (byte)(address | 0x01)
            };

            if (length > 1)
                cmd.Add((byte)(I2C_STM_IN | (length - 1)));
            cmd.Add(I2C_STM_IN);
            cmd.Add(I2C_STM_STO);
            cmd.Add(I2C_STM_END);

            const int ackCount = 3;
            if (!Transfer(cmd.ToArray(), ackCount + (int)length, out byte[] rsp))
                return -2;

            int ackResult = CheckAcks(rsp, ackCount);
            if (ackResult != 0)
                return ackResult;

            if (rsp.Length < ackCount + length)
                return -3;

            Array.Copy(rsp, ackCount, data, 0, length);
            return 0;
        }

        private bool Transfer(byte[] cmd, int expected, out byte[] rsp)
        {
            var buf = new byte[PacketLength];
            uint got = 0;
            bool ok = CH341WriteRead(_index, (uint)cmd.Length, cmd, (uint)expected, 1, ref got, buf);
            int actualLen = (int)Math.Min(got, (uint)buf.Length);
            rsp = new byte[actualLen];
            if (actualLen > 0)
                Array.Copy(buf, rsp, actualLen);

            if (Verbose)
            {
                Console.WriteLine($"  [CH341] TX {BitConverter.ToString(cmd)}");
                Console.WriteLine($"  [CH341] RX {(ok ? BitConverter.ToString(rsp) : "FAIL")} (expect {expected})");
            }

            return ok;
        }

        private int CheckAcks(byte[] rsp, int ackCount)
        {
            if (rsp.Length < ackCount)
                return -3;

            for (int i = 0; i < ackCount; i++)
            {
                if ((rsp[i] & NakMask) != 0)
                    return i == 0 ? -1 : -4; // -1: 地址无应答, -4: 数据无应答
            }

            return 0;
        }
    }
}
