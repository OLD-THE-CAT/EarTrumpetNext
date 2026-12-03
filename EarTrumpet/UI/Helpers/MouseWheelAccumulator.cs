using System;

namespace EarTrumpet.UI.Helpers;

/// <summary>
///     Turns mouse wheel deltas into whole wheel notches. Windows reports scrolling in units of 120 (WHEEL_DELTA) per
///     notch: a classic wheel sends one message of ±120 per notch, while touchpads, high-resolution and smooth-scrolling
///     wheels (Logitech, SmoothScroll) send many messages with small deltas. Counting every message as a notch made the
///     volume jump in big, uneven steps on those; now the small deltas add up to a notch first. A classic wheel works
///     as before: one message, one notch. The rest is dropped when the direction changes or the wheel rests a while,
///     so the next gesture does not start with half a notch left over from the previous one.
///     Use one per place that takes wheel input, on one thread.
/// </summary>
internal sealed class MouseWheelAccumulator
{
    public const int WheelDelta = 120;

    // Longer than the gaps between the messages of one smooth or touchpad scroll, shorter than a deliberate pause.
    private const long RestMs = 600;

    private int _pending;
    private long _lastTick;

    // Adds a delta and returns the whole notches it completes: positive up (louder), negative down, 0 for none yet.
    public int AddDelta(int delta)
    {
        var now = Environment.TickCount64;
        if (now - _lastTick > RestMs || Math.Sign(delta) != Math.Sign(_pending))
        {
            _pending = 0;
        }
        _lastTick = now;

        _pending += delta;
        var notches = _pending / WheelDelta;
        _pending -= notches * WheelDelta;
        return notches;
    }
}
