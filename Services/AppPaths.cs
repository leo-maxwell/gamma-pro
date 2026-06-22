using System;
using System.IO;

namespace Gamma_Pro.WinForms.Services
{
    internal static class AppPaths
    {
        public const string ConfigFileName = "Gamma Pro.json";

        public static string ExecutableDirectory
        {
            get { return Path.GetFullPath(AppDomain.CurrentDomain.BaseDirectory); }
        }

        public static string ConfigFilePath
        {
            get { return Path.Combine(ExecutableDirectory, ConfigFileName); }
        }

        public static bool CanWriteExecutableDirectory(out string errorMessage)
        {
            errorMessage = string.Empty;
            var testPath = Path.Combine(
                ExecutableDirectory,
                ".gamma-pro-write-test-" + Guid.NewGuid().ToString("N") + ".tmp");

            try
            {
                using (new FileStream(testPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose))
                {
                }

                return true;
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
                return false;
            }
            finally
            {
                try
                {
                    if (File.Exists(testPath))
                    {
                        File.Delete(testPath);
                    }
                }
                catch
                {
                }
            }
        }
    }
}
