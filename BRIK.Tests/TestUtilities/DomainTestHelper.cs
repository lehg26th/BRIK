using System;
using System.Reflection;
using BRIK.Domain.Common;
using Xunit;

namespace BRIK.Tests.TestUtilities
{
    internal static class DomainTestHelper
    {
        public static readonly DateTime Now = new DateTime(2025, 1, 15, 10, 0, 0, DateTimeKind.Utc);

        /// <summary>Simulates a persisted entity (Id has a protected setter; EF sets it in production).</summary>
        public static T WithId<T>(this T entity, int id) where T : BaseEntity
        {
            typeof(BaseEntity).GetProperty("Id", BindingFlags.Instance | BindingFlags.Public)
                .SetValue(entity, id, null);
            return entity;
        }

        public static void AssertCode(string expectedCode, Action action)
        {
            var ex = Assert.Throws<DomainException>(action);
            Assert.Equal(expectedCode, ex.Code);
        }
    }
}
