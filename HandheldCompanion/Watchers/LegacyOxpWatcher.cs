using HandheldCompanion.Shared;
using iNKORE.UI.WPF.Modern.Controls;
using System;
using System.Diagnostics;
using System.IO;
using System.Timers;

namespace HandheldCompanion.Watchers
{
    // The 2022 OneXPlayer control app ("oxp" 0.3.x, an Electron app in Program Files\oxp) that
    // shipped on the Mini Pro before OneXConsole. It drives the built-in pad and TDP itself, so it
    // fights HC over the controller (Steam sees the pad drop and come back).
    public class LegacyOxpWatcher : ISpaceWatcher
    {
        private static readonly string ExecutablePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "oxp", "oxp.exe");

        public static bool IsInstalled => File.Exists(ExecutablePath);

        public LegacyOxpWatcher()
        {
            executableNames = new() { "oxp" };
            notification = new(
                "OneXPlayer app (oxp) is running",
                "The old OneXPlayer control app is running. It also controls the built-in gamepad and TDP, which can make the controller disconnect and reconnect in Steam. Disable it from the Device page, or uninstall it.",
                string.Empty,
                InfoBarSeverity.Warning);

            watchdogTimer = new Timer(4000);
            watchdogTimer.Elapsed += WatchdogTimer_Elapsed;
        }

        public override void Enable()
        {
            base.Enable();

            // restore: start it again the way its own autostart does (hidden in the tray)
            if (!HasProcesses() && File.Exists(ExecutablePath))
            {
                try
                {
                    Process.Start(new ProcessStartInfo(ExecutablePath) { UseShellExecute = true })?.Dispose();
                }
                catch (Exception ex)
                {
                    LogManager.LogError("Failed to start oxp: {0}", ex.Message);
                }
            }
        }

        public override void Start()
        {
            watchdogTimer?.Start();
            base.Start();

            // report the current state at once instead of after the first tick
            WatchdogTimer_Elapsed(null, null);
        }

        public override void Stop()
        {
            watchdogTimer?.Stop();
            base.Stop();
        }

        private void WatchdogTimer_Elapsed(object? sender, ElapsedEventArgs? e)
        {
            bool status = IsRunning;
            if (status != prevStatus)
            {
                prevStatus = status;
                UpdateStatus(status);
            }
        }
    }
}
