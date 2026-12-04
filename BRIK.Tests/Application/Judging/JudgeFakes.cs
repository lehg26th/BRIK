using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Application.Judging;
using BRIK.Domain.Entities;
using BRIK.Domain.Enums;
using BRIK.Domain.Interfaces;
using BRIK.Domain.ValueObjects;

namespace BRIK.Tests.Application.Judging
{
    internal sealed class FakeJudgeClock : IClock
    {
        public static readonly DateTime Fixed = new DateTime(2026, 6, 1, 8, 0, 0, DateTimeKind.Utc);
        public DateTime UtcNow { get { return Fixed; } }
    }

    internal sealed class FakeJudgeUnitOfWork : IUnitOfWork
    {
        public int SaveCount { get; private set; }

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken)
        {
            SaveCount++;
            return Task.FromResult(1);
        }
    }

    internal sealed class FakeJudgeSubmissionRepository : ISubmissionRepository
    {
        public Submission Stored { get; set; }
        public int GetCalls { get; private set; }

        public Task<Submission> GetByIdAsync(int id, CancellationToken cancellationToken)
        {
            GetCalls++;
            return Task.FromResult(Stored);
        }

        public void Add(Submission submission) { throw new NotImplementedException(); }
        public Task<int> CountSinceAsync(int userId, DateTime sinceUtc, CancellationToken cancellationToken) { throw new NotImplementedException(); }
        public Task<bool> HasAcceptedSubmitAsync(int userId, int problemId, CancellationToken cancellationToken) { throw new NotImplementedException(); }
    }

    internal sealed class FakeJudgeProblemRepository : IProblemRepository
    {
        public Problem Stored { get; set; }
        public int GetCalls { get; private set; }

        public Task<Problem> GetForUpdateAsync(int id, CancellationToken cancellationToken)
        {
            GetCalls++;
            return Task.FromResult(Stored);
        }

        public Task<bool> ExistsBySlugAsync(Slug slug, int? excludeProblemId, CancellationToken cancellationToken) { throw new NotImplementedException(); }
        public Task<bool> IsPublishedAsync(int id, CancellationToken cancellationToken) { throw new NotImplementedException(); }
        public void Add(Problem problem) { throw new NotImplementedException(); }
        public void DeleteTestCase(TestCase testCase) { throw new NotImplementedException(); }
    }

    /// <summary>Scripted sandbox session: records every stdin and whether it was disposed.</summary>
    internal sealed class FakeSandboxSession : ISandboxSession
    {
        public CompileResult Compile = CompileResult.NotNeeded;
        public Func<string, int, CancellationToken, RunResult> OnRun;
        public Func<CompileResult> OnCompile;
        public readonly List<string> Inputs = new List<string>();
        public int CompileCalls;
        public int DisposeCount;

        public Task<CompileResult> CompileAsync(CancellationToken ct)
        {
            CompileCalls++;
            return Task.FromResult(OnCompile != null ? OnCompile() : Compile);
        }

        public Task<RunResult> RunAsync(string stdin, CancellationToken ct)
        {
            Inputs.Add(stdin);
            return Task.FromResult(OnRun(stdin, Inputs.Count, ct));
        }

        public void Dispose()
        {
            DisposeCount++;
        }
    }

    internal sealed class FakeCodeRunner : ICodeRunner
    {
        public FakeSandboxSession Session = new FakeSandboxSession();
        public Exception StartException;
        public int StartCalls;
        public Language? LastLanguage;
        public string LastSource;
        public SandboxLimits LastLimits;

        public Task<ISandboxSession> StartAsync(Language language, string sourceCode, SandboxLimits limits, CancellationToken ct)
        {
            StartCalls++;
            LastLanguage = language;
            LastSource = sourceCode;
            LastLimits = limits;
            if (StartException != null) throw StartException;
            return Task.FromResult((ISandboxSession)Session);
        }
    }
}
