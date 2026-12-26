using System.Diagnostics;
using System.Runtime.InteropServices;
using RyuSync;

internal static class EmuDeck
{
    [DllImport("libc", SetLastError = true)]
    private static extern int prctl(int option, ulong value, ulong arg3, ulong arg4, ulong arg5);
    [DllImport("libc", SetLastError = true)]
    private static extern int waitpid(int pid, out int status, int options);

    public static ProcessStartInfo Prepare(string[] options, string[] forwarded)
    {
        if (!OperatingSystem.IsLinux()) throw new UserError("EmuDeck 연동은 Linux에서 지원합니다.");
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var script = Path.Combine(home, "Emulation/tools/launchers/ryujinx.sh");
        var index = Array.IndexOf(options, "--script");
        if (index >= 0) script = options.ElementAtOrDefault(index + 1) ?? "";
        if (!Path.IsPathFullyQualified(script) || Path.GetFileName(script) != "ryujinx.sh" || !File.Exists(script))
            throw new UserError("--script 옵션으로 EmuDeck ryujinx.sh의 절대 경로를 지정하세요.");
        if ((File.GetUnixFileMode(script) & (UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute)) == 0)
            throw new UserError("ryujinx.sh에 실행 권한이 없습니다.");
        // PR_SET_CHILD_SUBREAPER keeps orphaned grandchildren with this Steam client.
        if (prctl(36, 1, 0, 0, 0) != 0) throw new UserError("하위 프로세스 추적을 활성화하지 못했습니다.");
        var start = new ProcessStartInfo(script) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(script)! };
        foreach (var arg in forwarded) start.ArgumentList.Add(arg);
        return start;
    }

    public static async Task<bool> Play(ProcessStartInfo start)
    {
        using var script = Process.Start(start) ?? throw new UserError("EmuDeck 실행 실패");
        await script.WaitForExitAsync();
        var success = script.ExitCode == 0;
        // Only this dedicated launcher owns these children. No backend or UI is spawned during play.
        while (true)
        {
            if (waitpid(-1, out var status, 0) > 0) { success &= status == 0; continue; }
            var error = Marshal.GetLastPInvokeError();
            if (error == 4) continue; // EINTR
            if (error != 10) throw new UserError("EmuDeck 종료를 확인하지 못했습니다."); // ECHILD
            return success;
        }
    }
}
