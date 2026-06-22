using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Gamma_Pro.WinForms.Native;

namespace Gamma_Pro.WinForms
{
    internal static class AppIcons
    {
        private const int WmSetIcon = 0x0080;
        private const int SmCxIcon = 11;
        private const int SmCyIcon = 12;
        private const int SmCxSmallIcon = 49;
        private const int SmCySmallIcon = 50;
        private const string AppIconResourceName = "Gamma_Pro.WinForms.Resources.AppIcon.ico";
        private const string TrayIconResourceName = "Gamma_Pro.WinForms.Resources.TrayIcon.ico";
        private const uint IconResourceVersion = 0x00030000;
        private static readonly IntPtr IconSmall = IntPtr.Zero;
        private static readonly IntPtr IconBig = new IntPtr(1);
        private static readonly IntPtr IconSmall2 = new IntPtr(2);

        public static Icon CreateAppIcon()
        {
            return LoadIcon(AppIconResourceName, SystemInformation.IconSize);
        }

        public static Icon CreateAppIcon(int dpi)
        {
            return LoadIcon(AppIconResourceName, GetIconSize(dpi, false));
        }

        public static Icon CreateAppTitleIcon()
        {
            return LoadIcon(AppIconResourceName, SystemInformation.SmallIconSize);
        }

        public static Icon CreateAppTitleIcon(int dpi)
        {
            return LoadIcon(AppIconResourceName, GetIconSize(dpi, true));
        }

        public static Icon CreateTrayIcon()
        {
            return LoadIcon(TrayIconResourceName, SystemInformation.SmallIconSize);
        }

        public static Icon CreateTrayIcon(int dpi)
        {
            return LoadIcon(TrayIconResourceName, GetIconSize(dpi, true));
        }

        public static void ApplyWindowIcons(Form form, Icon largeIcon, Icon smallIcon)
        {
            if (form == null)
            {
                throw new ArgumentNullException("form");
            }

            if (largeIcon == null)
            {
                throw new ArgumentNullException("largeIcon");
            }

            if (smallIcon == null)
            {
                throw new ArgumentNullException("smallIcon");
            }

            if (form.IsHandleCreated)
            {
                SetWindowIcons(form, largeIcon, smallIcon);
            }
        }

        private static void SetWindowIcons(Form form, Icon largeIcon, Icon smallIcon)
        {
            NativeMethods.SendMessage(form.Handle, WmSetIcon, IconBig, largeIcon.Handle);
            SetTitleIcon(form, smallIcon);
        }

        private static void SetTitleIcon(Form form, Icon titleIcon)
        {
            NativeMethods.SendMessage(form.Handle, WmSetIcon, IconSmall, titleIcon.Handle);
            NativeMethods.SendMessage(form.Handle, WmSetIcon, IconSmall2, titleIcon.Handle);
        }

        private static Icon LoadIcon(string resourceName, Size requestedSize)
        {
            var assembly = Assembly.GetExecutingAssembly();

            using (var stream = assembly.GetManifestResourceStream(resourceName))
            {
                if (stream == null)
                {
                    throw new InvalidOperationException("Missing embedded icon resource: " + resourceName);
                }

                var frames = ReadIconFrames(ReadAllBytes(stream), resourceName);
                var frame = SelectIconFrame(frames, requestedSize);
                return CreateIcon(frame, requestedSize, resourceName);
            }
        }

        private static byte[] ReadAllBytes(Stream stream)
        {
            using (var memoryStream = new MemoryStream())
            {
                stream.CopyTo(memoryStream);
                return memoryStream.ToArray();
            }
        }

        private static IList<IconFrame> ReadIconFrames(byte[] iconBytes, string resourceName)
        {
            if (iconBytes.Length < 6)
            {
                throw new InvalidDataException("Embedded icon resource is too small: " + resourceName);
            }

            var reserved = BitConverter.ToUInt16(iconBytes, 0);
            var type = BitConverter.ToUInt16(iconBytes, 2);
            var count = BitConverter.ToUInt16(iconBytes, 4);
            if (reserved != 0 || type != 1 || count == 0)
            {
                throw new InvalidDataException("Embedded icon resource is not a valid ICO: " + resourceName);
            }

            var frames = new List<IconFrame>(count);
            var directoryOffset = 6;
            for (var i = 0; i < count; i++)
            {
                if (directoryOffset + 16 > iconBytes.Length)
                {
                    throw new InvalidDataException("Embedded icon resource has a truncated ICO directory: " + resourceName);
                }

                var width = iconBytes[directoryOffset] == 0 ? 256 : iconBytes[directoryOffset];
                var height = iconBytes[directoryOffset + 1] == 0 ? 256 : iconBytes[directoryOffset + 1];
                var bitCount = BitConverter.ToUInt16(iconBytes, directoryOffset + 6);
                var imageSize = BitConverter.ToUInt32(iconBytes, directoryOffset + 8);
                var imageOffset = BitConverter.ToUInt32(iconBytes, directoryOffset + 12);

                if (imageSize == 0 || imageOffset > int.MaxValue || imageSize > int.MaxValue || (long)imageOffset + imageSize > iconBytes.Length)
                {
                    throw new InvalidDataException("Embedded icon resource has invalid frame bounds: " + resourceName);
                }

                var dataSize = (int)imageSize;
                var dataOffset = (int)imageOffset;
                var data = new byte[dataSize];
                Buffer.BlockCopy(iconBytes, dataOffset, data, 0, dataSize);
                frames.Add(new IconFrame(width, height, bitCount, data));

                directoryOffset += 16;
            }

            return frames;
        }

        private static IconFrame SelectIconFrame(IList<IconFrame> frames, Size requestedSize)
        {
            var requestedWidth = Math.Max(1, requestedSize.Width);
            var requestedHeight = Math.Max(1, requestedSize.Height);

            IconFrame nearestLarger = null;
            IconFrame nearestSmaller = null;
            long nearestLargerScore = long.MaxValue;
            long nearestSmallerScore = long.MaxValue;

            foreach (var frame in frames)
            {
                if (frame.Width == requestedWidth && frame.Height == requestedHeight)
                {
                    return frame;
                }

                var score = GetFrameScore(frame, requestedWidth, requestedHeight);
                if (frame.Width >= requestedWidth && frame.Height >= requestedHeight)
                {
                    if (score < nearestLargerScore || score == nearestLargerScore && IsSharperTie(frame, nearestLarger))
                    {
                        nearestLarger = frame;
                        nearestLargerScore = score;
                    }
                }
                else if (score < nearestSmallerScore || score == nearestSmallerScore && IsSharperTie(frame, nearestSmaller))
                {
                    nearestSmaller = frame;
                    nearestSmallerScore = score;
                }
            }

            return nearestLarger ?? nearestSmaller ?? frames[0];
        }

        private static long GetFrameScore(IconFrame frame, int requestedWidth, int requestedHeight)
        {
            var widthDelta = frame.Width - requestedWidth;
            var heightDelta = frame.Height - requestedHeight;
            return (long)widthDelta * widthDelta + (long)heightDelta * heightDelta;
        }

        private static bool IsSharperTie(IconFrame candidate, IconFrame current)
        {
            if (current == null)
            {
                return true;
            }

            var candidateArea = candidate.Width * candidate.Height;
            var currentArea = current.Width * current.Height;
            if (candidateArea != currentArea)
            {
                return candidateArea > currentArea;
            }

            return candidate.BitCount > current.BitCount;
        }

        private static Icon CreateIcon(IconFrame frame, Size requestedSize, string resourceName)
        {
            var desiredWidth = requestedSize.Width > 0 ? requestedSize.Width : frame.Width;
            var desiredHeight = requestedSize.Height > 0 ? requestedSize.Height : frame.Height;
            var handle = NativeMethods.CreateIconFromResourceEx(
                frame.Data,
                (uint)frame.Data.Length,
                true,
                IconResourceVersion,
                desiredWidth,
                desiredHeight,
                0);

            if (handle == IntPtr.Zero)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Unable to create icon from embedded resource: " + resourceName);
            }

            var icon = Icon.FromHandle(handle);
            try
            {
                return (Icon)icon.Clone();
            }
            finally
            {
                icon.Dispose();
                NativeMethods.DestroyIcon(handle);
            }
        }

        private static Size GetIconSize(int dpi, bool small)
        {
            var size = TryGetSystemIconSizeForDpi(dpi, small);
            if (!size.IsEmpty)
            {
                return size;
            }

            var logicalSize = small ? new Size(16, 16) : new Size(32, 32);
            return DpiHelper.Scale(logicalSize, dpi);
        }

        private static Size TryGetSystemIconSizeForDpi(int dpi, bool small)
        {
            if (dpi <= 0)
            {
                return Size.Empty;
            }

            try
            {
                var widthMetric = small ? SmCxSmallIcon : SmCxIcon;
                var heightMetric = small ? SmCySmallIcon : SmCyIcon;
                var width = NativeMethods.GetSystemMetricsForDpi(widthMetric, (uint)dpi);
                var height = NativeMethods.GetSystemMetricsForDpi(heightMetric, (uint)dpi);
                return width > 0 && height > 0 ? new Size(width, height) : Size.Empty;
            }
            catch (EntryPointNotFoundException)
            {
                return Size.Empty;
            }
        }

        private sealed class IconFrame
        {
            public IconFrame(int width, int height, int bitCount, byte[] data)
            {
                Width = width;
                Height = height;
                BitCount = bitCount;
                Data = data;
            }

            public int Width { get; }

            public int Height { get; }

            public int BitCount { get; }

            public byte[] Data { get; }
        }
    }
}
