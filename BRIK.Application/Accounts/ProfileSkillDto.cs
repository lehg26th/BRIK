namespace BRIK.Application.Accounts
{
    /// <summary>
    /// One algorithm skill on the profile: a tag and the number of distinct non-draft problems
    /// carrying that tag that the user solved via an Accepted Submit.
    /// </summary>
    public sealed class ProfileSkillDto
    {
        public string TagName { get; set; }

        public int SolvedCount { get; set; }
    }
}
