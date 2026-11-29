namespace BRIK.Application.Abstractions
{
    /// <summary>
    /// One-way password hashing (PBKDF2 in Infrastructure, format "v1.&lt;iter&gt;.&lt;salt&gt;.&lt;key&gt;").
    /// Plaintext passwords never leave the service that calls this interface.
    /// </summary>
    public interface IPasswordHasher
    {
        string Hash(string password);

        /// <summary>Constant-time comparison; false for a malformed <paramref name="storedHash"/>.</summary>
        bool Verify(string password, string storedHash);
    }
}
