// LGA3647-VrmModTool - https://github.com/error7904/LGA3647-VrmModTool
// Original work Copyright (C) 2023-2025 剧毒的KCN (JDDKCN) - https://github.com/JDDKCN/KCNVrmModTool
// Modified by error7904 on 2026-12-19, 2026-12-25: derive from TPS5367xControllerBase, updated namespace.
//
// This program is free software: you can redistribute it and/or modify it under the terms of
// the GNU Affero General Public License as published by the Free Software Foundation, version 3.
// This program is distributed WITHOUT ANY WARRANTY. See the LICENSE file for details.

using LGA3647VrmModTool.Hardware;

namespace LGA3647VrmModTool.VRM
{
    public sealed class TPS53678Controller : TPS5367xControllerBase
    {
        public override string ModelName => "TPS53678";
        protected override byte ExpectedIdByte0 => 0x01;
        protected override byte ExpectedIdByte1 => 0x78;

        public TPS53678Controller(II2cAdapter device) : base(device)
        {
        }
    }
}
