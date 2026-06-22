using Gamma_Pro.WinForms.Services;
using Gamma_Pro.WinForms.Models;
using System;
using System.Collections.Specialized;
using System.Configuration;
using System.Diagnostics;
using System.Threading;
using System.Windows.Forms;

namespace Gamma_Pro.WinForms
{
    internal static class Program
    {
        private const string SingleInstanceMutexName = "Local\\Gamma_Pro.WinForms.SingleInstance";
        private const string SingleInstanceEventName = "Local\\Gamma_Pro.WinForms.Activate";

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
                    ConfigureHighDpi();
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
                        var localizationService = new LocalizationService(AppConfig.DetectSystemLanguage());
                        var message = localizationService.LocalizeKnownMessage(ex.Message);
                        if (localizationService.Language != AppConfig.LanguageEnglish
                            && string.Equals(message, ex.Message, StringComparison.Ordinal))
                        {
                            message = localizationService.Text("ConfigErrorMessage");
                        }

                        MessageBox.Show(
                            message,
                            localizationService.Text("ConfigErrorTitle"),
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Error);
                    }
                }
            }
        }

        private static void ConfigureHighDpi()
        {
            try
            {
                var section = ConfigurationManager.GetSection("System.Windows.Forms.ApplicationConfigurationSection") as NameValueCollection;
                if (section != null)
                {
                    section["DpiAwareness"] = "PerMonitorV2";
                }
                else
                {
                    WriteDebugMessage("Windows Forms application configuration section was not available.");
                }
            }
            catch (ConfigurationException ex)
            {
                WriteDebugMessage("Unable to configure Windows Forms high DPI mode: " + ex.Message);
            }
            catch (NotSupportedException ex)
            {
                WriteDebugMessage("Unable to update Windows Forms high DPI mode: " + ex.Message);
            }
        }

        [Conditional("DEBUG")]
        private static void WriteDebugMessage(string message)
        {
            Debug.WriteLine(message);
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
