using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.ComTypes;
using System.Text;

namespace EarTrumpet.Interop.Helpers;

/// <summary>
///     "Start with Windows" for the unpackaged (portable) build: a shortcut to this EarTrumpet.exe in the user's
///     Startup folder (shell:startup). The Store build uses its own StartupTask instead.
/// </summary>
/// <remarks>
///     Windows can also switch a Startup-folder entry off without deleting it (Task Manager > Startup apps). That
///     state lives in StartupApproved\StartupFolder; we treat such an entry as off and clear the flag when enabling.
/// </remarks>
public static class AutostartHelper
{
    private const string ShortcutName = "EarTrumpet.lnk";
    private const string ExeName = "EarTrumpet.exe";
    private const string StartupApprovedKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\StartupFolder";
    private const int STGM_READ = 0;

    private static string StartupFolder => Environment.GetFolderPath(Environment.SpecialFolder.Startup);
    private static string OurShortcutPath => Path.Combine(StartupFolder, ShortcutName);
    private static string CurrentExePath => Environment.ProcessPath;

    public static bool IsEnabled()
    {
        try
        {
            return FindEarTrumpetShortcuts().Any(lnk => !IsSwitchedOffByWindows(Path.GetFileName(lnk)));
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"AutostartHelper IsEnabled {ex}");
            return false;
        }
    }

    public static void Enable()
    {
        // Any other shortcut that launches an EarTrumpet.exe (made by hand, or pointing at an old folder)
        // would start a second copy or fail, so ours replaces them.
        foreach (var lnk in FindEarTrumpetShortcuts().Where(l => !IsOurShortcut(l)))
        {
            DeleteShortcut(lnk);
        }

        WriteShortcut(OurShortcutPath, CurrentExePath);
        ClearWindowsSwitch(ShortcutName);
        Trace.WriteLine($"AutostartHelper Enabled -> {CurrentExePath}");
    }

    public static void Disable()
    {
        foreach (var lnk in FindEarTrumpetShortcuts())
        {
            DeleteShortcut(lnk);
        }
        Trace.WriteLine("AutostartHelper Disabled");
    }

    /// <summary>
    ///     A portable copy gets moved around. If our shortcut points at an EarTrumpet.exe that no longer exists,
    ///     point it at the copy that is running now. A shortcut to another existing copy is left alone.
    /// </summary>
    public static void RepairIfMoved()
    {
        try
        {
            if (File.Exists(OurShortcutPath) && TryGetTarget(OurShortcutPath) is string target &&
                !File.Exists(target) && !string.Equals(target, CurrentExePath, StringComparison.OrdinalIgnoreCase))
            {
                Trace.WriteLine($"AutostartHelper RepairIfMoved {target} -> {CurrentExePath}");
                WriteShortcut(OurShortcutPath, CurrentExePath);
            }
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"AutostartHelper RepairIfMoved {ex}");
        }
    }

    private static bool IsOurShortcut(string lnk) => string.Equals(lnk, OurShortcutPath, StringComparison.OrdinalIgnoreCase);

    private static IEnumerable<string> FindEarTrumpetShortcuts()
    {
        if (!Directory.Exists(StartupFolder))
        {
            return [];
        }

        return Directory.EnumerateFiles(StartupFolder, "*.lnk")
            .Where(lnk => IsOurShortcut(lnk) ||
                          string.Equals(Path.GetFileName(TryGetTarget(lnk) ?? ""), ExeName, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    private static void WriteShortcut(string lnkPath, string exePath)
    {
        var link = (IShellLinkWNative)new ShellLinkCoClass();
        link.SetPath(exePath);
        link.SetWorkingDirectory(Path.GetDirectoryName(exePath));
        link.SetDescription(App.ProductName);
        link.SetIconLocation(exePath, 0);
        ((IPersistFile)link).Save(lnkPath, true);
    }

    private static string TryGetTarget(string lnkPath)
    {
        try
        {
            var link = (IShellLinkWNative)new ShellLinkCoClass();
            ((IPersistFile)link).Load(lnkPath, STGM_READ);
            var path = new StringBuilder(1024);
            link.GetPath(path, path.Capacity, IntPtr.Zero, 0);
            return path.Length > 0 ? path.ToString() : null;
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"AutostartHelper TryGetTarget {lnkPath} {ex.Message}");
            return null;
        }
    }

    private static void DeleteShortcut(string lnkPath)
    {
        File.Delete(lnkPath);
        ClearWindowsSwitch(Path.GetFileName(lnkPath));
    }

    // Value data: 12 bytes, first byte even (02/06) = on, odd (03/07) = switched off. No value = on.
    private static bool IsSwitchedOffByWindows(string shortcutFileName)
    {
        using var key = Registry.CurrentUser.OpenSubKey(StartupApprovedKey);
        return key?.GetValue(shortcutFileName) is byte[] data && data.Length > 0 && (data[0] & 1) == 1;
    }

    private static void ClearWindowsSwitch(string shortcutFileName)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(StartupApprovedKey, writable: true);
            key?.DeleteValue(shortcutFileName, throwOnMissingValue: false);
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"AutostartHelper ClearWindowsSwitch {ex}");
        }
    }
}
