using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Gamma_Pro.WinForms.Models;
using Gamma_Pro.WinForms.Native;

namespace Gamma_Pro.WinForms.Services
{
    internal sealed class HotkeyManager : IDisposable
    {
        public const int WmHotkey = 0x0312;

        private readonly Form owner;
        private readonly LocalizationService localizationService;
        private readonly Dictionary<int, string> profileNamesById;
        private int nextId;
        private bool disposed;

        public HotkeyManager(Form owner, LocalizationService localizationService)
        {
            if (owner == null)
            {
                throw new ArgumentNullException("owner");
            }

            this.owner = owner;
            this.localizationService = localizationService ?? new LocalizationService(AppConfig.LanguageEnglish);
            profileNamesById = new Dictionary<int, string>();
            nextId = 1;
        }

        public void RegisterSavedHotkeys(IEnumerable<Profile> profiles, out IList<string> warnings)
        {
            RegisterSessionHotkeys(profiles, null, null, out warnings);
        }

        public bool TryRegisterSessionHotkeys(
            IEnumerable<Profile> profiles,
            string overrideProfileName,
            HotkeyBinding overrideHotkey,
            out string errorMessage)
        {
            IList<string> warnings;
            RegisterSessionHotkeys(profiles, overrideProfileName, overrideHotkey, out warnings);
            if (warnings.Count == 0)
            {
                errorMessage = string.Empty;
                return true;
            }

            errorMessage = warnings[0];
            return false;
        }

        public bool TryGetProfileName(Message message, out string profileName)
        {
            profileName = null;
            if (message.Msg != WmHotkey)
            {
                return false;
            }

            var id = message.WParam.ToInt32();
            return profileNamesById.TryGetValue(id, out profileName);
        }

        public void UnregisterAll()
        {
            foreach (var id in new List<int>(profileNamesById.Keys))
            {
                NativeMethods.UnregisterHotKey(owner.Handle, id);
            }

            profileNamesById.Clear();
            nextId = 1;
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            UnregisterAll();
        }

        private void RegisterSessionHotkeys(
            IEnumerable<Profile> profiles,
            string overrideProfileName,
            HotkeyBinding overrideHotkey,
            out IList<string> warnings)
        {
            warnings = new List<string>();
            UnregisterAll();

            if (profiles == null)
            {
                return;
            }

            var usedSignatures = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var profile in profiles)
            {
                if (profile == null)
                {
                    continue;
                }

                var hotkey = string.Equals(profile.Name, overrideProfileName, StringComparison.OrdinalIgnoreCase)
                    ? overrideHotkey
                    : profile.Hotkey;

                if (hotkey == null)
                {
                    continue;
                }

                HotkeyBinding normalized;
                string validationError;
                if (HotkeyBinding.IsReservedAppShortcut(hotkey))
                {
                    warnings.Add(profile.Name + ": " + localizationService.Text("ReservedAppShortcutHotkey"));
                    continue;
                }

                if (!HotkeyBinding.TryNormalize(hotkey, out normalized, out validationError))
                {
                    warnings.Add(profile.Name + ": " + localizationService.LocalizeKnownMessage(validationError));
                    continue;
                }

                var signature = normalized.GetSignature();
                if (usedSignatures.Contains(signature))
                {
                    warnings.Add(profile.Name + ": " + localizationService.Text("SavedHotkeyDuplicatesAnotherProfile"));
                    continue;
                }

                usedSignatures.Add(signature);

                var id = nextId++;
                if (!NativeMethods.RegisterHotKey(owner.Handle, id, normalized.GetNativeModifiers(), normalized.GetNativeKey()))
                {
                    warnings.Add(profile.Name + ": " + FormatWin32Error("RegisterHotKey"));
                    continue;
                }

                profileNamesById[id] = profile.Name;
            }
        }

        private string FormatWin32Error(string operation)
        {
            var errorCode = Marshal.GetLastWin32Error();
            if (errorCode == 0)
            {
                return localizationService.Format("RegisterHotkeyFailed", operation);
            }

            return localizationService.Format(
                "RegisterHotkeyFailedWithCode",
                operation,
                errorCode,
                new Win32Exception(errorCode).Message);
        }
    }
}
