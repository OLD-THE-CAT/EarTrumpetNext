using EarTrumpet.Interop.Helpers;
using EarTrumpet.UI.Helpers;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows.Input;

namespace EarTrumpet.UI.ViewModels;

/// <summary>
///     The first-run welcome window (WelcomeWindow): a gallery of what EarTrumpet Next looks like and can do. The
///     pictures are screenshots of demo devices and apps (see DataModel\Audio\Demo), one set per language, in
///     Assets\Welcome\<language>\<slide>.jpg.
/// </summary>
internal class WelcomeViewModel : BindableBase
{
    public class Slide : BindableBase
    {
        public string Title { get; init; }
        public string Text { get; init; }
        public Uri Image { get; init; }
        public string AccessibleName => $"{Title}. {Text}";

        private bool _isSelected;
        public bool IsSelected
        {
            get => _isSelected;
            set
            {
                if (_isSelected != value)
                {
                    _isSelected = value;
                    RaisePropertyChanged(nameof(IsSelected));
                }
            }
        }
    }

    public string Title { get; } = Properties.Resources.WelcomeDialogHeaderText;
    public IReadOnlyList<Slide> Slides { get; }
    public ICommand NextCommand { get; }
    public ICommand PreviousCommand { get; }
    public ICommand SelectSlideCommand { get; }
    public ICommand LearnMore { get; }
    public ICommand OpenPrivacy { get; }

    private int _selectedIndex;

    public WelcomeViewModel()
    {
        var language = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ru" ? "ru" : "en";
        var texts = new[]
        {
            (Properties.Resources.WelcomeSlide1Title, Properties.Resources.WelcomeSlide1Text),
            (Properties.Resources.WelcomeSlide2Title, Properties.Resources.WelcomeSlide2Text),
            (Properties.Resources.WelcomeSlide3Title, Properties.Resources.WelcomeSlide3Text),
            (Properties.Resources.WelcomeSlide4Title, Properties.Resources.WelcomeSlide4Text),
            (Properties.Resources.WelcomeSlide5Title, Properties.Resources.WelcomeSlide5Text),
            (Properties.Resources.WelcomeSlide6Title, Properties.Resources.WelcomeSlide6Text),
        };
        Slides = texts.Select((t, i) => new Slide
        {
            Title = t.Item1,
            Text = t.Item2,
            Image = new Uri($"pack://application:,,,/EarTrumpet;component/Assets/Welcome/{language}/{i + 1}.jpg"),
        }).ToList();
        Slides[0].IsSelected = true;

        NextCommand = new RelayCommand(() => SelectedIndex++);
        PreviousCommand = new RelayCommand(() => SelectedIndex--);
        SelectSlideCommand = new RelayCommand<Slide>(slide => SelectedIndex = Slides.ToList().IndexOf(slide));
        LearnMore = new RelayCommand(() => ProcessHelper.StartNoThrow(App.RepositoryUrl));
        OpenPrivacy = new RelayCommand(() => ProcessHelper.StartNoThrow($"{App.RepositoryUrl}/blob/main/PRIVACY.md"));
    }

    // Wraps around both ways.
    public int SelectedIndex
    {
        get => _selectedIndex;
        set
        {
            var index = ((value % Slides.Count) + Slides.Count) % Slides.Count;
            if (index != _selectedIndex)
            {
                Slides[_selectedIndex].IsSelected = false;
                _selectedIndex = index;
                Slides[_selectedIndex].IsSelected = true;
                RaisePropertyChanged(nameof(SelectedIndex));
                RaisePropertyChanged(nameof(CurrentSlide));
            }
        }
    }

    public Slide CurrentSlide => Slides[_selectedIndex];
}
