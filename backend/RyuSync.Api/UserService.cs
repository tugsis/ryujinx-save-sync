using System.Diagnostics;
using RyuSync;

internal static class UserService
{
    const string Name = "ryusync.service";
    const string Marker = "# Managed by RyuSync v1";
    static string Quote(string value)
    {
        if (value.Any(char.IsControl)) throw new UserError("서비스 경로에 제어 문자를 사용할 수 없습니다.");
        return "\"" + value.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("%", "%%") + "\"";
    }
    static async Task<int> Control(params string[] args)
    {
        var start = new ProcessStartInfo("systemctl") { UseShellExecute = false };
        start.ArgumentList.Add("--user");
        start.ArgumentList.Add("--no-pager");
        foreach (var arg in args) start.ArgumentList.Add(arg);
        using var process = Process.Start(start)!;
        await process.WaitForExitAsync();
        return process.ExitCode;
    }
    public static async Task<int> Run(string? action, string root, string port)
    {
        try
        {
            if (!OperatingSystem.IsLinux()) throw new UserError("systemd 사용자 서비스는 Linux에서 지원합니다.");
            if (action == "status") return await Control("status", Name);
            if (action is not ("install" or "remove")) throw new UserError("service install | status | remove 중 하나를 선택하세요.");
            var config = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData, Environment.SpecialFolderOption.DoNotVerify);
            var target = Path.Combine(config, "systemd/user", Name);
            if (!Path.IsPathFullyQualified(target)) throw new UserError("사용자 설정 경로를 확인하세요.");
            var exists = File.Exists(target);
            if (new FileInfo(target).LinkTarget != null || (exists && File.ReadLines(target).FirstOrDefault() != Marker))
                throw new UserError("직접 만든 서비스 파일을 보호하기 위해 중단했습니다. " + target);
            if (action == "remove")
            {
                if (!exists) return 0;
                if (await Control("disable", "--now", Name) != 0) return 1;
                File.Delete(target);
                return await Control("daemon-reload");
            }
            if (!int.TryParse(port, out var number) || number is < 1024 or > 65535) throw new UserError("포트 번호를 확인하세요.");
            var exe = Environment.ProcessPath!;
            var command = Quote(exe);
            if (Path.GetFileName(exe) == "dotnet") command += " " + Quote(typeof(UserService).Assembly.Location);
            var unit = $"""
                {Marker}
                [Unit]
                Description=RyuSync save synchronization

                [Service]
                ExecStart=:{command} serve --service --data-dir {Quote(root)} --port {number}
                Restart=on-failure
                RestartSec=5
                UMask=0077

                [Install]
                WantedBy=default.target
                """;
            if (exists && File.ReadAllText(target) != unit)
                throw new UserError("기존 설치 경로가 다릅니다. 게임과 동기화 종료 후 service remove를 먼저 실행하세요.");
            if (!exists)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                using var file = new StreamWriter(new FileStream(target, FileMode.CreateNew, FileAccess.Write));
                file.Write(unit);
            }
            if (await Control("daemon-reload") != 0 || await Control("enable", "--now", Name) != 0) return 1;
            return await Control("is-active", Name);
        }
        catch (Exception e) { Console.Error.WriteLine(e.Message); return 1; }
    }
}
