using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using Gamma_Pro.WinForms.Models;
using Gamma_Pro.WinForms.Native;
using Microsoft.Win32;

namespace Gamma_Pro.WinForms.Services
{
    internal sealed class MonitorService
    {
        private const int DisplayDeviceAttachedToDesktop = 0x00000001;
        private const int DisplayDevicePrimaryDevice = 0x00000004;
        private const int DisplayDeviceMirroringDriver = 0x00000008;
        private const uint EddGetDeviceInterfaceName = 0x00000001;

        private const uint QdcOnlyActivePaths = 0x00000002;
        private const int ErrorSuccess = 0;
        private const int ErrorInsufficientBuffer = 122;
        private const uint DisplayConfigDeviceInfoGetSourceName = 1;
        private const uint DisplayConfigDeviceInfoGetTargetName = 2;

        private const int EdidDescriptorStart = 54;
        private const int EdidDescriptorEnd = 126;
        private const int EdidDescriptorLength = 18;
        private const int EdidDescriptorTextStart = 5;
        private const int EdidDescriptorTextLength = 13;
        private const byte EdidMonitorNameDescriptor = 0xFC;
        private const byte EdidMonitorTextDescriptor = 0xFE;

        private const string GenericMonitorFallback = "Generic Monitor";

        public IList<MonitorInfo> GetMonitors()
        {
            var monitors = new List<MonitorInfo>();
            var displayConfigNames = GetActiveDisplayConfigNames();

            try
            {
                for (uint adapterIndex = 0; ; adapterIndex++)
                {
                    var displayDevice = CreateDisplayDevice();
                    if (!NativeMethods.EnumDisplayDevices(null, adapterIndex, ref displayDevice, 0))
                    {
                        break;
                    }

                    if (!IsUsableDisplay(displayDevice.StateFlags))
                    {
                        continue;
                    }

                    var deviceName = SafeTrim(displayDevice.DeviceName);
                    if (string.IsNullOrWhiteSpace(deviceName))
                    {
                        continue;
                    }

                    monitors.Add(new MonitorInfo(
                        monitors.Count + 1,
                        deviceName,
                        GetFriendlyName(deviceName, displayConfigNames),
                        IsPrimary(displayDevice.StateFlags)));
                }
            }
            catch
            {
                monitors.Clear();
            }

            return monitors;
        }

        private static NativeMethods.DisplayDevice CreateDisplayDevice()
        {
            return new NativeMethods.DisplayDevice
            {
                cb = Marshal.SizeOf(typeof(NativeMethods.DisplayDevice)),
                DeviceName = string.Empty,
                DeviceString = string.Empty,
                DeviceID = string.Empty,
                DeviceKey = string.Empty
            };
        }

        private static string GetFriendlyName(
            string deviceName,
            IDictionary<string, DisplayConfigDisplayName> displayConfigNames)
        {
            var monitorDevice = GetMonitorDevice(deviceName);
            DisplayConfigDisplayName displayConfigName;
            displayConfigNames.TryGetValue(deviceName, out displayConfigName);

            if (displayConfigName != null)
            {
                var edidName = TryReadEdidFriendlyName(displayConfigName.MonitorDevicePath);
                if (IsUsefulMonitorName(edidName))
                {
                    return CleanMonitorName(edidName);
                }

                var displayConfigFriendlyName = CleanMonitorName(displayConfigName.FriendlyName);
                if (IsUsefulMonitorName(displayConfigFriendlyName))
                {
                    return displayConfigFriendlyName;
                }
            }

            var monitorDeviceEdidName = TryReadEdidFriendlyName(monitorDevice.DeviceID);
            if (IsUsefulMonitorName(monitorDeviceEdidName))
            {
                return CleanMonitorName(monitorDeviceEdidName);
            }

            var monitorName = CleanMonitorName(monitorDevice.DeviceString);
            if (IsUsefulMonitorName(monitorName))
            {
                return monitorName;
            }

            if (displayConfigName != null && !string.IsNullOrWhiteSpace(displayConfigName.MonitorDevicePath))
            {
                return SafeTrim(displayConfigName.MonitorDevicePath);
            }

            return string.IsNullOrWhiteSpace(deviceName)
                ? GenericMonitorFallback
                : deviceName;
        }

        private static NativeMethods.DisplayDevice GetMonitorDevice(string deviceName)
        {
            var fallback = CreateDisplayDevice();
            var hasFallback = false;

            for (uint monitorIndex = 0; ; monitorIndex++)
            {
                var monitorDevice = CreateDisplayDevice();
                if (!NativeMethods.EnumDisplayDevices(
                    deviceName,
                    monitorIndex,
                    ref monitorDevice,
                    EddGetDeviceInterfaceName))
                {
                    break;
                }

                if (!hasFallback)
                {
                    fallback = monitorDevice;
                    hasFallback = true;
                }

                if ((monitorDevice.StateFlags & DisplayDeviceAttachedToDesktop) == DisplayDeviceAttachedToDesktop)
                {
                    return monitorDevice;
                }
            }

            if (hasFallback)
            {
                return fallback;
            }

            var legacyMonitorDevice = CreateDisplayDevice();
            if (NativeMethods.EnumDisplayDevices(deviceName, 0, ref legacyMonitorDevice, 0))
            {
                return legacyMonitorDevice;
            }

            return CreateDisplayDevice();
        }

        private static IDictionary<string, DisplayConfigDisplayName> GetActiveDisplayConfigNames()
        {
            var names = new Dictionary<string, DisplayConfigDisplayName>(StringComparer.OrdinalIgnoreCase);

            try
            {
                uint pathCount;
                uint modeCount;
                var result = NativeMethods.GetDisplayConfigBufferSizes(
                    QdcOnlyActivePaths,
                    out pathCount,
                    out modeCount);

                if (result != ErrorSuccess || pathCount == 0)
                {
                    return names;
                }

                for (var attempt = 0; attempt < 3; attempt++)
                {
                    var paths = new NativeMethods.DisplayConfigPathInfo[(int)pathCount];
                    var modes = new NativeMethods.DisplayConfigModeInfo[(int)modeCount];
                    var queryPathCount = pathCount;
                    var queryModeCount = modeCount;

                    result = NativeMethods.QueryDisplayConfig(
                        QdcOnlyActivePaths,
                        ref queryPathCount,
                        paths,
                        ref queryModeCount,
                        modes,
                        IntPtr.Zero);

                    if (result == ErrorInsufficientBuffer)
                    {
                        result = NativeMethods.GetDisplayConfigBufferSizes(
                            QdcOnlyActivePaths,
                            out pathCount,
                            out modeCount);

                        if (result != ErrorSuccess)
                        {
                            return names;
                        }

                        continue;
                    }

                    if (result != ErrorSuccess)
                    {
                        return names;
                    }

                    var actualPathCount = Math.Min((int)queryPathCount, paths.Length);
                    for (var index = 0; index < actualPathCount; index++)
                    {
                        var path = paths[index];
                        var sourceName = GetDisplayConfigSourceName(
                            path.sourceInfo.adapterId,
                            path.sourceInfo.id);

                        if (string.IsNullOrWhiteSpace(sourceName))
                        {
                            continue;
                        }

                        var targetName = GetDisplayConfigTargetName(
                            path.targetInfo.adapterId,
                            path.targetInfo.id);

                        AddDisplayConfigName(names, sourceName, targetName);
                    }

                    return names;
                }
            }
            catch
            {
            }

            return names;
        }

        private static string GetDisplayConfigSourceName(NativeMethods.Luid adapterId, uint id)
        {
            var sourceName = new NativeMethods.DisplayConfigSourceDeviceName
            {
                header = CreateDisplayConfigHeader(
                    DisplayConfigDeviceInfoGetSourceName,
                    typeof(NativeMethods.DisplayConfigSourceDeviceName),
                    adapterId,
                    id),
                viewGdiDeviceName = string.Empty
            };

            return NativeMethods.DisplayConfigGetDeviceInfo(ref sourceName) == ErrorSuccess
                ? SafeTrim(sourceName.viewGdiDeviceName)
                : string.Empty;
        }

        private static DisplayConfigDisplayName GetDisplayConfigTargetName(NativeMethods.Luid adapterId, uint id)
        {
            var targetName = new NativeMethods.DisplayConfigTargetDeviceName
            {
                header = CreateDisplayConfigHeader(
                    DisplayConfigDeviceInfoGetTargetName,
                    typeof(NativeMethods.DisplayConfigTargetDeviceName),
                    adapterId,
                    id),
                monitorFriendlyDeviceName = string.Empty,
                monitorDevicePath = string.Empty
            };

            if (NativeMethods.DisplayConfigGetDeviceInfo(ref targetName) != ErrorSuccess)
            {
                return new DisplayConfigDisplayName(string.Empty, string.Empty);
            }

            return new DisplayConfigDisplayName(
                CleanMonitorName(targetName.monitorFriendlyDeviceName),
                SafeTrim(targetName.monitorDevicePath));
        }

        private static NativeMethods.DisplayConfigDeviceInfoHeader CreateDisplayConfigHeader(
            uint type,
            Type packetType,
            NativeMethods.Luid adapterId,
            uint id)
        {
            return new NativeMethods.DisplayConfigDeviceInfoHeader
            {
                type = type,
                size = (uint)Marshal.SizeOf(packetType),
                adapterId = adapterId,
                id = id
            };
        }

        private static void AddDisplayConfigName(
            IDictionary<string, DisplayConfigDisplayName> names,
            string sourceName,
            DisplayConfigDisplayName candidate)
        {
            if (candidate == null)
            {
                return;
            }

            DisplayConfigDisplayName existing;
            if (!names.TryGetValue(sourceName, out existing) || IsBetterDisplayConfigName(candidate, existing))
            {
                names[sourceName] = candidate;
            }
        }

        private static bool IsBetterDisplayConfigName(
            DisplayConfigDisplayName candidate,
            DisplayConfigDisplayName existing)
        {
            var candidateHasName = IsUsefulMonitorName(candidate.FriendlyName);
            var existingHasName = existing != null && IsUsefulMonitorName(existing.FriendlyName);

            if (candidateHasName != existingHasName)
            {
                return candidateHasName;
            }

            return existing != null
                && string.IsNullOrWhiteSpace(existing.MonitorDevicePath)
                && !string.IsNullOrWhiteSpace(candidate.MonitorDevicePath);
        }

        private static string TryReadEdidFriendlyName(string monitorDevicePath)
        {
            var registryDevicePath = TryCreateDisplayRegistryPath(monitorDevicePath);
            var friendlyName = TryReadEdidFriendlyNameFromRegistryPath(registryDevicePath);
            if (IsUsefulMonitorName(friendlyName))
            {
                return friendlyName;
            }

            var hardwareId = TryGetDisplayHardwareId(monitorDevicePath);
            if (string.IsNullOrWhiteSpace(hardwareId))
            {
                return string.Empty;
            }

            return TryReadEdidFriendlyNameFromHardwareId(hardwareId);
        }

        private static string TryReadEdidFriendlyNameFromRegistryPath(string registryDevicePath)
        {
            if (string.IsNullOrWhiteSpace(registryDevicePath))
            {
                return string.Empty;
            }

            try
            {
                using (var deviceParameters = Registry.LocalMachine.OpenSubKey(
                    registryDevicePath + @"\Device Parameters"))
                {
                    if (deviceParameters == null)
                    {
                        return string.Empty;
                    }

                    var edid = deviceParameters.GetValue("EDID") as byte[];
                    return TryParseEdidMonitorName(edid);
                }
            }
            catch
            {
                return string.Empty;
            }
        }

        private static string TryReadEdidFriendlyNameFromHardwareId(string hardwareId)
        {
            try
            {
                using (var hardwareKey = Registry.LocalMachine.OpenSubKey(
                    @"SYSTEM\CurrentControlSet\Enum\DISPLAY\" + hardwareId))
                {
                    if (hardwareKey == null)
                    {
                        return string.Empty;
                    }

                    foreach (var instanceName in hardwareKey.GetSubKeyNames())
                    {
                        var friendlyName = TryReadEdidFriendlyNameFromRegistryPath(
                            BuildDisplayRegistryPath(hardwareId, instanceName));

                        if (IsUsefulMonitorName(friendlyName))
                        {
                            return friendlyName;
                        }
                    }
                }
            }
            catch
            {
            }

            return string.Empty;
        }

        private static string TryCreateDisplayRegistryPath(string monitorDevicePath)
        {
            var path = SafeTrim(monitorDevicePath).Replace('/', '\\');
            if (string.IsNullOrWhiteSpace(path))
            {
                return string.Empty;
            }

            var registryPath = TryCreateHashSeparatedRegistryPath(path, "DISPLAY");
            if (!string.IsNullOrWhiteSpace(registryPath))
            {
                return registryPath;
            }

            registryPath = TryCreateHashSeparatedRegistryPath(path, "MONITOR");
            if (!string.IsNullOrWhiteSpace(registryPath))
            {
                return registryPath;
            }

            registryPath = TryCreateSlashSeparatedRegistryPath(path, "DISPLAY");
            if (!string.IsNullOrWhiteSpace(registryPath))
            {
                return registryPath;
            }

            return TryCreateSlashSeparatedRegistryPath(path, "MONITOR");
        }

        private static string TryCreateHashSeparatedRegistryPath(string path, string prefix)
        {
            var marker = prefix + "#";
            var markerIndex = path.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
            if (markerIndex < 0)
            {
                return string.Empty;
            }

            var tail = path.Substring(markerIndex);
            var classMarkerIndex = tail.IndexOf("#{", StringComparison.Ordinal);
            if (classMarkerIndex >= 0)
            {
                tail = tail.Substring(0, classMarkerIndex);
            }

            var segments = tail.Split(new[] { '#' }, StringSplitOptions.RemoveEmptyEntries);
            return segments.Length >= 3
                ? BuildDisplayRegistryPath(segments[1], segments[2])
                : string.Empty;
        }

        private static string TryCreateSlashSeparatedRegistryPath(string path, string prefix)
        {
            var marker = prefix + "\\";
            var markerIndex = path.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
            if (markerIndex < 0)
            {
                return string.Empty;
            }

            var tail = path.Substring(markerIndex);
            var segments = tail.Split(new[] { '\\' }, StringSplitOptions.RemoveEmptyEntries);
            return segments.Length >= 3
                ? BuildDisplayRegistryPath(segments[1], segments[2])
                : string.Empty;
        }

        private static string TryGetDisplayHardwareId(string monitorDevicePath)
        {
            var path = SafeTrim(monitorDevicePath).Replace('/', '\\');
            if (string.IsNullOrWhiteSpace(path))
            {
                return string.Empty;
            }

            var hardwareId = TryGetHashSeparatedHardwareId(path, "DISPLAY");
            if (!string.IsNullOrWhiteSpace(hardwareId))
            {
                return hardwareId;
            }

            hardwareId = TryGetHashSeparatedHardwareId(path, "MONITOR");
            if (!string.IsNullOrWhiteSpace(hardwareId))
            {
                return hardwareId;
            }

            hardwareId = TryGetSlashSeparatedHardwareId(path, "DISPLAY");
            if (!string.IsNullOrWhiteSpace(hardwareId))
            {
                return hardwareId;
            }

            return TryGetSlashSeparatedHardwareId(path, "MONITOR");
        }

        private static string TryGetHashSeparatedHardwareId(string path, string prefix)
        {
            var marker = prefix + "#";
            var markerIndex = path.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
            if (markerIndex < 0)
            {
                return string.Empty;
            }

            var tail = path.Substring(markerIndex);
            var segments = tail.Split(new[] { '#' }, StringSplitOptions.RemoveEmptyEntries);
            return segments.Length >= 2 ? SafeTrim(segments[1]) : string.Empty;
        }

        private static string TryGetSlashSeparatedHardwareId(string path, string prefix)
        {
            var marker = prefix + "\\";
            var markerIndex = path.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
            if (markerIndex < 0)
            {
                return string.Empty;
            }

            var tail = path.Substring(markerIndex);
            var segments = tail.Split(new[] { '\\' }, StringSplitOptions.RemoveEmptyEntries);
            return segments.Length >= 2 ? SafeTrim(segments[1]) : string.Empty;
        }

        private static string BuildDisplayRegistryPath(string hardwareId, string instanceName)
        {
            if (string.IsNullOrWhiteSpace(hardwareId) || string.IsNullOrWhiteSpace(instanceName))
            {
                return string.Empty;
            }

            return @"SYSTEM\CurrentControlSet\Enum\DISPLAY\" + hardwareId + "\\" + instanceName;
        }

        private static string TryParseEdidMonitorName(byte[] edid)
        {
            var monitorName = TryParseEdidDescriptorText(edid, EdidMonitorNameDescriptor);
            if (IsUsefulMonitorName(monitorName))
            {
                return monitorName;
            }

            monitorName = TryParseEdidDescriptorText(edid, EdidMonitorTextDescriptor);
            return IsUsefulMonitorName(monitorName) ? monitorName : string.Empty;
        }

        private static string TryParseEdidDescriptorText(byte[] edid, byte descriptorType)
        {
            if (edid == null || edid.Length < 128)
            {
                return string.Empty;
            }

            for (var offset = EdidDescriptorStart;
                offset + EdidDescriptorLength <= edid.Length && offset < EdidDescriptorEnd;
                offset += EdidDescriptorLength)
            {
                if (edid[offset] != 0x00 ||
                    edid[offset + 1] != 0x00 ||
                    edid[offset + 2] != 0x00 ||
                    edid[offset + 3] != descriptorType ||
                    edid[offset + 4] != 0x00)
                {
                    continue;
                }

                return CleanMonitorName(ReadEdidText(
                    edid,
                    offset + EdidDescriptorTextStart,
                    EdidDescriptorTextLength));
            }

            return string.Empty;
        }

        private static string ReadEdidText(byte[] edid, int startIndex, int length)
        {
            var builder = new StringBuilder();
            var endIndex = Math.Min(edid.Length, startIndex + length);

            for (var index = startIndex; index < endIndex; index++)
            {
                var value = edid[index];
                if (value == 0x00 || value == 0x0A || value == 0x0D)
                {
                    break;
                }

                if (value >= 0x20 && value <= 0x7E)
                {
                    builder.Append((char)value);
                }
            }

            return CollapseWhitespace(builder.ToString());
        }

        private static bool IsUsefulMonitorName(string value)
        {
            var name = CleanMonitorName(value);
            return !string.IsNullOrWhiteSpace(name) && !IsGenericMonitorName(name);
        }

        private static bool IsGenericMonitorName(string value)
        {
            var name = CollapseWhitespace(SafeTrim(value)).ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(name))
            {
                return true;
            }

            return name == "GENERIC PNP MONITOR"
                || name == "GENERIC NON-PNP MONITOR"
                || name == "GENERIC MONITOR"
                || name == "PNP MONITOR"
                || name == "DEFAULT MONITOR"
                || (name.IndexOf("GENERIC", StringComparison.Ordinal) >= 0
                    && name.IndexOf("MONITOR", StringComparison.Ordinal) >= 0);
        }

        private static string CleanMonitorName(string value)
        {
            var name = CollapseWhitespace(SafeTrim(value));
            if (string.IsNullOrWhiteSpace(name))
            {
                return string.Empty;
            }

            return StripTrailingConnectorSuffix(name);
        }

        private static string StripTrailingConnectorSuffix(string value)
        {
            if (string.IsNullOrWhiteSpace(value) || !value.EndsWith(")", StringComparison.Ordinal))
            {
                return value;
            }

            var suffixStart = value.LastIndexOf(" (", StringComparison.Ordinal);
            if (suffixStart < 0)
            {
                return value;
            }

            var suffix = value.Substring(suffixStart + 2, value.Length - suffixStart - 3);
            if (!IsConnectorSuffix(suffix))
            {
                return value;
            }

            return value.Substring(0, suffixStart).TrimEnd();
        }

        private static bool IsConnectorSuffix(string value)
        {
            var normalized = SafeTrim(value)
                .Replace(" ", string.Empty)
                .Replace("-", string.Empty)
                .ToUpperInvariant();

            return normalized == "DP"
                || normalized == "DISPLAYPORT"
                || normalized == "HDMI"
                || normalized == "DVI"
                || normalized == "VGA"
                || normalized == "USBC"
                || normalized.StartsWith("DP", StringComparison.Ordinal)
                || normalized.StartsWith("HDMI", StringComparison.Ordinal);
        }

        private static string CollapseWhitespace(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            var builder = new StringBuilder();
            var previousWasSpace = false;

            foreach (var character in value)
            {
                if (char.IsWhiteSpace(character))
                {
                    if (!previousWasSpace)
                    {
                        builder.Append(' ');
                        previousWasSpace = true;
                    }

                    continue;
                }

                builder.Append(character);
                previousWasSpace = false;
            }

            return builder.ToString().Trim();
        }

        private static bool IsPrimary(int stateFlags)
        {
            return (stateFlags & DisplayDevicePrimaryDevice) == DisplayDevicePrimaryDevice;
        }

        private static bool IsUsableDisplay(int stateFlags)
        {
            return (stateFlags & DisplayDeviceAttachedToDesktop) == DisplayDeviceAttachedToDesktop
                && (stateFlags & DisplayDeviceMirroringDriver) != DisplayDeviceMirroringDriver;
        }

        private static string SafeTrim(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();
        }

        private sealed class DisplayConfigDisplayName
        {
            public DisplayConfigDisplayName(string friendlyName, string monitorDevicePath)
            {
                FriendlyName = friendlyName ?? string.Empty;
                MonitorDevicePath = monitorDevicePath ?? string.Empty;
            }

            public string FriendlyName { get; private set; }

            public string MonitorDevicePath { get; private set; }
        }
    }
}
