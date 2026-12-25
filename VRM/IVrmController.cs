// LGA3647-VrmModTool - https://github.com/error7904/LGA3647-VrmModTool
// Original work Copyright (C) 2023-2025 剧毒的KCN (JDDKCN) - https://github.com/JDDKCN/KCNVrmModTool
// Modified by error7904 on 2026-12-25: added ModelName property, updated namespace.
//
// This program is free software: you can redistribute it and/or modify it under the terms of
// the GNU Affero General Public License as published by the Free Software Foundation, version 3.
// This program is distributed WITHOUT ANY WARRANTY. See the LICENSE file for details.

namespace LGA3647VrmModTool.VRM
{
    public interface IVrmController
    {
        string ModelName { get; }
        bool DetectDevice(byte address);
        int SetIccMaxToMaximum(byte address);
    }
}
