using EarTrumpet.UI.Helpers;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows.Input;

namespace EarTrumpet.UI.ViewModels;

public class EarTrumpetAppearanceSettingsPageViewModel : SettingsPageViewModel
{
    private readonly AppSettings _settings;

    // The settings page shows these as drop-down lists; the order matches the enums.
    public IReadOnlyList<string> AppThemeOptions { get; } =
    [
        Properties.Resources.SettingsAppThemeSystem,
        Properties.Resources.SettingsAppThemeLight,
        Properties.Resources.SettingsAppThemeDark,
    ];

    public int AppThemeIndex
    {
        get => (int)_settings.AppTheme;
        set
        {
            if (value >= 0 && (int)_settings.AppTheme != value)
            {
                _settings.AppTheme = (AppTheme)value;
                RaisePropertyChanged(nameof(AppThemeIndex));
            }
        }
    }

    // "Same as Windows" first, then every language by its own name, in the alphabetical order of the interface language
    // (AppLanguages).
    private static readonly string[] s_languageCodes =
        [AppLanguages.Auto, .. AppLanguages.All.OrderBy(AppLanguages.DisplayName, StringComparer.Create(CultureInfo.CurrentUICulture, ignoreCase: true))];

    // A choice of the language list: the language's own name and its code for the frame before it ("DE"; the language
    // part of the code, so Portuguese and Chinese show "PT" and "ZH" twice, told apart by the name). "Same as Windows"
    // has no code: it shows a globe.
    public class LanguageOption
    {
        public string Name { get; init; }
        public string Code { get; init; }
        public override string ToString() => Name; // the name a screen reader says
    }

    public IReadOnlyList<LanguageOption> LanguageOptions { get; } =
    [
        .. s_languageCodes.Select(code => code == AppLanguages.Auto
            ? new LanguageOption { Name = Properties.Resources.SettingsLanguageAuto }
            : new LanguageOption { Name = ListName(code), Code = code.Split('-')[0].ToUpperInvariant() }),
    ];

    // In a right-to-left interface (Arabic, Hebrew) a left-to-right name ending in a bracket shows it on the wrong side,
    // "(Bosanski (latinica": the left-to-right mark after the name keeps the bracket in place.
    private static string ListName(string code) =>
        CultureInfo.CurrentUICulture.TextInfo.IsRightToLeft && !CultureInfo.GetCultureInfo(code).TextInfo.IsRightToLeft
            ? AppLanguages.DisplayName(code) + "\u200E"
            : AppLanguages.DisplayName(code);

    public int LanguageIndex
    {
        get => Math.Max(0, Array.IndexOf(s_languageCodes, _settings.Language));
        set
        {
            if (value >= 0 && value < s_languageCodes.Length && _settings.Language != s_languageCodes[value])
            {
                _settings.Language = s_languageCodes[value];
                RaisePropertyChanged(nameof(LanguageIndex));
                RaisePropertyChanged(nameof(IsRestartNeeded));
            }
        }
    }

    // The language is picked at startup: a different choice shows the "restart" note and button.
    public bool IsRestartNeeded => _settings.Language != App.LanguageAtStartup;
    public ICommand RestartCommand { get; } = new RelayCommand(App.Restart);

    public IReadOnlyList<string> VisualStyleOptions { get; } =
    [
        Properties.Resources.SettingsVisualStyleClassic,
        Properties.Resources.SettingsVisualStyleModern,
    ];

    public IReadOnlyList<string> LayoutDensityOptions { get; } =
    [
        Properties.Resources.SettingsLayoutDensityStandard,
        Properties.Resources.SettingsLayoutDensityCompact,
        Properties.Resources.SettingsLayoutDensityVeryCompact,
    ];

    public IReadOnlyList<string> WindowBackdropOptions { get; } =
    [
        Properties.Resources.SettingsWindowBackdropNone,
        Properties.Resources.SettingsWindowBackdropMica,
        Properties.Resources.SettingsWindowBackdropMicaAlt,
        Properties.Resources.SettingsWindowBackdropAcrylic,
    ];

    public int VisualStyleIndex
    {
        get => (int)_settings.VisualStyle;
        set
        {
            if (value >= 0 && (int)_settings.VisualStyle != value)
            {
                _settings.VisualStyle = (VisualStyle)value;
                RaisePropertyChanged(nameof(VisualStyleIndex));
                RaisePropertyChanged(nameof(IsModernStyle));
            }
        }
    }

    public bool IsModernStyle => _settings.VisualStyle == VisualStyle.Modern;

    public int LayoutDensityIndex
    {
        get => (int)_settings.LayoutDensity;
        set
        {
            if (value >= 0 && (int)_settings.LayoutDensity != value)
            {
                _settings.LayoutDensity = (LayoutDensity)value;
                RaisePropertyChanged(nameof(LayoutDensityIndex));
            }
        }
    }

    public int WindowBackdropIndex
    {
        get => (int)_settings.WindowBackdrop;
        set
        {
            if (value >= 0 && (int)_settings.WindowBackdrop != value)
            {
                _settings.WindowBackdrop = (WindowBackdrop)value;
                RaisePropertyChanged(nameof(WindowBackdropIndex));
            }
        }
    }

    // Mica and Acrylic need Windows 11 22H2; older systems always get the solid background.
    public bool IsWindowBackdropSupported => WindowBackdropHelper.IsSupported;

    public bool ShowSliderThumbRing
    {
        get => _settings.ShowSliderThumbRing;
        set
        {
            if (_settings.ShowSliderThumbRing != value)
            {
                _settings.ShowSliderThumbRing = value;
                RaisePropertyChanged(nameof(ShowSliderThumbRing));
            }
        }
    }

    // In the order of the SliderHoverStyle enum.
    public IReadOnlyList<string> SliderHoverStyleOptions { get; } =
    [
        Properties.Resources.SettingsSliderHoverStyleThickRail,
        Properties.Resources.SettingsSliderHoverStyleHighlight,
        Properties.Resources.SettingsSliderHoverStyleAccentRail,
        Properties.Resources.SettingsSliderHoverStyleDot,
    ];

    public int SliderHoverStyleIndex
    {
        get => (int)_settings.SliderHoverStyle;
        set
        {
            if (value >= 0 && (int)_settings.SliderHoverStyle != value)
            {
                _settings.SliderHoverStyle = (SliderHoverStyle)value;
                RaisePropertyChanged(nameof(SliderHoverStyleIndex));
            }
        }
    }

    public bool ColorMutedSliders
    {
        get => _settings.ColorMutedSliders;
        set
        {
            if (_settings.ColorMutedSliders != value)
            {
                _settings.ColorMutedSliders = value;
                RaisePropertyChanged(nameof(ColorMutedSliders));
            }
        }
    }

    // A choice of the tray icon list: its name and a preview, either a monochrome Glyph (drawn in the text color)
    // or a colored Image.
    public class TrayIconOption
    {
        public string Name { get; init; }
        public System.Windows.Media.Geometry Glyph { get; init; }
        public System.Windows.Media.ImageSource Image { get; init; }
        public override string ToString() => Name; // the name a screen reader says
    }

    // In the order of the TrayIconStyle enum. Replaces the former "Use the legacy EarTrumpet icon" switch.
    public IReadOnlyList<TrayIconOption> TrayIconOptions { get; } =
    [
        new() { Name = Properties.Resources.SettingsTrayIconSystem, Glyph = Find<System.Windows.Media.Geometry>("TrayIcon.Outline.Speaker2_16") },
        new() { Name = Properties.Resources.SettingsTrayIconFilledSpeaker, Glyph = Find<System.Windows.Media.Geometry>("TrayIcon.Speaker2_16") },
        new() { Name = Properties.Resources.SettingsTrayIconByDeviceType, Glyph = Find<System.Windows.Media.Geometry>("TrayIcon.Outline.Headphones_16") },
        new() { Name = Properties.Resources.SettingsTrayIconHeadphonesWave, Glyph = Find<System.Windows.Media.Geometry>("TrayIcon.HeadphonesWave_16") },
        new() { Name = Properties.Resources.SettingsTrayIconSoundWave, Glyph = Find<System.Windows.Media.Geometry>("TrayIcon.SoundWave_16") },
        new() { Name = Properties.Resources.SettingsTrayIconHeadphones, Image = Find<System.Windows.Media.ImageSource>("TrayIcon.Headphones_20") },
        new() { Name = Properties.Resources.SettingsTrayIconMegaphone, Image = Find<System.Windows.Media.ImageSource>("TrayIcon.Megaphone_20") },
        new() { Name = Properties.Resources.SettingsTrayIconSliders, Image = Find<System.Windows.Media.ImageSource>("TrayIcon.Sliders_20") },
        new() { Name = Properties.Resources.SettingsTrayIconLegacy, Glyph = Find<System.Windows.Media.Geometry>("TrayIcon.LegacyPreview") },
    ];

    private static T Find<T>(string key) where T : class => System.Windows.Application.Current?.TryFindResource(key) as T;

    public int TrayIconIndex
    {
        get => (int)_settings.TrayIconStyle;
        set
        {
            if (value >= 0 && (int)_settings.TrayIconStyle != value)
            {
                _settings.TrayIconStyle = (TrayIconStyle)value;
                RaisePropertyChanged(nameof(TrayIconIndex));
            }
        }
    }

    public EarTrumpetAppearanceSettingsPageViewModel(AppSettings settings) : base(null)
    {
        _settings = settings;
        Title = Properties.Resources.AppearanceSettingsPageText;
        Glyph = "\xE771";

        SearchTerms =
        [
            new(Properties.Resources.SettingsAppThemeText, $"{Properties.Resources.SettingsAppThemeDescription} {string.Join(" ", AppThemeOptions)}"),
            new(Properties.Resources.SettingsLanguageText, $"{Properties.Resources.SettingsLanguageDescription} {string.Join(" ", LanguageOptions.Select(o => o.Name))} Language Язык"),
            new(Properties.Resources.SettingsVisualStyleText, $"{Properties.Resources.SettingsVisualStyleDescription} {string.Join(" ", VisualStyleOptions)}"),
            new(Properties.Resources.SettingsSliderThumbRing),
            new(Properties.Resources.SettingsSliderHoverStyleText, $"{Properties.Resources.SettingsSliderHoverStyleDescription} {string.Join(" ", SliderHoverStyleOptions)}"),
            new(Properties.Resources.SettingsColorMutedSlidersText, Properties.Resources.SettingsColorMutedSlidersDescription),
            new(Properties.Resources.SettingsLayoutDensityText, $"{Properties.Resources.SettingsLayoutDensityDescription} {string.Join(" ", LayoutDensityOptions)}"),
            new(Properties.Resources.SettingsWindowBackdropText, $"{Properties.Resources.SettingsWindowBackdropDescription} {string.Join(" ", WindowBackdropOptions)}"),
            new(Properties.Resources.SettingsTrayIconText, $"{Properties.Resources.SettingsTrayIconDescription} {Properties.Resources.SettingsUseLegacyEarTrumpetIcon} {string.Join(" ", System.Linq.Enumerable.Select(TrayIconOptions, o => o.Name))}"),
        ];
    }
}
