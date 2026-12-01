namespace BRIK.Application.Problems.Signatures
{
    /// <summary>Stable <see cref="Common.Error.Code"/> values for BR-24/BR-25 failures (tests, logs, UI field mapping).</summary>
    public static class SignatureErrorCodes
    {
        /// <summary>BR-24: the function signature JSON is invalid (UC E4 "Chữ ký hàm không hợp lệ").</summary>
        public const string SignatureInvalid = "Signature.Invalid";

        /// <summary>BR-25: a test case input does not match the signature parameters.</summary>
        public const string TestCaseInvalidInput = "TestCase.InvalidInput";

        /// <summary>BR-25: a test case expected output does not match the signature return type.</summary>
        public const string TestCaseInvalidExpectedOutput = "TestCase.InvalidExpectedOutput";
    }
}
