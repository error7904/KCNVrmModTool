// KCNVrmModTool-CH341 - https://github.com/error7904/KCNVrmModTool
// Copyright (C) 2026 error7904
// Part of a modified version of KCNVrmModTool by 剧毒的KCN (JDDKCN) - https://github.com/JDDKCN/KCNVrmModTool
//
// This program is free software: you can redistribute it and/or modify it under the terms of
// the GNU Affero General Public License as published by the Free Software Foundation, version 3.
// This program is distributed WITHOUT ANY WARRANTY. See the LICENSE file for details.
namespace KCNVrmModTool.Hardware
{
    /// <summary>
    /// USB-I2C 桥接器抽象。地址均为 8bit 格式 (7bit 地址 &lt;&lt; 1)，返回 0 表示成功。
    /// </summary>
    public interface II2cAdapter
    {
        string Name { get; }

        /// <summary>写入 data[0..length)，data[0] 通常为 PMBus 命令码。</summary>
        int WriteBlock(byte address, byte[] data, uint length, uint speed, byte usesPec);

        /// <summary>写入寄存器号 regIndex，重复起始后读取 length 字节到 data。</summary>
        int ReadBlock(byte address, byte[] data, uint length, uint speed, byte usesPec, byte regIndex);
    }
}
