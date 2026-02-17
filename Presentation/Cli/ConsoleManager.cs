using System;
using System.Runtime.InteropServices;

namespace LinkPilot.Presentation.Cli;

internal static class ConsoleManager
{
    private const uint ATTACH_PARENT_PROCESS = 0xFFFFFFFF;

    public static void TryAttachToParentConsole()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        if (GetConsoleWindow() != IntPtr.Zero)
        {
            return;
        }

        AttachConsole(ATTACH_PARENT_PROCESS);
    }

    [DllImport("kernel32.dll")]
    private static extern bool AttachConsole(uint dwProcessId);

    [DllImport("kernel32.dll")]
    private static extern IntPtr GetConsoleWindow();
}

