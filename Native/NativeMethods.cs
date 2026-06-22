using System;
using System.Runtime.InteropServices;

namespace Gamma_Pro.WinForms.Native
{
    internal static class NativeMethods
    {
        [DllImport("gdi32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool GetDeviceGammaRamp(
            IntPtr hdc,
            [In, Out, MarshalAs(UnmanagedType.LPArray, SizeConst = 768)] ushort[] ramp);

        [DllImport("gdi32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool SetDeviceGammaRamp(
            IntPtr hdc,
            [In, MarshalAs(UnmanagedType.LPArray, SizeConst = 768)] ushort[] ramp);

        [DllImport("gdi32.dll", EntryPoint = "CreateDCW", CharSet = CharSet.Unicode, SetLastError = true)]
        internal static extern IntPtr CreateDC(
            string driverName,
            string deviceName,
            string output,
            IntPtr initData);

        [DllImport("gdi32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool DeleteDC(IntPtr hdc);

        [DllImport("user32.dll", EntryPoint = "EnumDisplayDevicesW", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool EnumDisplayDevices(
            string lpDevice,
            uint iDevNum,
            ref DisplayDevice lpDisplayDevice,
            uint dwFlags);

        [DllImport("user32.dll", SetLastError = true)]
        internal static extern int GetDisplayConfigBufferSizes(
            uint flags,
            out uint numPathArrayElements,
            out uint numModeInfoArrayElements);

        [DllImport("user32.dll", SetLastError = true)]
        internal static extern int QueryDisplayConfig(
            uint flags,
            ref uint numPathArrayElements,
            [Out] DisplayConfigPathInfo[] pathInfoArray,
            ref uint modeInfoArrayElements,
            [Out] DisplayConfigModeInfo[] modeInfoArray,
            IntPtr currentTopologyId);

        [DllImport("user32.dll", EntryPoint = "DisplayConfigGetDeviceInfo", CharSet = CharSet.Unicode)]
        internal static extern int DisplayConfigGetDeviceInfo(
            ref DisplayConfigSourceDeviceName requestPacket);

        [DllImport("user32.dll", EntryPoint = "DisplayConfigGetDeviceInfo", CharSet = CharSet.Unicode)]
        internal static extern int DisplayConfigGetDeviceInfo(
            ref DisplayConfigTargetDeviceName requestPacket);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool RegisterHotKey(
            IntPtr hWnd,
            int id,
            uint fsModifiers,
            uint vk);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool UnregisterHotKey(
            IntPtr hWnd,
            int id);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        internal static extern IntPtr SendMessage(
            IntPtr hWnd,
            int msg,
            IntPtr wParam,
            IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        internal static extern IntPtr CreateIconFromResourceEx(
            byte[] presbits,
            uint dwResSize,
            [MarshalAs(UnmanagedType.Bool)] bool fIcon,
            uint dwVer,
            int cxDesired,
            int cyDesired,
            uint flags);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool DestroyIcon(IntPtr hIcon);

        [DllImport("user32.dll", SetLastError = true)]
        internal static extern int GetSystemMetricsForDpi(
            int nIndex,
            uint dpi);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        internal struct DisplayDevice
        {
            internal int cb;

            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            internal string DeviceName;

            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            internal string DeviceString;

            internal int StateFlags;

            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            internal string DeviceID;

            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            internal string DeviceKey;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct Luid
        {
            internal uint LowPart;

            internal int HighPart;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct DisplayConfigPathInfo
        {
            internal DisplayConfigPathSourceInfo sourceInfo;

            internal DisplayConfigPathTargetInfo targetInfo;

            internal uint flags;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct DisplayConfigPathSourceInfo
        {
            internal Luid adapterId;

            internal uint id;

            internal uint modeInfoIdx;

            internal uint statusFlags;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct DisplayConfigPathTargetInfo
        {
            internal Luid adapterId;

            internal uint id;

            internal uint modeInfoIdx;

            internal uint outputTechnology;

            internal uint rotation;

            internal uint scaling;

            internal DisplayConfigRational refreshRate;

            internal uint scanLineOrdering;

            internal int targetAvailable;

            internal uint statusFlags;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct DisplayConfigRational
        {
            internal uint Numerator;

            internal uint Denominator;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct DisplayConfigModeInfo
        {
            internal uint infoType;

            internal uint id;

            internal Luid adapterId;

            internal DisplayConfigModeInfoUnion modeInfo;
        }

        [StructLayout(LayoutKind.Explicit)]
        internal struct DisplayConfigModeInfoUnion
        {
            [FieldOffset(0)]
            internal DisplayConfigTargetMode targetMode;

            [FieldOffset(0)]
            internal DisplayConfigSourceMode sourceMode;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct DisplayConfigTargetMode
        {
            internal DisplayConfigVideoSignalInfo targetVideoSignalInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct DisplayConfigVideoSignalInfo
        {
            internal ulong pixelRate;

            internal DisplayConfigRational hSyncFreq;

            internal DisplayConfigRational vSyncFreq;

            internal DisplayConfig2DRegion activeSize;

            internal DisplayConfig2DRegion totalSize;

            internal uint videoStandard;

            internal uint scanLineOrdering;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct DisplayConfig2DRegion
        {
            internal uint cx;

            internal uint cy;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct DisplayConfigSourceMode
        {
            internal uint width;

            internal uint height;

            internal uint pixelFormat;

            internal PointL position;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct PointL
        {
            internal int x;

            internal int y;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct DisplayConfigDeviceInfoHeader
        {
            internal uint type;

            internal uint size;

            internal Luid adapterId;

            internal uint id;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        internal struct DisplayConfigSourceDeviceName
        {
            internal DisplayConfigDeviceInfoHeader header;

            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            internal string viewGdiDeviceName;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        internal struct DisplayConfigTargetDeviceName
        {
            internal DisplayConfigDeviceInfoHeader header;

            internal uint flags;

            internal uint outputTechnology;

            internal ushort edidManufactureId;

            internal ushort edidProductCodeId;

            internal uint connectorInstance;

            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
            internal string monitorFriendlyDeviceName;

            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            internal string monitorDevicePath;
        }
    }
}
