using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Windows.Threading;

namespace EarTrumpet.UI.Helpers;

// Something with peak meters to refresh: reads the levels off the UI thread, then shows them on it.
internal interface IPeakMeterSource
{
    void UpdatePeakValuesBackground();
    void UpdatePeakValuesForeground();
}

/// <summary>
///     One clock for the peak meters of every device collection (playback devices and microphones). Each collection
///     used to have its own 30 per second timer, so with the microphones shown the flyout was redrawn up to 60 times
///     a second; it is a layered window rendered in software, so every redraw costs a full window update. Now all
///     meters move in the same tick, about 20 times a second, and a tick is skipped while the UI thread hasn't shown the
///     previous one, so the meters never queue up work the UI thread can't keep up with (that thread also runs the
///     global mouse wheel hook, which makes the cursor stutter when it falls behind).
/// </summary>
internal static class PeakMeterClock
{
    // About 20 a second (the system timer rounds to ~16 ms steps): measured with every meter moving, a third less
    // CPU than 30 a second, and still smooth for level meters.
    private const int IntervalMs = 50;

    private static readonly object s_lock = new();
    private static readonly List<IPeakMeterSource> s_sources = [];
    private static Timer s_timer;
    private static Dispatcher s_dispatcher;
    private static int s_isForegroundPending;

    // Call on the UI thread: the meters are shown on the dispatcher of the first caller.
    public static void SetActive(IPeakMeterSource source, bool isActive)
    {
        lock (s_lock)
        {
            if (isActive)
            {
                // Only when starting: a collection may also be stopped from its finalizer, on another thread.
                s_dispatcher ??= Dispatcher.CurrentDispatcher;
                if (!s_sources.Contains(source))
                {
                    s_sources.Add(source);
                }
            }
            else
            {
                s_sources.Remove(source);
            }

            if (s_sources.Count > 0)
            {
                s_timer ??= new Timer(OnTick);
                s_timer.Change(IntervalMs, IntervalMs);
            }
            else
            {
                s_timer?.Change(Timeout.Infinite, Timeout.Infinite);
            }
        }
    }

    private static void OnTick(object state)
    {
        // The previous tick is still waiting for the UI thread: skip this one instead of piling up.
        if (Interlocked.CompareExchange(ref s_isForegroundPending, 1, 0) != 0)
        {
            return;
        }

        IPeakMeterSource[] sources;
        lock (s_lock)
        {
            sources = s_sources.ToArray();
        }

        foreach (var source in sources)
        {
            try
            {
                source.UpdatePeakValuesBackground();
            }
            catch (Exception ex)
            {
                Trace.WriteLine($"PeakMeterClock UpdatePeakValuesBackground: {ex.Message}");
            }
        }

        s_dispatcher.BeginInvoke((Action)(() =>
        {
            try
            {
                foreach (var source in sources)
                {
                    source.UpdatePeakValuesForeground();
                }
            }
            finally
            {
                Volatile.Write(ref s_isForegroundPending, 0);
            }
        }));
    }
}
