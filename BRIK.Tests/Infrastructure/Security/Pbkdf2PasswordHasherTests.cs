using System;
using BRIK.Domain.Entities;
using BRIK.Infrastructure.Security;
using Xunit;

namespace BRIK.Tests.Infrastructure.Security
{
    public sealed class Pbkdf2PasswordHasherTests
    {
        [Fact]
        public void Hash_ThenVerify_WithCorrectPassword_ReturnsTrue()
        {
            var hasher = new Pbkdf2PasswordHasher();

            string hash = hasher.Hash("StrongPass#2026");

            Assert.True(hasher.Verify("StrongPass#2026", hash));
            Assert.True(hash.Length <= User.MaxPasswordHashLength);
        }

        [Fact]
        public void Hash_SamePasswordTwice_ProducesDifferentSaltsAndHashes()
        {
            var hasher = new Pbkdf2PasswordHasher();

            string hash1 = hasher.Hash("SamePassword123!");
            string hash2 = hasher.Hash("SamePassword123!");

            Assert.NotEqual(hash1, hash2);
            Assert.True(hasher.Verify("SamePassword123!", hash1));
            Assert.True(hasher.Verify("SamePassword123!", hash2));
        }

        [Fact]
        public void Hash_UsesSha256AndAtLeast200000IterationsByDefault()
        {
            var hasher = new Pbkdf2PasswordHasher();

            string[] parts = hasher.Hash("MySecret!1").Split('$');

            Assert.Equal(5, parts.Length);
            Assert.Equal("PBKDF2", parts[0]);
            Assert.Equal("SHA256", parts[1]);
            Assert.True(int.Parse(parts[2]) >= 200000);
        }

        [Fact]
        public void Verify_WithWrongPassword_ReturnsFalse()
        {
            var hasher = new Pbkdf2PasswordHasher();
            string hash = hasher.Hash("CorrectPassword1!");

            Assert.False(hasher.Verify("WrongPassword1!", hash));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("not-a-valid-hash")]
        [InlineData("PBKDF2$SHA256$100000$invalid_base64$invalid_base64")]
        [InlineData("PBKDF2$SHA1$100000$AAAAAAAAAAAAAAAAAAAAAA==$AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=")]
        [InlineData("PBKDF2$SHA256$5000$AAAAAAAAAAAAAAAAAAAAAA==$AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=")]
        [InlineData("PBKDF2$SHA256$100000$AAAA$AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=")]
        public void Verify_WithMalformedOrWeakStoredHash_ReturnsFalse(string storedHash)
        {
            var hasher = new Pbkdf2PasswordHasher();

            Assert.False(hasher.Verify("AnyPassword1!", storedHash));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public void Verify_WithNullOrEmptyPassword_ReturnsFalse(string password)
        {
            var hasher = new Pbkdf2PasswordHasher();
            string hash = hasher.Hash("ValidPassword1!");

            Assert.False(hasher.Verify(password, hash));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public void Hash_WithNullOrEmptyPassword_ThrowsArgumentException(string password)
        {
            var hasher = new Pbkdf2PasswordHasher();

            Assert.Throws<ArgumentException>(() => hasher.Hash(password));
        }

        [Fact]
        public void Constructor_WithIterationsBelowMinimum_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new Pbkdf2PasswordHasher(99999));
        }
    }
}
