using System.Collections.Generic;
using BRIK.Application.Problems.Signatures;
using BRIK.Domain.Entities;

namespace BRIK.Application.Judging
{
    /// <summary>Chạy thử (Kind = Run): sample tests only, never the hidden ones (F-22, BR-19).</summary>
    public sealed class RunJudge : JudgeTemplate
    {
        public RunJudge(ICodeRunner runner, IJudgeProgramBuilder programBuilder, FunctionSignatureParser signatureParser)
            : base(runner, programBuilder, signatureParser)
        {
        }

        protected override IEnumerable<TestCase> SelectTests(Problem problem)
        {
            return problem.SampleTests;
        }
    }
}
