using System.Collections.Generic;
using BRIK.Application.Problems.Signatures;
using BRIK.Domain.Entities;

namespace BRIK.Application.Judging
{
    /// <summary>Nộp bài (Kind = Submit): every test case, sample and hidden (F-24).</summary>
    public sealed class SubmitJudge : JudgeTemplate
    {
        public SubmitJudge(ICodeRunner runner, IJudgeProgramBuilder programBuilder, FunctionSignatureParser signatureParser)
            : base(runner, programBuilder, signatureParser)
        {
        }

        protected override IEnumerable<TestCase> SelectTests(Problem problem)
        {
            return problem.TestCases;
        }
    }
}
