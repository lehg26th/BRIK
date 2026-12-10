using BRIK.Domain.Common;

namespace BRIK.Application.Admin
{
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
