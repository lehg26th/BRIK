namespace BRIK.Application.Problems.Signatures
{
    /// <summary>Stable <see cref="Common.Error.Code"/> values for signature/test case format failures (tests, logs, UI field mapping).</summary>
    public static class SignatureErrorCodes
    {
        /// <summary>The function signature JSON is invalid.</summary>
        public const string SignatureInvalid = "Signature.Invalid";

        /// <summary>A test case input does not match the signature parameters.</summary>
        public const string TestCaseInvalidInput = "TestCase.InvalidInput";

        /// <summary>A test case expected output does not match the signature return type.</summary>
        public const string TestCaseInvalidExpectedOutput = "TestCase.InvalidExpectedOutput";
    }
}
