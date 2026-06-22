using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using System.Windows.Forms;

namespace GammaPro.WinForms.Models
{
    [DataContract]
    internal sealed class HotkeyBinding
    {
        private static readonly string[] ModifierOrder = { "Ctrl", "Alt", "Shift", "Win" };

        public HotkeyBinding()
        {
            Modifiers = new List<string>();
        }

        [DataMember(Name = "modifiers", Order = 1)]
        public List<string> Modifiers { get; set; }

        [DataMember(Name = "key", Order = 2)]
        public string Key { get; set; }

        public HotkeyBinding Clone()
        {
            return new HotkeyBinding
            {
                Modifiers = Modifiers == null ? new List<string>() : new List<string>(Modifiers),
                Key = Key
            };
        }

        public string ToDisplayString()
        {
            var normalized = NormalizeForDisplay(this);
            if (normalized == null)
            {
                return string.Empty;
            }

            var parts = new List<string>(normalized.Modifiers);
            parts.Add(FormatKeyForDisplay(normalized.Key));
            return string.Join("+", parts.ToArray());
        }

        public string GetSignature()
        {
            var normalized = NormalizeForDisplay(this);
            if (normalized == null)
            {
                return string.Empty;
            }

            return string.Join("+", normalized.Modifiers.ToArray()) + "+" + normalized.Key.ToUpperInvariant();
        }

        public uint GetNativeModifiers()
        {
            var normalized = NormalizeForDisplay(this);
            if (normalized == null)
            {
                return 0;
            }

            uint value = 0;
            foreach (var modifier in normalized.Modifiers)
            {
                switch (modifier)
                {
                    case "Alt":
                        value |= 0x0001;
                        break;
                    case "Ctrl":
                        value |= 0x0002;
                        break;
                    case "Shift":
                        value |= 0x0004;
                        break;
                    case "Win":
                        value |= 0x0008;
                        break;
                }
            }

            return value;
        }

        public uint GetNativeKey()
        {
            Keys key;
            return TryParseKey(Key, out key) ? (uint)(key & Keys.KeyCode) : 0;
        }

        public static HotkeyBinding FromKeyEvent(Keys keyCode, bool control, bool alt, bool shift)
        {
            var modifiers = new List<string>();
            if (control)
            {
                modifiers.Add("Ctrl");
            }

            if (alt)
            {
                modifiers.Add("Alt");
            }

            if (shift)
            {
                modifiers.Add("Shift");
            }

            return new HotkeyBinding
            {
                Modifiers = modifiers,
                Key = (keyCode & Keys.KeyCode).ToString()
            };
        }

        public static bool AreEquivalent(HotkeyBinding first, HotkeyBinding second)
        {
            if (first == null && second == null)
            {
                return true;
            }

            if (first == null || second == null)
            {
                return false;
            }

            HotkeyBinding normalizedFirst;
            HotkeyBinding normalizedSecond;
            string error;
            if (!TryNormalize(first, out normalizedFirst, out error) || !TryNormalize(second, out normalizedSecond, out error))
            {
                return false;
            }

            return string.Equals(normalizedFirst.GetSignature(), normalizedSecond.GetSignature(), StringComparison.OrdinalIgnoreCase);
        }

        public static bool TryNormalize(HotkeyBinding binding, out HotkeyBinding normalized, out string errorMessage)
        {
            normalized = null;
            errorMessage = string.Empty;

            if (binding == null)
            {
                return true;
            }

            Keys key;
            if (string.IsNullOrWhiteSpace(binding.Key) || !TryParseKey(binding.Key.Trim(), out key))
            {
                errorMessage = "Hotkey key must be a Windows virtual-key name.";
                return false;
            }

            key &= Keys.KeyCode;
            if (IsModifierOnlyKey(key))
            {
                errorMessage = "Hotkey must include one non-modifier key.";
                return false;
            }

            var modifiers = NormalizeModifiers(binding.Modifiers, out errorMessage);
            if (modifiers == null)
            {
                return false;
            }

            if (modifiers.Count == 0 && !IsFunctionKey(key))
            {
                errorMessage = "Hotkeys without modifiers are allowed only for F1 through F24.";
                return false;
            }

            if (IsCommonEditingShortcut(modifiers, key))
            {
                errorMessage = "Common editing shortcuts cannot be assigned as profile hotkeys.";
                return false;
            }

            normalized = new HotkeyBinding
            {
                Modifiers = modifiers,
                Key = key.ToString()
            };
            return true;
        }

        private static HotkeyBinding NormalizeForDisplay(HotkeyBinding binding)
        {
            HotkeyBinding normalized;
            string error;
            return TryNormalize(binding, out normalized, out error) ? normalized : null;
        }

        private static List<string> NormalizeModifiers(IEnumerable<string> modifiers, out string errorMessage)
        {
            errorMessage = string.Empty;
            var selected = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (modifiers != null)
            {
                foreach (var modifier in modifiers)
                {
                    if (string.IsNullOrWhiteSpace(modifier))
                    {
                        continue;
                    }

                    var normalized = NormalizeModifier(modifier.Trim());
                    if (normalized == null)
                    {
                        errorMessage = "Hotkey modifier must be Ctrl, Alt, Shift, or Win.";
                        return null;
                    }

                    selected.Add(normalized);
                }
            }

            var ordered = new List<string>();
            foreach (var modifier in ModifierOrder)
            {
                if (selected.Contains(modifier))
                {
                    ordered.Add(modifier);
                }
            }

            return ordered;
        }

        private static string NormalizeModifier(string modifier)
        {
            foreach (var knownModifier in ModifierOrder)
            {
                if (string.Equals(modifier, knownModifier, StringComparison.OrdinalIgnoreCase))
                {
                    return knownModifier;
                }
            }

            return null;
        }

        private static bool TryParseKey(string value, out Keys key)
        {
            return Enum.TryParse(value, true, out key);
        }

        private static bool IsModifierOnlyKey(Keys key)
        {
            return key == Keys.Control
                || key == Keys.ControlKey
                || key == Keys.LControlKey
                || key == Keys.RControlKey
                || key == Keys.Shift
                || key == Keys.ShiftKey
                || key == Keys.LShiftKey
                || key == Keys.RShiftKey
                || key == Keys.Menu
                || key == Keys.Alt
                || key == Keys.LMenu
                || key == Keys.RMenu
                || key == Keys.LWin
                || key == Keys.RWin;
        }

        private static bool IsFunctionKey(Keys key)
        {
            return key >= Keys.F1 && key <= Keys.F24;
        }

        private static bool IsCommonEditingShortcut(IList<string> modifiers, Keys key)
        {
            if (!modifiers.Contains("Ctrl") || modifiers.Contains("Alt") || modifiers.Contains("Win"))
            {
                return false;
            }

            return key == Keys.C
                || key == Keys.V
                || key == Keys.X
                || key == Keys.Z
                || key == Keys.A
                || key == Keys.S;
        }

        private static string FormatKeyForDisplay(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                return string.Empty;
            }

            if (key.Length == 2 && key[0] == 'D' && char.IsDigit(key[1]))
            {
                return key[1].ToString();
            }

            return key;
        }
    }
}
