using System;
using BRIK.Domain.Common;

namespace BRIK.Domain.Entities
{
    /// <summary>
    /// Test case owned by the <see cref="Problem"/> aggregate. Created and changed only through
    /// Problem methods, which enforce Order uniqueness (BR-18) and the publish invariant (BR-17).
    /// </summary>
    public class TestCase : BaseEntity
    {
        public const int MinOrder = 1;

        protected TestCase() { }   // EF6

        /// <summary>FK to the owning problem; set by EF when the problem is saved.</summary>
        public int ProblemId { get; private set; }

        public string Input { get; private set; }
        public string ExpectedOutput { get; private set; }

        /// <summary>Hidden tests are visible only to Admin and the judge (BR-19).</summary>
        public bool IsHidden { get; private set; }

        /// <summary>Execution/display order, unique within a problem (BR-18).</summary>
        public int Order { get; private set; }

        public bool IsSample
        {
            get { return !IsHidden; }
        }

        internal static TestCase Create(int problemId, string input, string expectedOutput, bool isHidden, int order, DateTime now)
        {
            var testCase = new TestCase { ProblemId = problemId, CreatedAt = now };
            testCase.Apply(input, expectedOutput, isHidden, order);
            return testCase;
        }

        internal void Update(string input, string expectedOutput, bool isHidden, int order)
        {
            Apply(input, expectedOutput, isHidden, order);
        }

        private void Apply(string input, string expectedOutput, bool isHidden, int order)
        {
            // Data is kept verbatim: whitespace can be significant to the program under test.
            Input = Guard.RequiredVerbatim(input, "Input");
            ExpectedOutput = Guard.RequiredVerbatim(expectedOutput, "Expected output");
            IsHidden = isHidden;
            Order = Guard.InRange(order, MinOrder, int.MaxValue, "Order");
        }
    }
}
