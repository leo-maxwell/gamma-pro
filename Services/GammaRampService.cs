using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;
using Gamma_Pro.WinForms.Models;
using Gamma_Pro.WinForms.Native;

namespace Gamma_Pro.WinForms.Services
{
    internal sealed class GammaRampService
    {
        private const int NativeRampLength = GammaRamp.ChannelLength * 3;
        private const int RedOffset = 0;
        private const int GreenOffset = GammaRamp.ChannelLength;
        private const int BlueOffset = GammaRamp.ChannelLength * 2;

        private readonly object cacheLock = new object();
        private readonly Dictionary<string, GammaRamp> originalRamps =
            new Dictionary<string, GammaRamp>(StringComparer.OrdinalIgnoreCase);

        public bool HasOriginalRamp(MonitorInfo monitor)
        {
            if (monitor == null || string.IsNullOrWhiteSpace(monitor.DeviceName))
            {
                return false;
            }

            lock (cacheLock)
            {
                return originalRamps.ContainsKey(monitor.DeviceName);
            }
        }

        public bool TryReadCurrentRamp(MonitorInfo monitor, out GammaRamp ramp, out string errorMessage)
        {
            ramp = null;
            errorMessage = string.Empty;

            if (!TryValidateMonitor(monitor, out errorMessage))
            {
                return false;
            }

            IntPtr deviceContext;
            if (!TryCreateDeviceContext(monitor, out deviceContext, out errorMessage))
            {
                return false;
            }

            var releaseError = string.Empty;
            var success = false;
            try
            {
                var nativeRamp = new ushort[NativeRampLength];
                if (!NativeMethods.GetDeviceGammaRamp(deviceContext, nativeRamp))
                {
                    errorMessage = FormatWin32Error("GetDeviceGammaRamp");
                    return false;
                }

                ramp = FromNativeRamp(nativeRamp);
                success = true;
            }
            finally
            {
                releaseError = ReleaseDeviceContext(deviceContext);
            }

            if (!success)
            {
                return false;
            }

            if (!string.IsNullOrEmpty(releaseError))
            {
                errorMessage = releaseError;
                ramp = null;
                return false;
            }

            return true;
        }

        public bool TryApplyRamp(MonitorInfo monitor, GammaRamp ramp, out string errorMessage)
        {
            bool setDeviceGammaRampRejected;
            return TryApplyRamp(monitor, ramp, out errorMessage, out setDeviceGammaRampRejected);
        }

        public bool TryApplyRamp(
            MonitorInfo monitor,
            GammaRamp ramp,
            out string errorMessage,
            out bool setDeviceGammaRampRejected)
        {
            errorMessage = string.Empty;
            setDeviceGammaRampRejected = false;

            if (ramp == null)
            {
                errorMessage = "Gamma ramp is required.";
                return false;
            }

            if (!CaptureOriginalRampIfNeeded(monitor, out errorMessage))
            {
                return false;
            }

            return TrySetRamp(monitor, ramp, "SetDeviceGammaRamp", out errorMessage, out setDeviceGammaRampRejected);
        }

        public bool TryRestoreOriginalRamp(MonitorInfo monitor, out string errorMessage)
        {
            errorMessage = string.Empty;

            if (!TryValidateMonitor(monitor, out errorMessage))
            {
                return false;
            }

            GammaRamp originalRamp;
            lock (cacheLock)
            {
                if (!originalRamps.TryGetValue(monitor.DeviceName, out originalRamp))
                {
                    errorMessage = "No original gamma ramp has been captured for this monitor.";
                    return false;
                }
            }

            return TrySetRamp(monitor, originalRamp, "SetDeviceGammaRamp", out errorMessage);
        }

        public bool TryRestoreAllOriginalRamps(out IReadOnlyList<string> errors)
        {
            var errorList = new List<string>();
            var rampsToRestore = new List<KeyValuePair<string, GammaRamp>>();

            lock (cacheLock)
            {
                foreach (var originalRamp in originalRamps)
                {
                    rampsToRestore.Add(originalRamp);
                }
            }

            foreach (var originalRamp in rampsToRestore)
            {
                var monitor = new MonitorInfo(1, originalRamp.Key, originalRamp.Key, false);

                try
                {
                    string errorMessage;
                    if (!TrySetRamp(monitor, originalRamp.Value, "SetDeviceGammaRamp", out errorMessage))
                    {
                        errorList.Add(originalRamp.Key + ": " + errorMessage);
                    }
                }
                catch (Exception ex)
                {
                    errorList.Add(originalRamp.Key + ": " + ex.Message);
                }
            }

            errors = errorList.AsReadOnly();
            return errorList.Count == 0;
        }

        public bool CaptureOriginalRampIfNeeded(MonitorInfo monitor, out string errorMessage)
        {
            errorMessage = string.Empty;

            if (!TryValidateMonitor(monitor, out errorMessage))
            {
                return false;
            }

            lock (cacheLock)
            {
                if (originalRamps.ContainsKey(monitor.DeviceName))
                {
                    return true;
                }
            }

            GammaRamp currentRamp;
            if (!TryReadCurrentRamp(monitor, out currentRamp, out errorMessage))
            {
                return false;
            }

            lock (cacheLock)
            {
                if (!originalRamps.ContainsKey(monitor.DeviceName))
                {
                    originalRamps.Add(monitor.DeviceName, currentRamp);
                }
            }

            return true;
        }

        private static bool TrySetRamp(MonitorInfo monitor, GammaRamp ramp, string operationName, out string errorMessage)
        {
            bool setDeviceGammaRampRejected;
            return TrySetRamp(monitor, ramp, operationName, out errorMessage, out setDeviceGammaRampRejected);
        }

        private static bool TrySetRamp(
            MonitorInfo monitor,
            GammaRamp ramp,
            string operationName,
            out string errorMessage,
            out bool setDeviceGammaRampRejected)
        {
            errorMessage = string.Empty;
            setDeviceGammaRampRejected = false;

            if (!TryValidateMonitor(monitor, out errorMessage))
            {
                return false;
            }

            ushort[] nativeRamp;
            try
            {
                nativeRamp = ToNativeRamp(ramp);
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
                return false;
            }

            IntPtr deviceContext;
            if (!TryCreateDeviceContext(monitor, out deviceContext, out errorMessage))
            {
                return false;
            }

            var releaseError = string.Empty;
            var success = false;
            try
            {
                if (!NativeMethods.SetDeviceGammaRamp(deviceContext, nativeRamp))
                {
                    errorMessage = FormatWin32Error(operationName);
                    setDeviceGammaRampRejected = true;
                    return false;
                }

                success = true;
            }
            finally
            {
                releaseError = ReleaseDeviceContext(deviceContext);
            }

            if (!success)
            {
                return false;
            }

            if (!string.IsNullOrEmpty(releaseError))
            {
                errorMessage = releaseError;
                return false;
            }

            return true;
        }

        private static bool TryValidateMonitor(MonitorInfo monitor, out string errorMessage)
        {
            if (monitor == null)
            {
                errorMessage = "Monitor is required.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(monitor.DeviceName))
            {
                errorMessage = "Monitor device name is required.";
                return false;
            }

            errorMessage = string.Empty;
            return true;
        }

        private static bool TryCreateDeviceContext(MonitorInfo monitor, out IntPtr deviceContext, out string errorMessage)
        {
            deviceContext = NativeMethods.CreateDC("DISPLAY", monitor.DeviceName, null, IntPtr.Zero);
            if (deviceContext == IntPtr.Zero)
            {
                errorMessage = FormatWin32Error("CreateDC");
                return false;
            }

            errorMessage = string.Empty;
            return true;
        }

        private static string ReleaseDeviceContext(IntPtr deviceContext)
        {
            if (deviceContext == IntPtr.Zero)
            {
                return string.Empty;
            }

            return NativeMethods.DeleteDC(deviceContext)
                ? string.Empty
                : FormatWin32Error("DeleteDC");
        }

        private static ushort[] ToNativeRamp(GammaRamp ramp)
        {
            if (ramp == null)
            {
                throw new ArgumentNullException("ramp");
            }

            GammaRamp.ValidateChannel(ramp.Red, "red");
            GammaRamp.ValidateChannel(ramp.Green, "green");
            GammaRamp.ValidateChannel(ramp.Blue, "blue");

            var nativeRamp = new ushort[NativeRampLength];
            Array.Copy(ramp.Red, 0, nativeRamp, RedOffset, GammaRamp.ChannelLength);
            Array.Copy(ramp.Green, 0, nativeRamp, GreenOffset, GammaRamp.ChannelLength);
            Array.Copy(ramp.Blue, 0, nativeRamp, BlueOffset, GammaRamp.ChannelLength);
            return nativeRamp;
        }

        private static GammaRamp FromNativeRamp(ushort[] nativeRamp)
        {
            if (nativeRamp == null)
            {
                throw new ArgumentNullException("nativeRamp");
            }

            if (nativeRamp.Length != NativeRampLength)
            {
                throw new ArgumentException("Native gamma ramp buffers must contain exactly 768 entries.", "nativeRamp");
            }

            var red = new ushort[GammaRamp.ChannelLength];
            var green = new ushort[GammaRamp.ChannelLength];
            var blue = new ushort[GammaRamp.ChannelLength];

            Array.Copy(nativeRamp, RedOffset, red, 0, GammaRamp.ChannelLength);
            Array.Copy(nativeRamp, GreenOffset, green, 0, GammaRamp.ChannelLength);
            Array.Copy(nativeRamp, BlueOffset, blue, 0, GammaRamp.ChannelLength);

            return new GammaRamp(red, green, blue);
        }

        private static string FormatWin32Error(string operation)
        {
            var errorCode = Marshal.GetLastWin32Error();
            if (errorCode == 0)
            {
                return operation + " failed.";
            }

            return string.Format(
                "{0} failed with Win32 error {1}: {2}",
                operation,
                errorCode,
                new Win32Exception(errorCode).Message);
        }
    }
}
