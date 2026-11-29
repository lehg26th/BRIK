using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BRIK.Application.Common;
using BRIK.Domain.Common;
using Xunit;

namespace BRIK.Tests.Application.Common
{
    public class DomainErrorMessagesTests
    {
        public static IEnumerable<object[]> AllCodes()
        {
            return typeof(DomainErrorCodes)
                .GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)
                .Where(f => f.IsLiteral && !f.IsInitOnly && f.FieldType == typeof(string))
                .Select(f => new object[] { (string)f.GetRawConstantValue() });
        }

        [Fact]
        public void AllCodes_ReflectionFindsCodes()
        {
            Assert.True(AllCodes().Count() >= 18);
        }

        [Theory]
        [MemberData(nameof(AllCodes))]
        public void EveryDomainErrorCode_IsMappedWithVietnameseMessage(string code)
        {
            Assert.True(DomainErrorMessages.IsMapped(code), code + " is not mapped");
            Assert.False(string.IsNullOrWhiteSpace(DomainErrorMessages.GetMessage(code)));
        }

        [Theory]
        [MemberData(nameof(AllCodes))]
        public void EveryDomainErrorCode_MessageDoesNotLeakRawCode(string code)
        {
            Assert.DoesNotContain(code, DomainErrorMessages.GetMessage(code));
        }

        [Theory]
        [InlineData(DomainErrorCodes.Required)]
        [InlineData(DomainErrorCodes.ProblemPublishRequiresTests)]
        [InlineData(DomainErrorCodes.CommentReplyDepth)]
        public void UserFacingCodes_HaveDedicatedMessage(string code)
        {
            Assert.NotEqual(DomainErrorMessages.FallbackMessage, DomainErrorMessages.GetMessage(code));
        }

        [Theory]
        [InlineData(DomainErrorCodes.General)]
        [InlineData(DomainErrorCodes.TagNotPersisted)]
        [InlineData(DomainErrorCodes.SubmissionInvalidTransition)]
        [InlineData(DomainErrorCodes.SubmissionInvalidResult)]
        public void InternalCodes_UseFallbackMessage(string code)
        {
            Assert.Equal(DomainErrorMessages.FallbackMessage, DomainErrorMessages.GetMessage(code));
        }

        [Theory]
        [InlineData("Something.Unknown")]
        [InlineData("")]
        [InlineData(null)]
        public void UnknownCode_UsesFallbackAndIsNotMapped(string code)
        {
            Assert.Equal(DomainErrorMessages.FallbackMessage, DomainErrorMessages.GetMessage(code));
            Assert.False(DomainErrorMessages.IsMapped(code));
        }

        [Fact]
        public void ToError_TestCaseNotFound_IsNotFound()
        {
            var error = DomainErrorMessages.ToError(new DomainException(DomainErrorCodes.TestCaseNotFound, "english"));
            Assert.Equal(ErrorType.NotFound, error.Type);
            Assert.Equal(DomainErrorCodes.TestCaseNotFound, error.Code);
        }

        [Fact]
        public void ToError_CommentNotAuthor_IsForbidden()
        {
            var error = DomainErrorMessages.ToError(new DomainException(DomainErrorCodes.CommentNotAuthor, "english"));
            Assert.Equal(ErrorType.Forbidden, error.Type);
        }

        [Theory]
        [InlineData(DomainErrorCodes.Required)]
        [InlineData(DomainErrorCodes.SlugInvalid)]
        [InlineData(DomainErrorCodes.ProblemPublishRequiresTests)]
        [InlineData(DomainErrorCodes.CommentDeleted)]
        public void ToError_OtherCodes_AreValidation(string code)
        {
            var error = DomainErrorMessages.ToError(new DomainException(code, "english"));
            Assert.Equal(ErrorType.Validation, error.Type);
            Assert.Equal(code, error.Code);
        }

        [Fact]
        public void ToError_DoesNotExposeEnglishExceptionMessage()
        {
            var error = DomainErrorMessages.ToError(new DomainException(DomainErrorCodes.Required, "Title is required."));
            Assert.DoesNotContain("Title is required.", error.Message);
        }

        [Fact]
        public void ToError_UnknownCode_FallsBackButKeepsCode()
        {
            var error = DomainErrorMessages.ToError(new DomainException("Weird.Code", "x"));
            Assert.Equal(ErrorType.Validation, error.Type);
            Assert.Equal("Weird.Code", error.Code);
            Assert.Equal(DomainErrorMessages.FallbackMessage, error.Message);
        }

        [Fact]
        public void ToError_Null_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => DomainErrorMessages.ToError(null));
        }
    }
}
