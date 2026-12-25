// LGA3647-VrmModTool - https://github.com/error7904/LGA3647-VrmModTool
// Copyright (C) 2026 error7904
// Derivative work based on KCNVrmModTool by 剧毒的KCN (JDDKCN) - https://github.com/JDDKCN/KCNVrmModTool
//
// This program is free software: you can redistribute it and/or modify it under the terms of
// the GNU Affero General Public License as published by the Free Software Foundation, version 3.
// This program is distributed WITHOUT ANY WARRANTY. See the LICENSE file for details.

namespace LGA3647VrmModTool.Hardware
{
    /// <summary>
    /// USB-I²C 桥接器抽象接口。
    /// 地址统一为 8-bit 格式 (7-bit 地址 &lt;&lt; 1)；返回 0 表示成功，非 0 表示失败。
    /// </summary>
    public interface II2cAdapter : IDisposable
    {
        string Name { get; }

        /// <summary>写入 data[0..length)，data[0] 通常为 PMBus 命令码。</summary>
        int WriteBlock(byte address, byte[] data, uint length, uint speed, byte usesPec);

        /// <summary>写入寄存器号 regIndex，重复起始后读取 length 字节到 data。</summary>
        int ReadBlock(byte address, byte[] data, uint length, uint speed, byte usesPec, byte regIndex);
    }
}
