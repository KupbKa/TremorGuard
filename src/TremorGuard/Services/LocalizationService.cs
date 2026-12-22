using System;
using System.Collections.Generic;

namespace TremorGuard.Services
{
    internal static partial class LocalizationData
    {
        public static readonly IReadOnlyList<(string Code, string NativeName)> SupportedLanguages =
            new List<(string Code, string NativeName)>
            {
                ("en", "English"),
                ("ru", "Русский"),
                ("es", "Español"),
                ("zh-CN", "简体中文"),
                ("de", "Deutsch"),
                ("fr", "Français"),
                ("pt-BR", "Português (BR)"),
                ("ja", "日本語")
            };

        public static readonly Dictionary<string, Dictionary<string, string>> Dictionaries =
            new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase)
            {
                ["en"] = CreateEn(),
                ["ru"] = CreateRu(),
                ["es"] = CreateEs(),
                ["de"] = CreateDe(),
                ["fr"] = CreateFr(),
                ["pt-BR"] = CreatePtBr(),
                ["zh-CN"] = CreateZhCn(),
                ["ja"] = CreateJa()
            };
    }

    public static class LocalizationService
    {
        public static string CurrentLanguage { get; set; } = "en";

        public static IReadOnlyList<(string Code, string NativeName)> SupportedLanguages
            => LocalizationData.SupportedLanguages;

        public static string GetLanguageDisplayName(string code)
        {
            foreach (var item in LocalizationData.SupportedLanguages)
            {
                if (string.Equals(item.Code, code, StringComparison.OrdinalIgnoreCase))
                {
                    return item.NativeName;
                }
            }
            return "English";
        }

        public static string T(string key)
        {
            if (!string.IsNullOrWhiteSpace(CurrentLanguage) &&
                LocalizationData.Dictionaries.TryGetValue(CurrentLanguage, out var langDict) &&
                langDict.TryGetValue(key, out var localized))
            {
                return localized;
            }

            if (LocalizationData.Dictionaries["en"].TryGetValue(key, out var fallback))
            {
                return fallback;
            }

            return key;
        }

        public static string F(string key, params object[] args)
        {
            return string.Format(T(key), args);
        }
    }
}
