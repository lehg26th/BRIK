namespace BRIK.Application.Admin
{
    /// <summary>Admin input for adding or updating a test case (UC-12, F-19, BR-03c, BR-25).</summary>
    public sealed class SaveAdminTestCaseRequest
    {
        public SaveAdminTestCaseRequest(int order, string input, string expectedOutput, bool isHidden)
        {
            Order = order;
            Input = input;
            ExpectedOutput = expectedOutput;
            IsHidden = isHidden;
        }

        public int Order { get; private set; }
        public string Input { get; private set; }
        public string ExpectedOutput { get; private set; }
        public bool IsHidden { get; private set; }
    }
}
