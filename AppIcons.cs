using System;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using GammaPro.WinForms.Native;

namespace GammaPro.WinForms
{
    internal static class AppIcons
    {
        private const int WmSetIcon = 0x0080;
        private const string AppIconResourceName = "GammaPro.WinForms.Resources.AppIcon.ico";
        private const string TrayIconResourceName = "GammaPro.WinForms.Resources.TrayIcon.ico";
        private static readonly IntPtr IconSmall = IntPtr.Zero;
        private static readonly IntPtr IconSmall2 = new IntPtr(2);

        public static Icon CreateAppIcon()
        {
            return LoadIcon(AppIconResourceName, SystemInformation.IconSize);
        }

        public static Icon CreateAppTitleIcon()
        {
            return LoadIcon(AppIconResourceName, SystemInformation.SmallIconSize);
        }

        public static Icon CreateTrayIcon()
        {
            return LoadIcon(TrayIconResourceName, SystemInformation.SmallIconSize);
        }

        public static void ApplyTitleIcon(Form form, Icon titleIcon)
        {
            if (form == null)
            {
                throw new ArgumentNullException("form");
            }

            if (titleIcon == null)
            {
                throw new ArgumentNullException("titleIcon");
            }

            form.HandleCreated += delegate
            {
                SetTitleIcon(form, titleIcon);
            };

            if (form.IsHandleCreated)
            {
                SetTitleIcon(form, titleIcon);
            }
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

                using (var icon = new Icon(stream, requestedSize))
                {
                    return (Icon)icon.Clone();
                }
            }
        }
    }
}
