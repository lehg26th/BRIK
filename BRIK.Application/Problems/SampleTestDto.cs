namespace BRIK.Application.Problems
{
    /// <summary>
    /// Public sample test case DTO (IsHidden = false only, BR-19 / F-20).
    /// </summary>
    public sealed class SampleTestDto
    {
        public int Order { get; set; }
        public string Input { get; set; }
        public string ExpectedOutput { get; set; }
    }
}
