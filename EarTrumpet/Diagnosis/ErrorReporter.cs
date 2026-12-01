using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Input;

namespace EarTrumpet.Diagnosis;

/// <summary>
///     Keeps a log of recent trace messages for the diagnostic data (Settings > About > Troubleshoot). EarTrumpet Next
///     sends nothing anywhere: the error reports the original EarTrumpet sends to its authors (Bugsnag) are removed.
/// </summary>
internal class ErrorReporter : IDisposable
{
    private static ErrorReporter s_instance;
    private readonly CircularBufferTraceListener _listener;

    public ErrorReporter()
    {
        Debug.Assert(s_instance == null);
        s_instance = this;

        _listener = new CircularBufferTraceListener();
        Trace.Listeners.Clear();
        Trace.Listeners.Add(_listener);

        if (Keyboard.IsKeyDown(Key.LeftAlt) || Environment.GetEnvironmentVariable("EARTRUMPET_TRACE") == "1")
        {
            Trace.Listeners.Add(new TextWriterTraceListener(Path.Combine(Path.GetTempPath(), "EarTrumpetTrace.log")));
            Trace.AutoFlush = true;
        }
    }

    public void DisplayDiagnosticData()
    {
        LocalDataExporter.DumpAndShowData(_listener.GetLogText());
    }

    public static void LogWarning(Exception ex) => Trace.WriteLine($"## Warning ##: {ex}");

    public void Dispose()
    {
        _listener.Dispose();
    }
}
