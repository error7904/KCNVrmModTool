// LGA3647-VrmModTool - https://github.com/error7904/LGA3647-VrmModTool
// Original work Copyright (C) 2023-2025 剧毒的KCN (JDDKCN) - https://github.com/JDDKCN/KCNVrmModTool
// Modified by error7904 on 2026-12-25: case-insensitive parsing, global options, 0x prefix, strict validation.
//
// This program is free software: you can redistribute it and/or modify it under the terms of
// the GNU Affero General Public License as published by the Free Software Foundation, version 3.
// This program is distributed WITHOUT ANY WARRANTY. See the LICENSE file for details.

using System.Globalization;
using LGA3647VrmModTool.Models;

namespace LGA3647VrmModTool.Services
{
    public static class CommandLineParser
    {
        public static CommandOptions? Parse(string[] args, out string? error)
        {
            error = null;
            var options = new CommandOptions();

            if (args.Length == 0)
            {
                options.Command = Command.Help;
                return options;
            }

            var positional = new List<string>();

            for (int i = 0; i < args.Length; i++)
            {
                string raw = args[i];
                string normalized = NormalizeFlag(raw);

                switch (normalized)
                {
                    case "-h":
                    case "-help":
                    case "/?":
                        options.Command = Command.Help;
                        return options;

                    case "-auto":
                        options.Adapter = AdapterMode.Auto;
                        break;
                    case "-ch341":
                        options.Adapter = AdapterMode.Ch341;
                        break;
                    case "-mcp2221":
                        options.Adapter = AdapterMode.Mcp2221;
                        break;
                    case "-v":
                    case "-verbose":
                        options.Verbose = true;
                        break;
                    case "-y":
                    case "-yes":
                        options.AssumeYes = true;
                        break;
                    case "-nopause":
                    case "-no-pause":
                        options.NoPause = true;
                        break;

                    case "-index":
                        if (i + 1 >= args.Length || !uint.TryParse(args[++i], out uint idx) || idx > 15)
                        {
                            error = "-index 需要 0 到 15 之间的整数。";
                            return null;
                        }
                        options.DeviceIndex = idx;
                        break;

                    case "-speed":
                        if (i + 1 >= args.Length)
                        {
                            error = "-speed 缺少参数（支持 20 / 100 / 400 / 750）。";
                            return null;
                        }
                        switch (args[++i])
                        {
                            case "20": options.Ch341SpeedMode = 0; break;
                            case "100": options.Ch341SpeedMode = 1; break;
                            case "400": options.Ch341SpeedMode = 2; break;
                            case "750": options.Ch341SpeedMode = 3; break;
                            default:
                                error = "-speed 只支持 20 / 100 / 400 / 750（单位 kHz）。";
                                return null;
                        }
                        break;

                    case "-ackmask":
                        if (i + 1 >= args.Length || !TryParseHexByte(args[++i], out byte mask) || mask == 0)
                        {
                            error = "-ackmask 需要非零十六进制字节（例如 80 或 01）。";
                            return null;
                        }
                        options.Ch341NakMask = mask;
                        break;

                    case "-detect":
                        if (!SetCommand(options, Command.Detect, out error)) return null;
                        break;
                    case "-scan":
                        if (!SetCommand(options, Command.Scan, out error)) return null;
                        break;
                    case "-mp2955a":
                        if (!SetCommand(options, Command.MP2955A, out error)) return null;
                        break;
                    case "-pxe1610c":
                        if (!SetCommand(options, Command.PXE1610C, out error)) return null;
                        break;
                    case "-tps53679":
                        if (!SetCommand(options, Command.TPS53679, out error)) return null;
                        break;
                    case "-tps53678":
                        if (!SetCommand(options, Command.TPS53678, out error)) return null;
                        break;

                    default:
                        if (raw.StartsWith('-'))
                        {
                            error = $"未知参数: {raw}";
                            return null;
                        }
                        positional.Add(raw);
                        break;
                }
            }

            if (options.Command == Command.None)
            {
                if (positional.Count > 0)
                {
                    error = $"未指定命令，收到多余参数: {positional[0]}";
                    return null;
                }
                options.Command = Command.Help;
                return options;
            }

            foreach (string token in positional)
            {
                if (!TryParseHexByte(token, out byte addr) || addr > 0x7F)
                {
                    error = $"地址参数 \"{token}\" 无效（需为 00 - 7F 的十六进制 7-bit 地址）。";
                    return null;
                }
                options.Addresses.Add(addr);
            }

            if (options.Command is Command.Detect or Command.Scan)
            {
                byte defaultStart = options.Command == Command.Detect ? (byte)0x08 : (byte)0x20;
                byte defaultEnd = options.Command == Command.Detect ? (byte)0x77 : (byte)0x7F;

                if (options.Addresses.Count == 0)
                {
                    options.StartAddress = defaultStart;
                    options.EndAddress = defaultEnd;
                }
                else if (options.Addresses.Count == 1)
                {
                    options.StartAddress = options.Addresses[0];
                    options.EndAddress = options.Addresses[0];
                }
                else if (options.Addresses.Count == 2)
                {
                    options.StartAddress = options.Addresses[0];
                    options.EndAddress = options.Addresses[1];
                }
                else
                {
                    error = $"{options.Command} 最多接受 2 个地址参数 [start_addr] [end_addr]。";
                    return null;
                }

                if (options.StartAddress > options.EndAddress)
                {
                    error = $"起始地址 0x{options.StartAddress:X2} 大于结束地址 0x{options.EndAddress:X2}。";
                    return null;
                }
            }
            else if (options.IsWriteCommand)
            {
                if (options.Addresses.Count == 0)
                {
                    error = $"-{options.Command} 需要至少 1 个十六进制目标地址（例如: -{options.Command} 40 42）。";
                    return null;
                }

                if (options.Addresses.Any(a => a == 0x00))
                {
                    error = "目标 VRM 地址不能为 0x00。";
                    return null;
                }
            }

            return options;
        }

        private static string NormalizeFlag(string arg)
        {
            string lower = arg.ToLowerInvariant();
            if (lower.StartsWith("--"))
                return lower[1..];
            return lower;
        }

        private static bool SetCommand(CommandOptions options, Command cmd, out string? error)
        {
            if (options.Command != Command.None)
            {
                error = $"不能同时指定多个命令（已指定 -{options.Command}，又遇到 -{cmd}）。";
                return false;
            }
            options.Command = cmd;
            error = null;
            return true;
        }

        private static bool TryParseHexByte(string input, out byte value)
        {
            string s = input.Trim();
            if (s.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
                s = s[2..];
            return byte.TryParse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out value);
        }
    }
}
