using System;
using BRIK.Application.Common;
using Xunit;

namespace BRIK.Tests.Application.Common
{
    public class ResultTests
    {
        [Fact]
        public void Success_IsSuccessWithoutError()
        {
            var result = Result.Success();
            Assert.True(result.IsSuccess);
            Assert.False(result.IsFailure);
            Assert.Null(result.Error);
        }

        [Fact]
        public void Failure_CarriesError()
        {
            var error = Error.Forbidden();
            var result = Result.Failure(error);
            Assert.True(result.IsFailure);
            Assert.False(result.IsSuccess);
            Assert.Same(error, result.Error);
        }

        [Fact]
        public void Failure_WithNullError_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => Result.Failure(null));
        }

        [Fact]
        public void GenericSuccess_ExposesValue()
        {
            var result = Result<int>.Success(42);
            Assert.True(result.IsSuccess);
            Assert.Equal(42, result.Value);
            Assert.Null(result.Error);
        }

        [Fact]
        public void GenericSuccess_AllowsNullReferenceValue()
        {
            var result = Result<string>.Success(null);
            Assert.True(result.IsSuccess);
            Assert.Null(result.Value);
        }

        [Fact]
        public void GenericFailure_ValueThrows()
        {
            var result = Result<int>.Failure(Error.NotFound("Problem"));
            Assert.True(result.IsFailure);
            Assert.Throws<InvalidOperationException>(() => result.Value);
        }

        [Fact]
        public void GenericFailure_WithNullError_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => Result<int>.Failure(null));
        }

        [Fact]
        public void GenericResult_IsAResult()
        {
            Result result = Result<int>.Failure(Error.Forbidden());
            Assert.True(result.IsFailure);
        }
    }

    public class ErrorTests
    {
        [Theory]
        [InlineData(null, "m")]
        [InlineData("", "m")]
        [InlineData("  ", "m")]
        [InlineData("c", null)]
        [InlineData("c", "")]
        [InlineData("c", " ")]
        public void Constructor_BlankCodeOrMessage_Throws(string code, string message)
        {
            Assert.Throws<ArgumentException>(() => new Error(ErrorType.Validation, code, message));
        }

        [Fact]
        public void Factories_ProduceExpectedTypes()
        {
            Assert.Equal(ErrorType.Validation, Error.Validation("c", "m").Type);
            Assert.Equal(ErrorType.NotFound, Error.NotFound("Problem").Type);
            Assert.Equal("Problem.NotFound", Error.NotFound("Problem").Code);
            Assert.Equal(ErrorType.Forbidden, Error.Forbidden().Type);
            Assert.Equal(ErrorType.Conflict, Error.Conflict("c", "m").Type);
            Assert.Equal(ErrorType.RateLimited, Error.RateLimited("c", "m").Type);
        }
    }
}
