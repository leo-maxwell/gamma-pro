using GammaPro.WinForms.Services;
using System;
using System.Collections.Specialized;
using System.Configuration;
using System.Threading;
using System.Windows.Forms;

namespace GammaPro.WinForms
{
    internal static class Program
    {
        private const string SingleInstanceMutexName = "Local\\GammaPro.WinForms.SingleInstance";
        private const string SingleInstanceEventName = "Local\\GammaPro.WinForms.Activate";

        [STAThread]
        private static void Main()
        {
            bool createdNew;
            using (var mutex = new Mutex(true, SingleInstanceMutexName, out createdNew))
            {
                if (!createdNew)
                {
                    SignalExistingInstance();
                    return;
                }

                using (var activationEvent = new EventWaitHandle(false, EventResetMode.AutoReset, SingleInstanceEventName))
                {
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);

                    try
                    {
                        using (var mainForm = new MainForm(activationEvent))
                        {
                            Application.Run(mainForm);
                        }
                    }
                    catch (PortableConfigException ex)
                    {
                        MessageBox.Show(
                            ex.Message,
                            "Gamma Pro configuration error",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Error);
                    }
                }
            }
        }

        private static void SignalExistingInstance()
        {
            try
            {
                using (var activationEvent = EventWaitHandle.OpenExisting(SingleInstanceEventName))
                {
                    activationEvent.Set();
                }
            }
            catch
            {
            }
        }
    }
}
