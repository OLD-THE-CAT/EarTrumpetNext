using System;
using System.Globalization;
using System.Linq;

namespace EarTrumpet;

/// <summary>
///     The languages of EarTrumpet Next's windows and menus: English (built in) and every translation in Properties
///     (Resources.&lt;code&gt;.resx; the original's 32 and Russian). Settings > Appearance > Language picks one or "Auto":
///     the language of Windows when there is a translation for it, English otherwise. Picked once at startup
///     (App's static constructor), so changing it takes a restart.
/// </summary>
public static class AppLanguages
{
    public const string Auto = "Auto";
    public const string English = "en-US";

    // The codes of the translation files, as their file names spell them.
    public static readonly string[] All =
    [
        English, "af-ZA", "ar-SA", "bs-latn-ba", "ca-ES", "cs-CZ", "da-DK", "de-DE", "el-GR", "es-ES", "fi-FI", "fr-FR",
        "he-IL", "hr-HR", "hu-HU", "it-IT", "ja-JP", "ko-KR", "nl-NL", "no-NO", "pl-PL", "pt-BR", "pt-PT", "ro-RO", "ru-RU",
        "sl-SI", "sv-SE", "ta-IN", "th-TH", "tr-TR", "uk-UA", "vi-VN", "zh-CN", "zh-TW",
    ];

    // The setting as stored: Auto, a code from All, or the names of the two-language versions (Russian, English).
    public static string Normalize(string stored) => stored switch
    {
        null or "" => Auto,
        "Russian" => "ru-RU",
        "English" => English,
        _ when string.Equals(stored, Auto, StringComparison.OrdinalIgnoreCase) => Auto,
        _ => All.FirstOrDefault(code => string.Equals(code, stored, StringComparison.OrdinalIgnoreCase)) ?? Auto,
    };

    // The language to use: the setting (or a culture name, e.g. EARTRUMPET_LANGUAGE=de) matched to a translation;
    // Auto takes the Windows display language. No translation for it: English.
    public static string Resolve(string requested, CultureInfo windows)
    {
        if (string.IsNullOrEmpty(requested) || string.Equals(requested, Auto, StringComparison.OrdinalIgnoreCase))
        {
            requested = windows.Name;
        }
        return Match(requested) ?? English;
    }

    // A culture name to the translation for it: the same name; else the variant used for the language (Chinese:
    // simplified or traditional by script and region, Norwegian Bokmål and Nynorsk, Portuguese: Portugal or Brazil,
    // Bosnian); else any translation of the language (de-AT → de-DE).
    private static string Match(string name)
    {
        var exact = All.FirstOrDefault(code => string.Equals(code, name, StringComparison.OrdinalIgnoreCase));
        if (exact != null)
        {
            return exact;
        }

        var lower = name.ToLowerInvariant();
        var language = lower.Split('-')[0];
        switch (language)
        {
            case "zh":
                return lower.Contains("hant") || lower.EndsWith("-tw") || lower.EndsWith("-hk") || lower.EndsWith("-mo") ? "zh-TW" : "zh-CN";
            case "nb":
            case "nn":
            case "no":
                return "no-NO";
            case "pt":
                return lower.EndsWith("-pt") ? "pt-PT" : "pt-BR";
            case "bs":
                return "bs-latn-ba";
        }
        return All.FirstOrDefault(code => code.Split('-')[0].Equals(language, StringComparison.OrdinalIgnoreCase));
    }

    // The language's own name for the list in Settings: "Deutsch", "日本語", "中文(简体)". The name of its parent culture
    // (the language, or the language and script), unless two translations share it: then with the country
    // ("Português (Brasil)", "Português (Portugal)").
    public static string DisplayName(string code)
    {
        try
        {
            var culture = CultureInfo.GetCultureInfo(code);
            var parent = ParentOf(culture);
            var shared = All.Count(other => ParentOf(CultureInfo.GetCultureInfo(other)).Name == parent.Name) > 1;
            var name = shared ? culture.NativeName : parent.NativeName;
            return name.Length > 0 ? char.ToUpper(name[0], culture) + name[1..] : code;
        }
        catch (CultureNotFoundException)
        {
            return code;
        }
    }

    private static CultureInfo ParentOf(CultureInfo culture) =>
        culture.Parent == null || culture.Parent.Equals(CultureInfo.InvariantCulture) ? culture : culture.Parent;
}
