// LGA3647-VrmModTool - https://github.com/error7904/LGA3647-VrmModTool
// Original work Copyright (C) 2023-2025 剧毒的KCN (JDDKCN) - https://github.com/JDDKCN/KCNVrmModTool
// Modified by error7904 on 2026-12-25: unified adapter options, multi-address list, detect/help commands.
//
// This program is free software: you can redistribute it and/or modify it under the terms of
// the GNU Affero General Public License as published by the Free Software Foundation, version 3.
// This program is distributed WITHOUT ANY WARRANTY. See the LICENSE file for details.

namespace LGA3647VrmModTool.Models
{
    public enum Command
    {
        None,
        Help,
        Detect,
        Scan,
        MP2955A,
        PXE1610C,
        TPS53679,
        TPS53678
    }

    public enum AdapterMode
    {
        Auto,
        Ch341,
        Mcp2221
    }

    public sealed class CommandOptions
    {
        public Command Command { get; set; } = Command.None;
        public AdapterMode Adapter { get; set; } = AdapterMode.Auto;
        public uint DeviceIndex { get; set; } = 0;
        public uint Ch341SpeedMode { get; set; } = 1; // 1 = 100kHz
        public byte Ch341NakMask { get; set; } = 0x80;
        public bool Verbose { get; set; }
        public bool AssumeYes { get; set; }
        public bool NoPause { get; set; }

        public byte StartAddress { get; set; }
        public byte EndAddress { get; set; }
        public List<byte> Addresses { get; } = new();

        public bool IsWriteCommand => Command is Command.MP2955A or Command.PXE1610C or Command.TPS53679 or Command.TPS53678;
    }
}
