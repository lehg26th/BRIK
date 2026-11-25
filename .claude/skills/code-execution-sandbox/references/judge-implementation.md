# Judge implementation — chạy cục bộ, không Docker (.NET Framework 4.7.2, C# 7.3)

Code dưới đây hiện thực `LocalProcessCodeRunner`: biên dịch và chạy code người dùng thành process con của `BRIK.JudgeWorker`, với các lớp bảo vệ sau:
- Mỗi process nằm trong **Windows Job Object**, giới hạn RAM, CPU, số process và không bật hộp thoại lỗi.
- Process chạy dưới **tài khoản Windows quyền thấp** (`brik-runner`). Tài khoản này bị **ACL Deny** trên thư mục project.
- **Windows Firewall** chặn mạng của `python.exe` và `slots\N\main.exe`.
- Mỗi job chạy trong một thư mục **slot** cố định, được dọn sạch trước và sau mỗi lần chấm.

Phần cài đặt máy dùng `scripts/setup-local-judge.ps1`. Phần kiểm tra dùng `scripts/local-sandbox-smoke-test.ps1`.

## 1. Application — abstractions & kiểu dữ liệu

```csharp
namespace BRIK.Application.Judging
{
    public sealed class SandboxLimits
    {
        public SandboxLimits(int timeLimitMs, int memoryLimitMb, int maxOutputBytes)
        { TimeLimitMs = timeLimitMs; MemoryLimitMb = memoryLimitMb; MaxOutputBytes = maxOutputBytes; }
        public int TimeLimitMs { get; private set; }
        public int MemoryLimitMb { get; private set; }
        public int MaxOutputBytes { get; private set; }
    }

    public sealed class CompileResult
    {
        public CompileResult(bool success, string message) { Success = success; Message = message; }
        public bool Success { get; private set; }
        public string Message { get; private set; }      // đã cắt ≤ 4KB, bỏ đường dẫn nội bộ
        public static readonly CompileResult NotNeeded = new CompileResult(true, null);
    }

    public sealed class RunResult
    {
        public bool TimedOut { get; set; }
        public bool OutOfMemory { get; set; }
        public int ExitCode { get; set; }
        public string Stdout { get; set; }
        public bool OutputTruncated { get; set; }
        public int TimeMs { get; set; }
    }

    // "Phiên chấm": một thư mục slot + toolchain của một ngôn ngữ, dùng cho cả compile và mọi test
    public interface ISandboxSession : IDisposable
    {
        Task<CompileResult> CompileAsync(CancellationToken ct);
        Task<RunResult> RunAsync(string stdin, CancellationToken ct);
    }

    public interface ICodeRunner
    {
        Task<ISandboxSession> StartAsync(Language language, string sourceCode, SandboxLimits limits, CancellationToken ct);
    }

    // Strategy: ghép code người dùng (hàm mẫu) với driver đọc stdin → gọi hàm → in kết quả
    public interface ICodeTemplateGenerator
    {
        Language Language { get; }
        string GenerateStub(FunctionSignature signature);                       // hiển thị trong editor
        string BuildProgram(FunctionSignature signature, string userCode);     // đem đi biên dịch/chạy
    }

    public sealed class JudgeTestCase
    {
        public JudgeTestCase(int order, string input, string expected, bool isHidden)
        { Order = order; Input = input; ExpectedOutput = expected; IsHidden = isHidden; }
        public int Order { get; private set; }
        public string Input { get; private set; }
        public string ExpectedOutput { get; private set; }
        public bool IsHidden { get; private set; }
    }

    public sealed class JudgeOutcome
    {
        public Verdict Verdict { get; private set; }
        public int Passed { get; private set; }
        public int Total { get; private set; }
        public int? RuntimeMs { get; private set; }
        public int? FailedSampleOrder { get; private set; }
        public string CompileOutput { get; private set; }

        public static JudgeOutcome Accepted(int total, int maxMs)
        { return new JudgeOutcome { Verdict = Verdict.Accepted, Passed = total, Total = total, RuntimeMs = maxMs }; }
        public static JudgeOutcome Failed(Verdict v, int passed, int total, int maxMs, int? failedSampleOrder)
        { return new JudgeOutcome { Verdict = v, Passed = passed, Total = total, RuntimeMs = maxMs, FailedSampleOrder = failedSampleOrder }; }
        public static JudgeOutcome CompilationError(int total, string message)
        { return new JudgeOutcome { Verdict = Verdict.CompilationError, Total = total, CompileOutput = message }; }
        public static JudgeOutcome InternalError(int total)
        { return new JudgeOutcome { Verdict = Verdict.InternalError, Total = total }; }
    }
}
```

## 2. Application — OutputNormalizer (hàm thuần)

```csharp
public static class OutputNormalizer
{
    public static string Normalize(string s)
    {
        if (string.IsNullOrEmpty(s)) return string.Empty;
        var lines = s.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n')
                     .Select(l => l.TrimEnd(' ', '\t')).ToList();
        while (lines.Count > 0 && lines[lines.Count - 1].Length == 0) lines.RemoveAt(lines.Count - 1);
        return string.Join("\n", lines);
    }

    public static string[] Tokens(string s)
    {
        return (s ?? string.Empty).Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
    }
}
```

## 3. Application — JudgeService (phân loại verdict, test được không cần toolchain)

```csharp
public sealed class JudgeService : IJudgeService
{
    private readonly ICodeRunner _runner;
    private readonly IDictionary<Language, ICodeTemplateGenerator> _generators;

    public JudgeService(ICodeRunner runner, IEnumerable<ICodeTemplateGenerator> generators)
    {
        _runner = runner;
        _generators = generators.ToDictionary(g => g.Language);
    }

    public async Task<JudgeOutcome> JudgeAsync(Language language, FunctionSignature signature, string userCode,
        IReadOnlyList<JudgeTestCase> tests, SandboxLimits limits, CancellationToken ct)
    {
        var program = _generators[language].BuildProgram(signature, userCode);

        using (var session = await _runner.StartAsync(language, program, limits, ct))
        {
            var compile = await session.CompileAsync(ct);
            if (!compile.Success) return JudgeOutcome.CompilationError(tests.Count, compile.Message);

            int passed = 0, maxMs = 0;
            foreach (var test in tests.OrderBy(t => t.Order))
            {
                var run = await session.RunAsync(test.Input, ct);
                maxMs = Math.Max(maxMs, run.TimeMs);

                var verdict = Classify(run, test.ExpectedOutput);
                if (verdict.HasValue)
                    return JudgeOutcome.Failed(verdict.Value, passed, tests.Count, maxMs, test.IsHidden ? (int?)null : test.Order);
                passed++;
            }
            return JudgeOutcome.Accepted(tests.Count, maxMs);
        }
    }

    internal static Verdict? Classify(RunResult r, string expected)
    {
        if (r.TimedOut) return Verdict.TimeLimitExceeded;
        if (r.OutOfMemory) return Verdict.MemoryLimitExceeded;
        if (r.ExitCode != 0) return Verdict.RuntimeError;
        if (r.OutputTruncated) return Verdict.WrongAnswer;
        if (OutputNormalizer.Normalize(r.Stdout) != OutputNormalizer.Normalize(expected)) return Verdict.WrongAnswer;
        return null;
    }
}
```
Muốn thể hiện Template Method (kế thừa + đa hình) thay cho cách này, xem `oop-design-review/references/patterns-minileetcode.md` §3.

## 4. Infrastructure — Job Object (P/Invoke)

```csharp
namespace BRIK.Infrastructure.Judging.Native
{
    internal sealed class JobLimits
    {
        public long MemoryBytes { get; set; }
        public int ActiveProcesses { get; set; }      // 1 khi chạy; g++ cần ~8 khi compile (cc1plus, as, ld)
        public int CpuTimeMs { get; set; }             // chốt chặn CPU; timeout chính là wall-clock ở ProcessRunner
    }

    internal sealed class JobObject : IDisposable
    {
        private const uint LimitProcessTime = 0x2, LimitActiveProcess = 0x8, LimitProcessMemory = 0x100,
                           LimitDieOnUnhandledException = 0x400, LimitKillOnJobClose = 0x2000;
        private const int ExtendedLimitInformation = 9;
        private IntPtr _handle;

        public JobObject(JobLimits limits)
        {
            _handle = NativeMethods.CreateJobObject(IntPtr.Zero, null);
            if (_handle == IntPtr.Zero) throw new Win32Exception();

            var info = new NativeMethods.JOBOBJECT_EXTENDED_LIMIT_INFORMATION();
            info.BasicLimitInformation.LimitFlags = LimitProcessTime | LimitActiveProcess | LimitProcessMemory
                                                  | LimitDieOnUnhandledException | LimitKillOnJobClose;
            info.BasicLimitInformation.ActiveProcessLimit = (uint)limits.ActiveProcesses;
            info.BasicLimitInformation.PerProcessUserTimeLimit = (long)limits.CpuTimeMs * 10000;   // đơn vị 100ns
            info.ProcessMemoryLimit = new UIntPtr((ulong)limits.MemoryBytes);

            if (!NativeMethods.SetInformationJobObject(_handle, ExtendedLimitInformation, ref info, SizeOfInfo))
                throw new Win32Exception();
        }

        private static uint SizeOfInfo { get { return (uint)Marshal.SizeOf(typeof(NativeMethods.JOBOBJECT_EXTENDED_LIMIT_INFORMATION)); } }

        // Gán NGAY sau Process.Start. Có một khoảng hở rất ngắn trước khi gán (xem SKILL.md, "Hạn chế").
        public void Assign(Process p)
        {
            if (!NativeMethods.AssignProcessToJobObject(_handle, p.Handle)) throw new Win32Exception();
        }

        public void Terminate() { NativeMethods.TerminateJobObject(_handle, 0xC0DE); }

        public long PeakProcessMemoryBytes
        {
            get
            {
                NativeMethods.JOBOBJECT_EXTENDED_LIMIT_INFORMATION q;
                return NativeMethods.QueryInformationJobObject(_handle, ExtendedLimitInformation, out q, SizeOfInfo, IntPtr.Zero)
                    ? (long)q.PeakProcessMemoryUsed.ToUInt64() : 0;
            }
        }

        public void Dispose()
        {
            if (_handle != IntPtr.Zero) { NativeMethods.CloseHandle(_handle); _handle = IntPtr.Zero; }   // KILL_ON_JOB_CLOSE
        }
    }

    internal static class NativeMethods
    {
        [StructLayout(LayoutKind.Sequential)]
        internal struct JOBOBJECT_BASIC_LIMIT_INFORMATION
        {
            public long PerProcessUserTimeLimit; public long PerJobUserTimeLimit; public uint LimitFlags;
            public UIntPtr MinimumWorkingSetSize; public UIntPtr MaximumWorkingSetSize; public uint ActiveProcessLimit;
            public UIntPtr Affinity; public uint PriorityClass; public uint SchedulingClass;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct IO_COUNTERS
        {
            public ulong ReadOperationCount, WriteOperationCount, OtherOperationCount;
            public ulong ReadTransferCount, WriteTransferCount, OtherTransferCount;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct JOBOBJECT_EXTENDED_LIMIT_INFORMATION
        {
            public JOBOBJECT_BASIC_LIMIT_INFORMATION BasicLimitInformation; public IO_COUNTERS IoInfo;
            public UIntPtr ProcessMemoryLimit; public UIntPtr JobMemoryLimit;
            public UIntPtr PeakProcessMemoryUsed; public UIntPtr PeakJobMemoryUsed;
        }

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        internal static extern IntPtr CreateJobObject(IntPtr attributes, string name);
        [DllImport("kernel32.dll", SetLastError = true)]
        internal static extern bool SetInformationJobObject(IntPtr job, int infoClass, ref JOBOBJECT_EXTENDED_LIMIT_INFORMATION info, uint length);
        [DllImport("kernel32.dll", SetLastError = true)]
        internal static extern bool QueryInformationJobObject(IntPtr job, int infoClass, out JOBOBJECT_EXTENDED_LIMIT_INFORMATION info, uint length, IntPtr returned);
        [DllImport("kernel32.dll", SetLastError = true)]
        internal static extern bool AssignProcessToJobObject(IntPtr job, IntPtr process);
        [DllImport("kernel32.dll", SetLastError = true)]
        internal static extern bool TerminateJobObject(IntPtr job, uint exitCode);
        [DllImport("kernel32.dll", SetLastError = true)]
        internal static extern bool CloseHandle(IntPtr handle);
    }
}
```
Struct và cờ ở trên giống hệt helper trong `local-sandbox-smoke-test.ps1`, vốn đã được chạy thử thành công trên Windows 11 x64. Nếu sửa ở một bên, nhớ sửa cả bên kia.

## 5. Infrastructure — ProcessRunner (Job Object + chạy dưới tài khoản runner)

```csharp
internal static class CommandLine
{
    // Quy tắc quote của CommandLineToArgvW (.NET Framework không có ProcessStartInfo.ArgumentList)
    public static string Escape(IEnumerable<string> args) { return string.Join(" ", args.Select(Quote)); }

    internal static string Quote(string arg)
    {
        if (arg == null) throw new ArgumentNullException("arg");
        if (arg.Length > 0 && arg.IndexOfAny(new[] { ' ', '\t', '\n', '\v', '"' }) < 0) return arg;

        var sb = new StringBuilder("\"");
        var backslashes = 0;
        foreach (var c in arg)
        {
            if (c == '\\') { backslashes++; continue; }
            if (c == '"') { sb.Append('\\', backslashes * 2 + 1).Append('"'); }
            else { sb.Append('\\', backslashes).Append(c); }
            backslashes = 0;
        }
        sb.Append('\\', backslashes * 2).Append('"');
        return sb.ToString();
    }
}

internal sealed class ProcessResult
{
    public int ExitCode { get; set; }
    public string Stdout { get; set; }
    public string Stderr { get; set; }
    public bool TimedOut { get; set; }
    public bool OutputTruncated { get; set; }
    public long PeakMemoryBytes { get; set; }
    public int ElapsedMs { get; set; }
}

internal sealed class ProcessRunner
{
    private readonly RunnerCredentials _credentials;   // null = chạy dưới user của worker (chỉ demo)
    public ProcessRunner(RunnerCredentials credentials) { _credentials = credentials; }

    public async Task<ProcessResult> RunAsync(string exe, IReadOnlyList<string> args, string workDir, string stdin,
        int timeoutMs, int maxOutputBytes, JobLimits limits, CancellationToken ct)
    {
        var psi = new ProcessStartInfo(exe, CommandLine.Escape(args))
        {
            UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = workDir,
            RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
            StandardOutputEncoding = new UTF8Encoding(false), StandardErrorEncoding = new UTF8Encoding(false)
        };
        psi.EnvironmentVariables["PYTHONIOENCODING"] = "utf-8";
        // brik-runner không ghi được vào %TEMP% của user chạy worker → g++/csc lỗi file tạm. Trỏ TEMP về slot.
        psi.EnvironmentVariables["TEMP"] = workDir;
        psi.EnvironmentVariables["TMP"] = workDir;
        if (_credentials != null)
        {
            psi.UserName = _credentials.UserName;      // CreateProcessWithLogonW
            psi.Password = _credentials.Password;      // SecureString
            psi.LoadUserProfile = false;
        }

        using (var job = new JobObject(limits))
        using (var p = new Process { StartInfo = psi, EnableRaisingEvents = true })
        {
            var exited = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            p.Exited += (s, e) => exited.TrySetResult(true);

            var sw = Stopwatch.StartNew();
            p.Start();
            try { job.Assign(p); }
            catch { try { p.Kill(); } catch (InvalidOperationException) { } throw; }

            // Đọc stdout/stderr SONG SONG với việc ghi stdin để tránh deadlock khi pipe đầy
            var stdoutTask = ReadCappedAsync(p.StandardOutput.BaseStream, maxOutputBytes);
            var stderrTask = ReadCappedAsync(p.StandardError.BaseStream, 64 * 1024);
            var stdinTask = WriteStdinAsync(p, stdin ?? string.Empty);

            var finishedInTime = await Task.WhenAny(exited.Task, Task.Delay(timeoutMs, ct)) == exited.Task;
            if (!finishedInTime) job.Terminate();          // diệt mọi process trong job
            p.WaitForExit();
            sw.Stop();
            ct.ThrowIfCancellationRequested();

            try { await stdinTask; } catch (IOException) { }   // process đóng pipe sớm: bình thường
            var stdout = await stdoutTask;
            var stderr = await stderrTask;

            return new ProcessResult
            {
                ExitCode = p.ExitCode, TimedOut = !finishedInTime,
                Stdout = stdout.Item1, OutputTruncated = stdout.Item2, Stderr = stderr.Item1,
                PeakMemoryBytes = job.PeakProcessMemoryBytes, ElapsedMs = (int)sw.ElapsedMilliseconds
            };
        }
    }

    private static async Task WriteStdinAsync(Process p, string input)
    {
        using (var w = p.StandardInput) { await w.WriteAsync(input); }
    }

    // Đọc tối đa maxBytes; phần dư vẫn được đọc rồi bỏ để process không bị block vì pipe đầy
    private static async Task<Tuple<string, bool>> ReadCappedAsync(Stream s, int maxBytes)
    {
        var kept = new MemoryStream();
        var buffer = new byte[8192];
        var truncated = false;
        int n;
        while ((n = await s.ReadAsync(buffer, 0, buffer.Length)) > 0)
        {
            var room = maxBytes - (int)kept.Length;
            if (room > 0) kept.Write(buffer, 0, Math.Min(room, n));
            if (n > room) truncated = true;
        }
        return Tuple.Create(new UTF8Encoding(false).GetString(kept.ToArray()), truncated);
    }
}

internal sealed class RunnerCredentials
{
    public RunnerCredentials(string userName, SecureString password) { UserName = userName; Password = password; }
    public string UserName { get; private set; }
    public SecureString Password { get; private set; }

    public static RunnerCredentials FromAppSettings(NameValueCollection s)
    {
        var user = s["Judge:RunnerUser"];
        if (string.IsNullOrEmpty(user)) return null;                       // chế độ demo tối thiểu
        var pw = new SecureString();
        foreach (var c in s["Judge:RunnerPassword"] ?? string.Empty) pw.AppendChar(c);
        pw.MakeReadOnly();
        return new RunnerCredentials(user, pw);
    }
}
```

## 6. Infrastructure — toolchain profiles (Strategy)

```csharp
public interface ILanguageProfile   // Application/Judging
{
    Language Language { get; }
    string SourceFileName { get; }                                        // main.py / main.cpp / main.cs
    ToolCommand Compile(string judgeRoot, string slotDir);               // null nếu thông dịch
    ToolCommand Run(string judgeRoot, string slotDir);
}

public sealed class ToolCommand
{
    public ToolCommand(string exe, params string[] args) { Exe = exe; Args = args; }
    public string Exe { get; private set; }
    public IReadOnlyList<string> Args { get; private set; }
}

internal sealed class PythonProfile : ILanguageProfile
{
    public Language Language { get { return Language.Python; } }
    public string SourceFileName { get { return "main.py"; } }
    public ToolCommand Compile(string root, string slot) { return null; }
    public ToolCommand Run(string root, string slot)
    {
        // -I: isolated (bỏ biến môi trường PYTHON*, site-packages của user); -B: không ghi .pyc
        return new ToolCommand(Path.Combine(root, @"python\python.exe"), "-I", "-B", Path.Combine(slot, "main.py"));
    }
}

internal sealed class CppProfile : ILanguageProfile
{
    public Language Language { get { return Language.Cpp; } }
    public string SourceFileName { get { return "main.cpp"; } }
    public ToolCommand Compile(string root, string slot)
    {
        // -static: main.exe không phụ thuộc DLL của MinGW trên PATH
        return new ToolCommand(Path.Combine(root, @"mingw\bin\g++.exe"),
            "-O2", "-std=c++17", "-static", "-o", Path.Combine(slot, "main.exe"), Path.Combine(slot, "main.cpp"));
    }
    public ToolCommand Run(string root, string slot) { return new ToolCommand(Path.Combine(slot, "main.exe")); }
}

internal sealed class CSharpProfile : ILanguageProfile
{
    public Language Language { get { return Language.CSharp; } }
    public string SourceFileName { get { return "main.cs"; } }
    public ToolCommand Compile(string root, string slot)
    {
        // csc của Roslyn (package Microsoft.Net.Compilers.Toolset, thư mục tasks\net472). Chương trình chạy trên .NET Framework 4.x.
        return new ToolCommand(Path.Combine(root, @"roslyn\csc.exe"),
            "-nologo", "-optimize+", "-langversion:latest", "-target:exe",
            "-out:" + Path.Combine(slot, "main.exe"), Path.Combine(slot, "main.cs"));
    }
    public ToolCommand Run(string root, string slot) { return new ToolCommand(Path.Combine(slot, "main.exe")); }
}
```
Tên file chạy luôn là `slots\N\main.exe`, cố định theo slot. Nhờ vậy firewall chặn được bằng đường dẫn chương trình: Windows Firewall không hỗ trợ wildcard, nên không thể dùng thư mục tạm có tên ngẫu nhiên.

## 7. Infrastructure — SlotPool, LocalProcessCodeRunner & session

```csharp
internal sealed class SlotPool
{
    private readonly ConcurrentBag<int> _free;
    private readonly SemaphoreSlim _available;
    public SlotPool(int slots) { _free = new ConcurrentBag<int>(Enumerable.Range(0, slots)); _available = new SemaphoreSlim(slots, slots); }

    public async Task<int> RentAsync(CancellationToken ct)
    {
        await _available.WaitAsync(ct);
        int slot; _free.TryTake(out slot);
        return slot;
    }

    public void Return(int slot) { _free.Add(slot); _available.Release(); }
}

internal sealed class LocalProcessCodeRunner : ICodeRunner
{
    private readonly ILanguageProfileFactory _profiles;
    private readonly ProcessRunner _proc;
    private readonly SlotPool _slots;
    private readonly JudgeOptions _opt;

    public LocalProcessCodeRunner(ILanguageProfileFactory profiles, ProcessRunner proc, SlotPool slots, JudgeOptions opt)
    { _profiles = profiles; _proc = proc; _slots = slots; _opt = opt; }

    public async Task<ISandboxSession> StartAsync(Language language, string sourceCode, SandboxLimits limits, CancellationToken ct)
    {
        var profile = _profiles.Get(language);
        var slot = await _slots.RentAsync(ct);
        var slotDir = Path.Combine(_opt.JudgeRoot, "slots", slot.ToString(CultureInfo.InvariantCulture));
        try
        {
            CleanDirectory(slotDir);                                       // không rò dữ liệu từ job trước
            File.WriteAllText(Path.Combine(slotDir, profile.SourceFileName), sourceCode, new UTF8Encoding(false));
            return new LocalSandboxSession(slot, slotDir, profile, limits, _proc, _slots, _opt);
        }
        catch
        {
            _slots.Return(slot);
            throw;
        }
    }

    internal static void CleanDirectory(string dir)
    {
        foreach (var f in Directory.GetFiles(dir)) File.Delete(f);
        foreach (var d in Directory.GetDirectories(dir)) Directory.Delete(d, true);
    }
}

internal sealed class LocalSandboxSession : ISandboxSession
{
    private readonly int _slot;
    private readonly string _slotDir;
    private readonly ILanguageProfile _profile;
    private readonly SandboxLimits _limits;
    private readonly ProcessRunner _proc;
    private readonly SlotPool _slots;
    private readonly JudgeOptions _opt;

    public LocalSandboxSession(int slot, string slotDir, ILanguageProfile profile, SandboxLimits limits,
                               ProcessRunner proc, SlotPool slots, JudgeOptions opt)
    { _slot = slot; _slotDir = slotDir; _profile = profile; _limits = limits; _proc = proc; _slots = slots; _opt = opt; }

    public async Task<CompileResult> CompileAsync(CancellationToken ct)
    {
        var cmd = _profile.Compile(_opt.JudgeRoot, _slotDir);
        if (cmd == null) return CompileResult.NotNeeded;

        // Compile cũng chạy dưới tài khoản runner: code nguồn không tin cậy
        // (vd. #include "D:/.../ConnectionStrings.config" sẽ in nội dung file trong thông báo lỗi).
        var limits = new JobLimits { MemoryBytes = 1024L * 1024 * 1024, ActiveProcesses = 8, CpuTimeMs = _opt.CompileTimeoutMs };
        var r = await _proc.RunAsync(cmd.Exe, cmd.Args, _slotDir, null, _opt.CompileTimeoutMs, 64 * 1024, limits, ct);
        if (r.TimedOut) return new CompileResult(false, "Compilation timed out.");

        var message = (r.Stderr + "\n" + r.Stdout).Replace(_slotDir + "\\", "").Replace(_opt.JudgeRoot, "").Trim();
        return new CompileResult(r.ExitCode == 0, Truncate(message, 4096));
    }

    public async Task<RunResult> RunAsync(string stdin, CancellationToken ct)
    {
        var cmd = _profile.Run(_opt.JudgeRoot, _slotDir);
        var memoryBytes = (long)_limits.MemoryLimitMb * 1024 * 1024;
        var limits = new JobLimits { MemoryBytes = memoryBytes, ActiveProcesses = 1, CpuTimeMs = _limits.TimeLimitMs + 1000 };

        var r = await _proc.RunAsync(cmd.Exe, cmd.Args, _slotDir, stdin,
                                     _limits.TimeLimitMs + _opt.ExecOverheadMs, _limits.MaxOutputBytes, limits, ct);
        return new RunResult
        {
            TimedOut = r.TimedOut,
            ExitCode = r.ExitCode,
            // Vượt RAM của job → cấp phát thất bại → chương trình chết với exit ≠ 0 (MemoryError, bad_alloc...).
            // Heuristic: exit ≠ 0 và đỉnh bộ nhớ ≥ 90% giới hạn ⇒ MLE. Ghi rõ trong báo cáo.
            OutOfMemory = !r.TimedOut && r.ExitCode != 0 && r.PeakMemoryBytes >= memoryBytes * 9 / 10,
            Stdout = r.Stdout, OutputTruncated = r.OutputTruncated, TimeMs = r.ElapsedMs
        };
    }

    private static string Truncate(string s, int max) { return s == null || s.Length <= max ? s : s.Substring(0, max) + "…"; }

    public void Dispose()
    {
        try { LocalProcessCodeRunner.CleanDirectory(_slotDir); }
        catch (IOException) { }                 // file còn bị giữ: sẽ được dọn ở lần thuê slot sau
        catch (UnauthorizedAccessException) { }
        finally { _slots.Return(_slot); }
    }
}
```
- Khi một bài được ghép xong có thể tràn cấp phát trước khi chạm 90% giới hạn (ví dụ xin một khối lớn một lần), heuristic sẽ ra RuntimeError. Điều này chấp nhận được, nhưng phải ghi trong báo cáo.
- `TimeMs` là wall-clock, gồm cả thời gian khởi động interpreter (Python ~30–60ms). Vì vậy `timeout thực tế = TimeLimitMs + Judge:ExecOverheadMs`.

## 8. BRIK.JudgeWorker — vòng lặp poll + khôi phục

```csharp
// BRIK.JudgeWorker/Program.cs
internal static class Program
{
    private static int Main()
    {
        var cts = new CancellationTokenSource();
        Console.CancelKeyPress += (s, e) => { e.Cancel = true; cts.Cancel(); };

        var cs = ConfigurationManager.ConnectionStrings["Default"].ConnectionString;
        var services = new ServiceCollection();
        services.AddApplication();
        services.AddInfrastructure(cs);
        services.AddJudging(JudgeOptions.FromAppSettings(ConfigurationManager.AppSettings),
                            RunnerCredentials.FromAppSettings(ConfigurationManager.AppSettings));
        services.AddSingleton<ICurrentUser, SystemCurrentUser>();   // worker không có người dùng đăng nhập
        services.AddSingleton<JudgeWorker>();

        using (var root = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true }))
        {
            Console.WriteLine("BRIK.JudgeWorker started. Ctrl+C to stop.");
            try { root.GetRequiredService<JudgeWorker>().RunAsync(cts.Token).GetAwaiter().GetResult(); }
            catch (OperationCanceledException) { }
        }
        return 0;
    }
}

internal sealed class JudgeWorker
{
    private readonly IServiceProvider _root;
    private readonly JudgeOptions _opt;
    public JudgeWorker(IServiceProvider root, JudgeOptions opt) { _root = root; _opt = opt; }

    public async Task RunAsync(CancellationToken ct)
    {
        await RecoverAsync(ct);
        var running = new List<Task>();

        while (!ct.IsCancellationRequested)
        {
            running.RemoveAll(t => t.IsCompleted);
            var free = _opt.Slots - running.Count;              // số job song song = số slot
            if (free > 0)
            {
                IReadOnlyList<int> ids;
                using (var scope = _root.CreateScope())
                    ids = await scope.ServiceProvider.GetRequiredService<IJudgeQueue>().ClaimPendingAsync(free, ct);

                foreach (var id in ids)
                {
                    var submissionId = id;
                    running.Add(Task.Run(() => JudgeOneAsync(submissionId, ct)));
                }
                if (ids.Count > 0) continue;
            }
            try { await Task.Delay(_opt.PollIntervalMs, ct); } catch (OperationCanceledException) { break; }
        }
        await Task.WhenAll(running);
    }

    // Worker chết giữa chừng → job Running bị kẹt → trả về Pending. Giả định chỉ có 1 worker.
    private async Task RecoverAsync(CancellationToken ct)
    {
        using (var scope = _root.CreateScope())
        {
            var n = await scope.ServiceProvider.GetRequiredService<IJudgeQueue>().RequeueRunningAsync(ct);
            if (n > 0) Console.WriteLine("Requeued " + n + " stuck submission(s).");
        }
    }

    private async Task JudgeOneAsync(int submissionId, CancellationToken ct)
    {
        try
        {
            using (var scope = _root.CreateScope())   // mỗi job một DbContext
                await scope.ServiceProvider.GetRequiredService<IJudgeSubmissionHandler>().HandleAsync(submissionId, ct);
        }
        catch (OperationCanceledException) { /* đang tắt: job sẽ được Requeue ở lần khởi động sau */ }
        catch (Exception ex)
        {
            Console.Error.WriteLine("Judge failed for submission " + submissionId + ": " + ex);
            using (var scope = _root.CreateScope())
                await scope.ServiceProvider.GetRequiredService<IJudgeSubmissionHandler>().MarkInternalErrorAsync(submissionId, CancellationToken.None);
        }
    }
}

// Application: điều phối 1 job (load → judge → Complete → Save)
public sealed class JudgeSubmissionHandler : IJudgeSubmissionHandler
{
    // ctor inject: ISubmissionRepository, IProblemRepository, IJudgeService, IUnitOfWork, IClock, JudgeLimitsOptions
    public async Task HandleAsync(int submissionId, CancellationToken ct)
    {
        var submission = await _submissions.GetByIdAsync(submissionId, ct);
        var problem = await _problems.GetByIdAsync(submission.ProblemId, ct);       // kèm TestCases
        var tests = problem.TestCases
            .Where(t => submission.Kind == SubmissionKind.Submit || !t.IsHidden)    // Chạy thử: chỉ test mẫu
            .Select(t => new JudgeTestCase(t.Order, t.Input, t.ExpectedOutput, t.IsHidden)).ToList();
        var limits = new SandboxLimits(problem.TimeLimitMs, problem.MemoryLimitMb, _limits.MaxOutputBytes);

        var o = await _judge.JudgeAsync(submission.Language, problem.Signature, submission.SourceCode, tests, limits, ct);
        submission.Complete(o.Verdict, o.Passed, o.Total, o.RuntimeMs, o.FailedSampleOrder, o.CompileOutput, _clock.UtcNow);
        await _uow.SaveChangesAsync(ct);
    }
}
```

## 9. Đăng ký DI (Infrastructure)

```csharp
public static IServiceCollection AddJudging(this IServiceCollection services, JudgeOptions options, RunnerCredentials credentials)
{
    services.AddSingleton(options);
    services.AddSingleton(new ProcessRunner(credentials));
    services.AddSingleton(new SlotPool(options.Slots));
    services.AddSingleton<ILanguageProfile, PythonProfile>();
    services.AddSingleton<ILanguageProfile, CppProfile>();
    services.AddSingleton<ILanguageProfile, CSharpProfile>();
    services.AddSingleton<ILanguageProfileFactory, LanguageProfileFactory>();
    services.AddCodeTemplates();                                   // ICodeTemplateGenerator x3
    services.AddSingleton<ICodeRunner, LocalProcessCodeRunner>();
    services.AddScoped<IJudgeService, JudgeService>();
    services.AddScoped<IJudgeQueue, SqlJudgeQueue>();             // ClaimPendingAsync / RequeueRunningAsync (ef6-data)
    services.AddScoped<IJudgeSubmissionHandler, JudgeSubmissionHandler>();
    return services;
}
```
Project web **chỉ** gọi `AddCodeTemplates()` (để hiện hàm mẫu trong editor), **không** gọi `AddJudging`.
Khi worker chạy với tài khoản runner, phải cảnh báo ngay lúc khởi động nếu `RunnerCredentials == null`: in dòng "DEMO MODE: submissions run as <current user>".

## 10. Unit test (không cần toolchain)

`JudgeService.Classify` và `CommandLine` là `internal`. Thêm `<InternalsVisibleTo Include="BRIK.Tests" />` vào `BRIK.Application.csproj` và `BRIK.Infrastructure.csproj`.

```csharp
public class JudgeServiceTests
{
    private sealed class FakeSession : ISandboxSession
    {
        private readonly Queue<RunResult> _runs;
        private readonly CompileResult _compile;
        public FakeSession(CompileResult compile, params RunResult[] runs) { _compile = compile; _runs = new Queue<RunResult>(runs); }
        public Task<CompileResult> CompileAsync(CancellationToken ct) { return Task.FromResult(_compile); }
        public Task<RunResult> RunAsync(string stdin, CancellationToken ct) { return Task.FromResult(_runs.Dequeue()); }
        public void Dispose() { }
    }

    private sealed class FakeRunner : ICodeRunner
    {
        private readonly ISandboxSession _session;
        public FakeRunner(ISandboxSession s) { _session = s; }
        public Task<ISandboxSession> StartAsync(Language l, string src, SandboxLimits lim, CancellationToken ct) { return Task.FromResult(_session); }
    }

    private static RunResult Ok(string stdout) { return new RunResult { ExitCode = 0, Stdout = stdout, TimeMs = 5 }; }

    private static JudgeService Sut(ISandboxSession s)
    {
        var gen = Substitute.For<ICodeTemplateGenerator>();
        gen.Language.Returns(Language.Python);
        gen.BuildProgram(Arg.Any<FunctionSignature>(), Arg.Any<string>()).Returns(ci => ci.ArgAt<string>(1));
        return new JudgeService(new FakeRunner(s), new[] { gen });
    }

    private static readonly IReadOnlyList<JudgeTestCase> TwoTests = new[]
    {
        new JudgeTestCase(1, "1 2", "3", isHidden: false),
        new JudgeTestCase(2, "5 5", "10", isHidden: true)
    };

    [Fact]
    public async Task AllCorrect_IsAccepted()
    {
        var o = await Sut(new FakeSession(CompileResult.NotNeeded, Ok("3\n"), Ok("10"))).JudgeAsync(
            Language.Python, null, "code", TwoTests, new SandboxLimits(1000, 256, 1024), CancellationToken.None);
        Assert.Equal(Verdict.Accepted, o.Verdict);
    }

    [Fact]
    public async Task WrongOnHiddenTest_DoesNotRevealOrder()
    {
        var o = await Sut(new FakeSession(CompileResult.NotNeeded, Ok("3"), Ok("11"))).JudgeAsync(
            Language.Python, null, "code", TwoTests, new SandboxLimits(1000, 256, 1024), CancellationToken.None);
        Assert.Equal(Verdict.WrongAnswer, o.Verdict);
        Assert.Null(o.FailedSampleOrder);
    }

    [Theory]
    [InlineData(true, false, 0, Verdict.TimeLimitExceeded)]
    [InlineData(false, true, 1, Verdict.MemoryLimitExceeded)]
    [InlineData(false, false, 1, Verdict.RuntimeError)]
    public void Classify_FailureModes(bool timedOut, bool oom, int exitCode, Verdict expected)
    {
        var r = new RunResult { TimedOut = timedOut, OutOfMemory = oom, ExitCode = exitCode, Stdout = "" };
        Assert.Equal(expected, JudgeService.Classify(r, "x"));
    }
}

public class CommandLineTests
{
    [Theory]
    [InlineData("abc", "abc")]
    [InlineData("a b", "\"a b\"")]
    [InlineData("a\"b", "\"a\\\"b\"")]
    [InlineData("C:\\dir\\", "C:\\dir\\")]
    [InlineData("C:\\my dir\\", "\"C:\\my dir\\\\\"")]
    [InlineData("", "\"\"")]
    public void Quote_FollowsWindowsRules(string input, string expected)
    {
        Assert.Equal(expected, CommandLine.Quote(input));
    }
}

// Integration thật: cần toolchain ở C:\brik-judge (chạy setup-local-judge.ps1 trước)
[Trait("Category", "Judge")]
public class LocalProcessCodeRunnerTests
{
    [Fact]
    public async Task Python_InfiniteLoop_IsTimeLimitExceeded()
    {
        var judge = TestJudgeFactory.CreateLocal();   // LocalProcessCodeRunner + profiles thật
        var o = await judge.JudgeAsync(Language.Python, JudgeFixtures.EchoSignature, "while True: pass",
                                       JudgeFixtures.OneTest, new SandboxLimits(1000, 256, 1 << 20), CancellationToken.None);
        Assert.Equal(Verdict.TimeLimitExceeded, o.Verdict);
    }
}
```
