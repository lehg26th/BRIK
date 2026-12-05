using BRIK.Domain.Common;

namespace BRIK.Application.Admin
{
    /// <summary>Stable error codes for Admin test case add/update/delete use cases (F-19, UC-12, BR-18, BR-25, Q-31).</summary>
    public static class AdminTestCaseErrorCodes
    {
        public const string RequestRequired = "AdminTestCase.RequestRequired";
        public const string OrderInvalid = "AdminTestCase.OrderInvalid";
        public const string InputRequired = "AdminTestCase.InputRequired";
        public const string ExpectedOutputRequired = "AdminTestCase.ExpectedOutputRequired";
        public const string InvalidProblemSignature = "AdminTestCase.InvalidProblemSignature";
        public const string OrderDuplicate = DomainErrorCodes.TestCaseOrderDuplicate;
    }
}
