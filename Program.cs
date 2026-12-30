using Microsoft.Win32;
using System.Collections.Generic;
using System.Threading;

namespace Smooth;

class Program
{
    const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string Approved = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\";

    static bool Allowed(object? state) => state == null || state is byte[] { Length: >= 4 } b && BitConverter.ToUInt32(b) is 2 or 6;

    // Skip ambiguous unquoted paths, scripts and all RunOnce entries.
    static ProcessStartInfo? Parse(string command)
    {
        command = command.Trim();
        if (command.Length == 0) return null;
        bool quoted = command[0] == '"';
        int end = quoted ? command.IndexOf('"', 1) : command.IndexOf(' ');
        if (end < 0 && quoted) return null;
        if (quoted && end + 1 < command.Length && !char.IsWhiteSpace(command[end + 1])) return null;
        if (end < 0) end = command.Length;
        var exe = command[(quoted ? 1 : 0)..end];
        if (!Path.IsPathFullyQualified(exe) || exe.StartsWith(@"\\") ||
            !exe.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) || IsShell(exe)) return null;
        return new ProcessStartInfo(exe, command[(quoted ? end + 1 : end)..].TrimStart());
    }

    static bool IsShell(string path) => Path.GetFileNameWithoutExtension(path).ToLowerInvariant() is
        "explorer" or "smooth" or "smoothshell" or "smoothrecovery" or "smoothstartup" or "smoothdesktop" or "smoothtaskview";

    static bool Enabled(RegistryKey? flags, RegistryKey? perUser, string name) =>
        Allowed(flags?.GetValue(name)) && Allowed(perUser?.GetValue(name));

    static IEnumerable<ProcessStartInfo> Items(RegistryKey root, bool user)
    {
        using var run = root.OpenSubKey(Run);
        using var flags = root.OpenSubKey(Approved + "Run");
        using var userFlags = user ? null : Registry.CurrentUser.OpenSubKey(Approved + "Run");
        if (run != null)
            foreach (var name in run.GetValueNames())
                if (Enabled(flags, userFlags, name) && run.GetValue(name) is string s && Parse(s) is { } item && File.Exists(item.FileName))
                    yield return item;

        var folder = Environment.GetFolderPath(user ? Environment.SpecialFolder.Startup : Environment.SpecialFolder.CommonStartup);
        if (!Directory.Exists(folder)) yield break;
        using var shortcuts = root.OpenSubKey(Approved + "StartupFolder");
        using var userShortcuts = user ? null : Registry.CurrentUser.OpenSubKey(Approved + "StartupFolder");
        foreach (var path in Directory.EnumerateFiles(folder))
        {
            if (IsShell(path) || Path.GetExtension(path).ToLowerInvariant() is not (".lnk" or ".exe")) continue;
            if (Enabled(shortcuts, userShortcuts, Path.GetFileName(path)))
                yield return new ProcessStartInfo(path) { UseShellExecute = true };
        }
    }

    static int Main(string[] args) => Guard(args, () =>
    {
        if (args is ["--self-test"])
        {
            Check(!Allowed(new byte[] { 3, 0, 0, 0 }) && Allowed(null) && Allowed(new byte[] { 2, 0, 0, 0 }));
            Check(!Allowed(new byte[] { 2, 1, 0, 0 }) && !Allowed(new byte[] { 2 }));
            Check(Parse("\"C:\\App.exe\"bad") == null && Parse(@"\\server\app.exe") == null);
            Check(Parse("\"C:\\Test App\\demo.exe\" /a") is { Arguments: "/a", FileName: @"C:\Test App\demo.exe" });
            Check(Parse(@"C:\Test App\demo.exe") == null && Parse(@"C:\Smooth.exe") == null && Parse("other.exe") == null);
            return;
        }
        if (args is not ["--session"] || Elevated || !Read().Startup || FindWindow("Progman", null) != 0 ||
            !EventWaitHandle.TryOpenExisting(@"Local\SmoothShell.Active", out var ready) || !ready.WaitOne(0)) return;
        using var mutex = new Mutex(true, @"Local\SmoothShell.Startup", out bool first);
        if (!first) return;
        using var stop = EventWaitHandle.OpenExisting(@"Local\SmoothShell.Restore");
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in Items(Registry.LocalMachine, false).Concat(Items(Registry.CurrentUser, true)))
        {
            if (stop.WaitOne(0)) break;
            if (!seen.Add(item.FileName + "\0" + item.Arguments)) continue;
            try { Process.Start(item)?.Dispose(); }
            catch (Exception e) when (e is System.ComponentModel.Win32Exception or IOException or InvalidOperationException) { }
        }
    });
}
