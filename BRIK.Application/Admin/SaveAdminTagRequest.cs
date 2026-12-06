namespace BRIK.Application.Admin
{
    /// <summary>Admin input for creating or renaming a tag (F-41).</summary>
    public sealed class SaveAdminTagRequest
    {
        public SaveAdminTagRequest(string name)
        {
            Name = name;
        }

        public string Name { get; private set; }
    }
}
