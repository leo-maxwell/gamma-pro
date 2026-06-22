using System.Collections.Generic;
using GammaPro.WinForms.Models;

namespace GammaPro.WinForms.Services
{
    internal sealed class LocalizationService
    {
        private readonly Dictionary<string, Dictionary<string, string>> strings;

        public LocalizationService(string language)
        {
            strings = CreateStrings();
            Language = AppConfig.IsKnownLanguage(language) ? language : AppConfig.LanguageEnglish;
        }

        public string Language { get; private set; }

        public void SetLanguage(string language)
        {
            Language = AppConfig.IsKnownLanguage(language) ? language : AppConfig.LanguageEnglish;
        }

        public string Text(string key)
        {
            Dictionary<string, string> languageStrings;
            if (strings.TryGetValue(Language, out languageStrings) && languageStrings.ContainsKey(key))
            {
                return languageStrings[key];
            }

            languageStrings = strings[AppConfig.LanguageEnglish];
            return languageStrings.ContainsKey(key) ? languageStrings[key] : key;
        }

        private static Dictionary<string, Dictionary<string, string>> CreateStrings()
        {
            return new Dictionary<string, Dictionary<string, string>>
            {
                {
                    AppConfig.LanguageEnglish,
                    new Dictionary<string, string>
                    {
                        { "AppTitle", "Gamma Pro" },
                        { "ColorAdjustment", "Color Adjustment" },
                        { "Channels", "Channels" },
                        { "LutPreview", "LUT Preview" },
                        { "Gamma", "Gamma" },
                        { "Brightness", "Brightness" },
                        { "Contrast", "Contrast" },
                        { "Linked", "Linked" },
                        { "Red", "Red" },
                        { "Green", "Green" },
                        { "Blue", "Blue" },
                        { "Monitor", "Monitor" },
                        { "Display", "Display" },
                        { "Profiles", "Profiles" },
                        { "ColorProfile", "Color profile" },
                        { "Hotkey", "Hotkey" },
                        { "Unassigned", "Unassigned" },
                        { "Recording", "Recording" },
                        { "Save", "Save" },
                        { "SaveAs", "New" },
                        { "Delete", "Delete" },
                        { "Reset", "Reset" },
                        { "About", "About" },
                        { "Hide", "Hide" },
                        { "Exit", "Exit" },
                        { "Settings", "Settings" },
                        { "RestoreDefaults", "Restore defaults" },
                        { "Ready", "Ready" },
                        { "Debug", "Debug" },
                        { "English", "English" },
                        { "SimplifiedChinese", "简体中文" },
                        { "TraditionalChinese", "繁體中文" },
                        { "InvalidInputTitle", "Invalid input" },
                        { "HotkeyErrorTitle", "Hotkey error" },
                        { "ConfigErrorTitle", "Configuration error" }
                    }
                },
                {
                    AppConfig.LanguageSimplifiedChinese,
                    new Dictionary<string, string>
                    {
                        { "AppTitle", "Gamma Pro" },
                        { "ColorAdjustment", "颜色调整" },
                        { "Channels", "通道" },
                        { "LutPreview", "LUT 预览" },
                        { "Gamma", "伽马" },
                        { "Brightness", "亮度" },
                        { "Contrast", "对比度" },
                        { "Linked", "联动" },
                        { "Red", "红色" },
                        { "Green", "绿色" },
                        { "Blue", "蓝色" },
                        { "Monitor", "显示器" },
                        { "Display", "显示器" },
                        { "Profiles", "配置文件" },
                        { "ColorProfile", "颜色配置" },
                        { "Hotkey", "快捷键" },
                        { "Unassigned", "未分配" },
                        { "Recording", "录制中" },
                        { "Save", "保存" },
                        { "SaveAs", "新建" },
                        { "Delete", "删除" },
                        { "Reset", "重置" },
                        { "About", "关于" },
                        { "Hide", "隐藏" },
                        { "Exit", "退出" },
                        { "Settings", "设置" },
                        { "RestoreDefaults", "恢复默认" },
                        { "Ready", "就绪" },
                        { "Debug", "调试" },
                        { "English", "English" },
                        { "SimplifiedChinese", "简体中文" },
                        { "TraditionalChinese", "繁體中文" },
                        { "InvalidInputTitle", "输入无效" },
                        { "HotkeyErrorTitle", "快捷键错误" },
                        { "ConfigErrorTitle", "配置错误" }
                    }
                },
                {
                    AppConfig.LanguageTraditionalChinese,
                    new Dictionary<string, string>
                    {
                        { "AppTitle", "Gamma Pro" },
                        { "ColorAdjustment", "色彩調整" },
                        { "Channels", "通道" },
                        { "LutPreview", "LUT 預覽" },
                        { "Gamma", "伽瑪" },
                        { "Brightness", "亮度" },
                        { "Contrast", "對比度" },
                        { "Linked", "連動" },
                        { "Red", "紅色" },
                        { "Green", "綠色" },
                        { "Blue", "藍色" },
                        { "Monitor", "顯示器" },
                        { "Display", "顯示器" },
                        { "Profiles", "設定檔" },
                        { "ColorProfile", "色彩設定檔" },
                        { "Hotkey", "快捷鍵" },
                        { "Unassigned", "未指定" },
                        { "Recording", "錄製中" },
                        { "Save", "儲存" },
                        { "SaveAs", "新增" },
                        { "Delete", "刪除" },
                        { "Reset", "重設" },
                        { "About", "關於" },
                        { "Hide", "隱藏" },
                        { "Exit", "結束" },
                        { "Settings", "設定" },
                        { "RestoreDefaults", "還原預設" },
                        { "Ready", "就緒" },
                        { "Debug", "偵錯" },
                        { "English", "English" },
                        { "SimplifiedChinese", "简体中文" },
                        { "TraditionalChinese", "繁體中文" },
                        { "InvalidInputTitle", "輸入無效" },
                        { "HotkeyErrorTitle", "快捷鍵錯誤" },
                        { "ConfigErrorTitle", "設定錯誤" }
                    }
                }
            };
        }
    }
}
