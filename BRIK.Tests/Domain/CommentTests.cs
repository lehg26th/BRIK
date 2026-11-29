using System;
using BRIK.Domain.Common;
using BRIK.Domain.Entities;
using BRIK.Tests.TestUtilities;
using Xunit;

namespace BRIK.Tests.Domain
{
    public class CommentTests
    {
        private static readonly DateTime T0 = DomainTestHelper.Now;
        private const int Author = 7;
        private const int Other = 8;

        private static Comment Root(int id = 100)
        {
            return Comment.Create(1, Author, "hello", T0).WithId(id);
        }

        [Fact]
        public void Create_Valid_IsRootNotDeleted()
        {
            var c = Comment.Create(1, Author, "  hi  ", T0);
            Assert.Equal("hi", c.Body);
            Assert.False(c.IsReply);
            Assert.Null(c.ParentId);
            Assert.False(c.IsDeleted);
            Assert.Null(c.EditedAt);
            Assert.Equal(T0, c.CreatedAt);
        }

        [Theory]
        [InlineData(0, 1)]
        [InlineData(1, 0)]
        [InlineData(-1, 1)]
        [InlineData(1, -1)]
        public void Create_NonPositiveIds_ThrowsInvalidValue(int problemId, int authorId)
        {
            DomainTestHelper.AssertCode(DomainErrorCodes.InvalidValue,
                () => Comment.Create(problemId, authorId, "x", T0));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Create_BlankBody_ThrowsRequired(string body)
        {
            DomainTestHelper.AssertCode(DomainErrorCodes.Required, () => Comment.Create(1, Author, body, T0));
        }

        [Fact]
        public void Create_Body2000Ok2001TooLong()
        {
            Assert.Equal(2000, Comment.Create(1, Author, new string('x', 2000), T0).Body.Length);
            DomainTestHelper.AssertCode(DomainErrorCodes.TooLong,
                () => Comment.Create(1, Author, new string('x', 2001), T0));
        }

        // ---- Reply BR-15 ----

        [Fact]
        public void Reply_ToSavedRoot_SetsParentAndInheritsProblem()
        {
            var root = Root(100);
            var reply = root.Reply(Other, "re", T0);
            Assert.True(reply.IsReply);
            Assert.Equal(100, reply.ParentId);
            Assert.Equal(root.ProblemId, reply.ProblemId);
            Assert.Equal(Other, reply.AuthorId);
        }

        [Fact]
        public void Reply_ToReply_ThrowsReplyDepth()
        {
            var reply = Root(100).Reply(Other, "re", T0).WithId(101);
            DomainTestHelper.AssertCode(DomainErrorCodes.CommentReplyDepth, () => reply.Reply(Author, "x", T0));
        }

        [Fact]
        public void Reply_ToDeletedRoot_ThrowsCommentDeleted()
        {
            var root = Root();
            root.Delete(Author, false);
            DomainTestHelper.AssertCode(DomainErrorCodes.CommentDeleted, () => root.Reply(Other, "x", T0));
        }

        [Fact]
        public void Reply_ToUnsavedComment_ThrowsInvalidValue()
        {
            var transient = Comment.Create(1, Author, "x", T0);
            DomainTestHelper.AssertCode(DomainErrorCodes.InvalidValue, () => transient.Reply(Other, "y", T0));
        }

        [Fact]
        public void Reply_BlankBody_ThrowsRequired()
        {
            DomainTestHelper.AssertCode(DomainErrorCodes.Required, () => Root().Reply(Other, " ", T0));
        }

        [Fact]
        public void Reply_InvalidAuthor_ThrowsInvalidValue()
        {
            DomainTestHelper.AssertCode(DomainErrorCodes.InvalidValue, () => Root().Reply(0, "x", T0));
        }

        // ---- Edit ----

        [Fact]
        public void Edit_ByAuthor_UpdatesBodyAndEditedAt()
        {
            var c = Root();
            var later = T0.AddHours(1);
            c.Edit(Author, " new ", later);
            Assert.Equal("new", c.Body);
            Assert.Equal(later, c.EditedAt);
        }

        [Fact]
        public void Edit_ByOtherUser_ThrowsNotAuthor()
        {
            var c = Root();
            DomainTestHelper.AssertCode(DomainErrorCodes.CommentNotAuthor, () => c.Edit(Other, "x", T0));
            Assert.Equal("hello", c.Body);
        }

        [Fact]
        public void Edit_ByUserIdZero_ThrowsNotAuthor()
        {
            DomainTestHelper.AssertCode(DomainErrorCodes.CommentNotAuthor, () => Root().Edit(0, "x", T0));
        }

        [Fact]
        public void Edit_Deleted_ThrowsCommentDeleted()
        {
            var c = Root();
            c.Delete(Author, false);
            DomainTestHelper.AssertCode(DomainErrorCodes.CommentDeleted, () => c.Edit(Author, "x", T0));
        }

        [Fact]
        public void Edit_InvalidBody_ThrowsAndKeepsOld()
        {
            var c = Root();
            DomainTestHelper.AssertCode(DomainErrorCodes.Required, () => c.Edit(Author, " ", T0));
            DomainTestHelper.AssertCode(DomainErrorCodes.TooLong, () => c.Edit(Author, new string('x', 2001), T0));
            Assert.Equal("hello", c.Body);
            Assert.Null(c.EditedAt);
        }

        [Fact]
        public void Edit_AdminWhoIsNotAuthor_IsStillForbidden()
        {
            // Only the author edits (BR-16); Edit has no admin override.
            DomainTestHelper.AssertCode(DomainErrorCodes.CommentNotAuthor, () => Root().Edit(999, "x", T0));
        }

        // ---- Delete ----

        [Fact]
        public void Delete_ByAuthor_SoftDeletes()
        {
            var c = Root();
            c.Delete(Author, false);
            Assert.True(c.IsDeleted);
        }

        [Fact]
        public void Delete_ByAdminNotAuthor_SoftDeletes()
        {
            var c = Root();
            c.Delete(Other, true);
            Assert.True(c.IsDeleted);
        }

        [Fact]
        public void Delete_ByOtherNonAdmin_ThrowsNotAuthor()
        {
            var c = Root();
            DomainTestHelper.AssertCode(DomainErrorCodes.CommentNotAuthor, () => c.Delete(Other, false));
            Assert.False(c.IsDeleted);
        }

        [Fact]
        public void Delete_Twice_IsNoOp()
        {
            var c = Root();
            c.Delete(Author, false);
            c.Delete(Author, false);
            Assert.True(c.IsDeleted);
        }

        [Fact]
        public void Delete_SecondTimeByOtherNonAdmin_StillThrows()
        {
            var c = Root();
            c.Delete(Author, false);
            DomainTestHelper.AssertCode(DomainErrorCodes.CommentNotAuthor, () => c.Delete(Other, false));
        }

        [Fact]
        public void Delete_Root_DoesNotDeleteExistingReplyObject()
        {
            var root = Root();
            var reply = root.Reply(Other, "re", T0);
            root.Delete(Author, false);
            Assert.False(reply.IsDeleted);
        }

        [Theory]
        [InlineData(Author, false, true)]
        [InlineData(Author, true, true)]
        [InlineData(Other, false, false)]
        [InlineData(Other, true, true)]
        [InlineData(0, false, false)]
        public void CanBeDeletedBy_Matrix(int userId, bool isAdmin, bool expected)
        {
            Assert.Equal(expected, Root().CanBeDeletedBy(userId, isAdmin));
        }

        [Fact]
        public void IsAuthoredBy_ZeroAndMismatch_False()
        {
            var c = Root();
            Assert.True(c.IsAuthoredBy(Author));
            Assert.False(c.IsAuthoredBy(Other));
            Assert.False(c.IsAuthoredBy(0));
        }
    }
}
