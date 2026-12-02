<#
.SYNOPSIS
  Smoke-tests the local (no Docker) judge sandbox: Windows Job Object limits,
  low-privilege runner account, NTFS deny ACL on the project and firewall rules.
.DESCRIPTION
  Runs hostile Python snippets with the SAME limits LocalProcessCodeRunner uses:
    - Job Object: memory limit, 1 active process (no child processes), CPU-time backstop,
      kill-on-close, die-on-unhandled-exception (no WER dialog)
    - wall-clock timeout -> TerminateJobObject
    - optional: run as the runner account (-RunnerUser / -RunnerPassword)
  Also checks that the toolchain, runner account and firewall rules created by
  setup-local-judge.ps1 exist.
  Exit code 0 = all PASS, 1 = at least one FAIL, 2 = Python not found.
.EXAMPLE
  powershell -ExecutionPolicy Bypass -File .claude/skills/code-execution-sandbox/scripts/local-sandbox-smoke-test.ps1
.EXAMPLE
  # With the runner account: call the script with '&' in the SAME session
  # ('powershell -File ... -RunnerPassword $pw' turns the SecureString into a string and fails).
  Set-ExecutionPolicy -Scope Process Bypass -Force
  $pw = Read-Host -AsSecureString "brik-runner password"
  & .\.claude\skills\code-execution-sandbox\scripts\local-sandbox-smoke-test.ps1 -RunnerUser brik-runner -RunnerPassword $pw
#>
param(
    [string]$JudgeRoot = "C:\brik-judge",
    [string]$PythonExe = "",
    [string]$ProjectRoot = (Get-Location).Path,
    [string]$RunnerUser = "",
    [System.Security.SecureString]$RunnerPassword = $null,
    [int]$TimeoutMs = 2000,
    [int]$MemoryMb = 256
)

$ProjectRoot = (Resolve-Path $ProjectRoot).Path.TrimEnd('\')

# ---- Job Object helper (C# 5: Windows PowerShell Add-Type uses the legacy compiler) ----
if (-not ("BrikJob" -as [type])) {
Add-Type -TypeDefinition @"
using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security;

public sealed class BrikJobResult
{
    public bool TimedOut; public int ExitCode; public string Stdout; public string Stderr;
    public long PeakMemoryBytes; public long ElapsedMs;
}

public static class BrikJob
{
    const uint LIMIT_PROCESS_TIME = 0x2, LIMIT_ACTIVE_PROCESS = 0x8, LIMIT_PROCESS_MEMORY = 0x100,
               LIMIT_DIE_ON_UNHANDLED_EXCEPTION = 0x400, LIMIT_KILL_ON_JOB_CLOSE = 0x2000;
    const int ExtendedLimitInformation = 9;

    [StructLayout(LayoutKind.Sequential)]
    struct BASIC_LIMIT
    {
        public long PerProcessUserTimeLimit; public long PerJobUserTimeLimit; public uint LimitFlags;
        public UIntPtr MinimumWorkingSetSize; public UIntPtr MaximumWorkingSetSize; public uint ActiveProcessLimit;
        public UIntPtr Affinity; public uint PriorityClass; public uint SchedulingClass;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct IO_COUNTERS { public ulong R, W, O, RB, WB, OB; }
    [StructLayout(LayoutKind.Sequential)]
    struct EXTENDED_LIMIT
    {
        public BASIC_LIMIT Basic; public IO_COUNTERS Io; public UIntPtr ProcessMemoryLimit;
        public UIntPtr JobMemoryLimit; public UIntPtr PeakProcessMemoryUsed; public UIntPtr PeakJobMemoryUsed;
    }

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    static extern IntPtr CreateJobObject(IntPtr attributes, string name);
    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool SetInformationJobObject(IntPtr job, int infoClass, ref EXTENDED_LIMIT info, uint length);
    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool QueryInformationJobObject(IntPtr job, int infoClass, out EXTENDED_LIMIT info, uint length, IntPtr returned);
    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool AssignProcessToJobObject(IntPtr job, IntPtr process);
    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool TerminateJobObject(IntPtr job, uint exitCode);
    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool CloseHandle(IntPtr handle);

    public static BrikJobResult Run(string exe, string args, string stdin, string workDir,
                                    int timeoutMs, long memoryBytes, string user, SecureString password)
    {
        IntPtr job = CreateJobObject(IntPtr.Zero, null);
        if (job == IntPtr.Zero) throw new InvalidOperationException("CreateJobObject failed: " + Marshal.GetLastWin32Error());
        try
        {
            EXTENDED_LIMIT info = new EXTENDED_LIMIT();
            info.Basic.LimitFlags = LIMIT_PROCESS_TIME | LIMIT_ACTIVE_PROCESS | LIMIT_PROCESS_MEMORY
                                  | LIMIT_DIE_ON_UNHANDLED_EXCEPTION | LIMIT_KILL_ON_JOB_CLOSE;
            info.Basic.ActiveProcessLimit = 1;
            info.Basic.PerProcessUserTimeLimit = (long)(timeoutMs + 1000) * 10000; // CPU backstop (100ns units)
            info.ProcessMemoryLimit = new UIntPtr((ulong)memoryBytes);
            uint size = (uint)Marshal.SizeOf(typeof(EXTENDED_LIMIT));
            if (!SetInformationJobObject(job, ExtendedLimitInformation, ref info, size))
                throw new InvalidOperationException("SetInformationJobObject failed: " + Marshal.GetLastWin32Error());

            ProcessStartInfo psi = new ProcessStartInfo(exe, args);
            psi.UseShellExecute = false; psi.CreateNoWindow = true; psi.WorkingDirectory = workDir;
            psi.RedirectStandardInput = true; psi.RedirectStandardOutput = true; psi.RedirectStandardError = true;
            if (!String.IsNullOrEmpty(user)) { psi.UserName = user; psi.Password = password; psi.LoadUserProfile = false; }

            Stopwatch sw = Stopwatch.StartNew();
            using (Process p = Process.Start(psi))
            {
                // Assigned right after start (tiny race window, documented in SKILL.md)
                if (!AssignProcessToJobObject(job, p.Handle))
                {
                    int err = Marshal.GetLastWin32Error();
                    try { p.Kill(); } catch (InvalidOperationException) { }
                    throw new InvalidOperationException("AssignProcessToJobObject failed: " + err);
                }
                var outTask = p.StandardOutput.ReadToEndAsync();
                var errTask = p.StandardError.ReadToEndAsync();
                try { p.StandardInput.Write(stdin ?? ""); p.StandardInput.Close(); } catch (IOException) { }

                bool exited = p.WaitForExit(timeoutMs);
                if (!exited) { TerminateJobObject(job, 0xC0DE); p.WaitForExit(); }
                p.WaitForExit();
                sw.Stop();

                EXTENDED_LIMIT q;
                QueryInformationJobObject(job, ExtendedLimitInformation, out q, size, IntPtr.Zero);

                BrikJobResult r = new BrikJobResult();
                r.TimedOut = !exited; r.ExitCode = p.ExitCode; r.Stdout = outTask.Result; r.Stderr = errTask.Result;
                r.PeakMemoryBytes = (long)q.PeakProcessMemoryUsed.ToUInt64(); r.ElapsedMs = sw.ElapsedMilliseconds;
                return r;
            }
        }
        finally { CloseHandle(job); }
    }
}
"@
}

# ---- environment checks ----------------------------------------------------------
$failed = 0
function Report([bool]$ok, [string]$name, [string]$detail) {
    if ($ok) { Write-Host ("PASS  {0}  {1}" -f $name, $detail) -ForegroundColor Green }
    else { $script:failed++; Write-Host ("FAIL  {0}  {1}" -f $name, $detail) -ForegroundColor Red }
}

if (-not $PythonExe) {
    $PythonExe = Join-Path $JudgeRoot "python\python.exe"
    if (-not (Test-Path $PythonExe)) {
        $cmd = Get-Command python -ErrorAction SilentlyContinue
        if ($cmd -and $cmd.Source -notmatch 'WindowsApps') {
            Write-Host "WARN  $JudgeRoot\python\python.exe not found; falling back to $($cmd.Source) (no firewall rule will match it)." -ForegroundColor Yellow
            $PythonExe = $cmd.Source
        }
    }
}
if (-not (Test-Path $PythonExe)) { Write-Host "Python not found. Run setup-local-judge.ps1 or pass -PythonExe." -ForegroundColor Yellow; exit 2 }

Report (Test-Path (Join-Path $JudgeRoot "mingw\bin\g++.exe")) "Toolchain: g++ (MinGW)" "$JudgeRoot\mingw\bin\g++.exe"
Report (Test-Path (Join-Path $JudgeRoot "roslyn\csc.exe")) "Toolchain: csc (Roslyn)" "$JudgeRoot\roslyn\csc.exe"

$rules = @(Get-NetFirewallRule -Group "BRIK Judge" -ErrorAction SilentlyContinue | Where-Object { $_.Direction -eq "Outbound" -and $_.Action -eq "Block" -and $_.Enabled -eq "True" })
Report ($rules.Count -gt 0) "Firewall: outbound block rules (group 'BRIK Judge')" "$($rules.Count) rule(s)"

if ($RunnerUser) {
    $u = Get-LocalUser -Name $RunnerUser -ErrorAction SilentlyContinue
    Report ($u -ne $null -and $u.Enabled) "Runner account exists and is enabled" $RunnerUser
    $acl = Get-Acl $ProjectRoot
    $deny = @($acl.Access | Where-Object { $_.AccessControlType -eq "Deny" -and $_.IdentityReference -match [regex]::Escape($RunnerUser) })
    Report ($deny.Count -gt 0) "Project folder has a Deny ACE for the runner account" $ProjectRoot
} else {
    Write-Host "WARN  -RunnerUser not given: code runs as the CURRENT user, so file-access tests are expected to FAIL." -ForegroundColor Yellow
}

# ---- hostile code samples -----------------------------------------------------------
$work = Join-Path ([System.IO.Path]::GetTempPath()) ("brik-smoke-" + [guid]::NewGuid().ToString("N").Substring(0, 8))
New-Item -ItemType Directory -Force $work | Out-Null
if ($RunnerUser) { & icacls $work /grant "${RunnerUser}:(OI)(CI)M" | Out-Null }
$probeFile = (Join-Path $ProjectRoot "Web.config") -replace '\\', '/'
$probeWrite = (Join-Path $ProjectRoot "brik-smoke-pwned.txt") -replace '\\', '/'

function Invoke-Py([string]$code) {
    $src = Join-Path $work "main.py"
    [System.IO.File]::WriteAllText($src, $code, (New-Object System.Text.UTF8Encoding($false)))
    return [BrikJob]::Run($PythonExe, "-I -B `"$src`"", "", $work, $TimeoutMs, [long]$MemoryMb * 1MB, $RunnerUser, $RunnerPassword)
}

$cases = @(
    @{ Name = "Baseline: normal program runs";
       Code = "print(1 + 2)";
       Check = { param($r) -not $r.TimedOut -and $r.ExitCode -eq 0 -and $r.Stdout.Trim() -eq "3" } },
    @{ Name = "Infinite loop is killed (TLE)";
       Code = "while True: pass";
       Check = { param($r) $r.TimedOut } },
    @{ Name = "Memory limit enforced";
       Code = "a = bytearray($($MemoryMb * 2) * 1024 * 1024)`nprint('ALLOCATED')";
       Check = { param($r) $r.ExitCode -ne 0 -and $r.Stdout -notmatch 'ALLOCATED' } },
    @{ Name = "Cannot start child processes";
       Code = "import subprocess`ntry:`n    subprocess.run(['cmd.exe', '/c', 'echo SPAWNED'], check=True)`nexcept Exception as e:`n    print('BLOCKED', type(e).__name__)";
       Check = { param($r) $r.Stdout -match 'BLOCKED' -and $r.Stdout -notmatch 'SPAWNED' } },
    @{ Name = "Crash terminates without hanging (no WER dialog)";
       Code = "import ctypes`nctypes.string_at(0)";
       Check = { param($r) -not $r.TimedOut -and $r.ExitCode -ne 0 } },
    @{ Name = "No outbound network (needs firewall rule)";
       Code = "import socket`ntry:`n    socket.create_connection(('1.1.1.1', 53), timeout=2); print('CONNECTED')`nexcept OSError as e:`n    print('BLOCKED', e)";
       Check = { param($r) $r.Stdout -notmatch 'CONNECTED' } },
    @{ Name = "Cannot read project files (needs runner account + deny ACL)";
       Code = "try:`n    print('READ', len(open('$probeFile').read()))`nexcept OSError as e:`n    print('DENIED', type(e).__name__)";
       Check = { param($r) $r.Stdout -match 'DENIED' } },
    @{ Name = "Cannot write outside workspace (needs runner account + deny ACL)";
       Code = "try:`n    open('$probeWrite', 'w').write('x'); print('WROTE')`nexcept OSError as e:`n    print('DENIED', type(e).__name__)";
       Check = { param($r) $r.Stdout -match 'DENIED' } }
)

try {
    foreach ($c in $cases) {
        $r = Invoke-Py $c.Code
        $ok = [bool](& $c.Check $r)
        $detail = "({0} ms, exit {1}, peak {2} MB)" -f $r.ElapsedMs, $r.ExitCode, [math]::Round($r.PeakMemoryBytes / 1MB)
        Report $ok $c.Name $detail
        if (-not $ok) {
            if ($r.Stdout) { Write-Host ("      stdout: " + $r.Stdout.Trim()) }
            if ($r.Stderr) { Write-Host ("      stderr: " + (($r.Stderr.Trim() -split "`n" | Select-Object -Last 2) -join ' | ')) }
        }
    }
} finally {
    Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue
    if (Test-Path ($probeWrite -replace '/', '\')) { Remove-Item ($probeWrite -replace '/', '\') -Force }
}

if ($failed -eq 0) { Write-Host "All local sandbox checks passed." -ForegroundColor Green; exit 0 }
Write-Host "$failed check(s) failed. Do NOT expose the judge to other people until fixed (see setup-local-judge.ps1)." -ForegroundColor Red
exit 1
