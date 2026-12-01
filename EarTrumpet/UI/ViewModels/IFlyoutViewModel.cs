using EarTrumpet.UI.Helpers;
using System;
using System.Windows.Input;

namespace EarTrumpet.UI.ViewModels;

public interface IFlyoutViewModel
{
    FlyoutViewState State { get; }
    bool IsExpandingOrCollapsing { get; }
    InputType LastInput { get; }

    // Playback devices and microphones side by side, so the window is two columns wide.
    bool IsSplitLayout { get; }

    event EventHandler<object> StateChanged;
    event EventHandler<object> WindowSizeInvalidated;

    void ChangeState(FlyoutViewState state);
    void UpdateWindowPos(double top, double left, double height, double width);
}