using EarTrumpet.Interop.Helpers;
using EarTrumpet.UI.Helpers;
using System;
using System.Diagnostics;
using System.Windows.Input;

namespace EarTrumpet.UI.ViewModels;

internal class EarTrumpetAboutPageViewModel : SettingsPageViewModel
{
    public ICommand OpenDiagnosticsCommand { get; }
    public ICommand OpenAboutCommand { get; }
    public ICommand OpenFeedbackCommand { get; }
    public ICommand OpenPrivacyPolicyCommand { get; }
    public string AboutText { get; }

    // Author of this modified build, shown on the About page next to the original copyright.
    public const string ModificationAuthor = "OLD_THE_CAT";
    public string ModifiedByText { get; } = string.Format(Properties.Resources.AboutModifiedByText, ModificationAuthor);

    // For the About page's author badge (the logo with "Modified by" and the name on the right of the app card).
    public string ProductName => App.ProductName;
    public string ModificationAuthorName => ModificationAuthor;

    private readonly Action _openDiagnostics;

    public EarTrumpetAboutPageViewModel(Action openDiagnostics, AppSettings settings) : base(null)
    {
        _openDiagnostics = openDiagnostics;
        Glyph = "\xE946";
        Title = Properties.Resources.AboutTitle;
        // Major.minor.patch (3.0.0): the fourth part is only GitVersion's build counter.
        AboutText = $"{App.ProductName} {App.PackageVersion.ToString(Math.Min(3, App.PackageVersion.ToString().Split('.').Length))}";

        SearchTerms =
        [
            new(AboutText, $"{Properties.Resources.VersionText} {ModifiedByText}"),
            new(Properties.Resources.WebsiteText, "GitHub"),
            new(Properties.Resources.ContextMenuSendFeedback),
            new(Properties.Resources.PrivacyPolicyText),
            new(Properties.Resources.TroubleshootEarTrumpetText),
        ];

        OpenAboutCommand = new RelayCommand(OpenAbout);
        OpenDiagnosticsCommand = new RelayCommand(OpenDiagnostics);
        OpenFeedbackCommand = new RelayCommand(OpenGitHubIssueChooser);
        OpenPrivacyPolicyCommand = new RelayCommand(OpenPrivacyPolicy);
    }

    private void OpenDiagnostics()
    {
        if (Keyboard.IsKeyDown(Key.LeftShift) && Keyboard.IsKeyDown(Key.LeftCtrl))
        {
            Trace.WriteLine($"EarTrumpetAboutPageViewModel OpenDiagnostics - CRASH");
            throw new Exception("This is an intentional crash.");
        }

        _openDiagnostics.Invoke();
    }

    // EarTrumpet Next's own repository: its issues and privacy policy, not the original EarTrumpet's.
    private void OpenGitHubIssueChooser() => ProcessHelper.StartNoThrow($"{App.RepositoryUrl}/issues/new/choose");
    private void OpenAbout() => ProcessHelper.StartNoThrow(App.RepositoryUrl);
    private void OpenPrivacyPolicy() => ProcessHelper.StartNoThrow($"{App.RepositoryUrl}/blob/main/PRIVACY.md");
}
