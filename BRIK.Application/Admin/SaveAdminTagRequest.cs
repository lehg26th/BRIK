namespace BRIK.Application.Admin
{
    public sealed class SaveAdminTagRequest
    {
        public SaveAdminTagRequest(string name)
        {
            Name = name;
        }

        public string Name { get; private set; }
    }
}
