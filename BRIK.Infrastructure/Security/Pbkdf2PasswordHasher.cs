using System;
using System.Security.Cryptography;
using BRIK.Application.Abstractions;

namespace BRIK.Infrastructure.Security
{
    /// <summary>
    /// PBKDF2-SHA256 password hasher (A02 / NF-19): 16-byte random salt,
    /// >= 100,000 iterations, 32-byte subkey, constant-time verification.
    /// </summary>
    public sealed class Pbkdf2PasswordHasher : IPasswordHasher
    {
        public const int DefaultIterations = 200000;
        public const int MinIterations = 100000;
        public const int SaltSizeBytes = 16;
        public const int SubkeySizeBytes = 32;

        private const string Scheme = "PBKDF2";
        private const string Algorithm = "SHA256";

        private readonly int _iterations;

        public Pbkdf2PasswordHasher()
            : this(DefaultIterations)
        {
        }

        public Pbkdf2PasswordHasher(int iterations)
        {
            if (iterations < MinIterations)
            {
                throw new ArgumentOutOfRangeException(
                    "iterations",
                    "PBKDF2 iterations must be at least " + MinIterations + ".");
            }

            _iterations = iterations;
        }

        public string Hash(string password)
        {
            if (string.IsNullOrEmpty(password))
            {
                throw new ArgumentException("Password cannot be null or empty.", "password");
            }

            byte[] salt = new byte[SaltSizeBytes];
            using (var rng = new RNGCryptoServiceProvider())
            {
                rng.GetBytes(salt);
            }

            byte[] subkey = DeriveKey(password, salt, _iterations, SubkeySizeBytes);

            return string.Format(
                "{0}${1}${2}${3}${4}",
                Scheme,
                Algorithm,
                _iterations,
                Convert.ToBase64String(salt),
                Convert.ToBase64String(subkey));
        }

        public bool Verify(string password, string storedHash)
        {
            if (string.IsNullOrEmpty(password) || string.IsNullOrWhiteSpace(storedHash))
            {
                return false;
            }

            string[] parts = storedHash.Split('$');
            if (parts.Length != 5
                || !string.Equals(parts[0], Scheme, StringComparison.Ordinal)
                || !string.Equals(parts[1], Algorithm, StringComparison.Ordinal))
            {
                return false;
            }

            int iterations;
            if (!int.TryParse(parts[2], out iterations) || iterations < MinIterations)
            {
                return false;
            }

            byte[] salt;
            byte[] expectedSubkey;
            try
            {
                salt = Convert.FromBase64String(parts[3]);
                expectedSubkey = Convert.FromBase64String(parts[4]);
            }
            catch (FormatException)
            {
                return false;
            }

            if (salt.Length != SaltSizeBytes || expectedSubkey.Length == 0)
            {
                return false;
            }

            byte[] actualSubkey = DeriveKey(password, salt, iterations, expectedSubkey.Length);
            return FixedTimeEquals(actualSubkey, expectedSubkey);
        }

        private static byte[] DeriveKey(string password, byte[] salt, int iterations, int length)
        {
            using (var pbkdf2 = new Rfc2898DeriveBytes(password, salt, iterations, HashAlgorithmName.SHA256))
            {
                return pbkdf2.GetBytes(length);
            }
        }

        private static bool FixedTimeEquals(byte[] a, byte[] b)
        {
            if (a == null || b == null || a.Length != b.Length)
            {
                return false;
            }

            int diff = 0;
            for (int i = 0; i < a.Length; i++)
            {
                diff |= a[i] ^ b[i];
            }

            return diff == 0;
        }
    }
}
