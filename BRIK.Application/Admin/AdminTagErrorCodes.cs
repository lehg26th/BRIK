namespace BRIK.Application.Admin
{
    /// <summary>Stable error codes for Admin tag create/rename/delete use cases (F-41, Q-28).</summary>
    public static class AdminTagErrorCodes
    {
        public const string NameRequired = "AdminTag.NameRequired";
        public const string NameTooLong = "AdminTag.NameTooLong";
        public const string NameDuplicate = "AdminTag.NameDuplicate";
        public const string TagNotFound = "AdminTag.TagNotFound";
    }
}
