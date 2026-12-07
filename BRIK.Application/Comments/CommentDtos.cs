using System;
using System.Collections.Generic;

namespace BRIK.Application.Comments
{
    public sealed class CommentThreadDto
    {
        public CommentThreadDto(
            int problemId,
            int totalCount,
            IReadOnlyList<CommentItemDto> rootComments)
        {
            ProblemId = problemId;
            TotalCount = totalCount;
            RootComments = rootComments ?? new CommentItemDto[0];
        }

        public int ProblemId { get; private set; }
        public int TotalCount { get; private set; }
        public IReadOnlyList<CommentItemDto> RootComments { get; private set; }
    }

    public sealed class CommentItemDto
    {
        public CommentItemDto(
            int id,
            int problemId,
            int authorId,
            string authorName,
            string authorInitials,
            string body,
            bool isDeleted,
            DateTime createdAt,
            DateTime? editedAt,
            bool isOwnComment,
            bool canEdit,
            bool canDelete,
            IReadOnlyList<CommentReplyDto> replies)
        {
            Id = id;
            ProblemId = problemId;
            AuthorId = authorId;
            AuthorName = authorName;
            AuthorInitials = authorInitials;
            Body = body;
            IsDeleted = isDeleted;
            CreatedAt = createdAt;
            EditedAt = editedAt;
            IsOwnComment = isOwnComment;
            CanEdit = canEdit;
            CanDelete = canDelete;
            Replies = replies ?? new CommentReplyDto[0];
        }

        public int Id { get; private set; }
        public int ProblemId { get; private set; }
        public int AuthorId { get; private set; }
        public string AuthorName { get; private set; }
        public string AuthorInitials { get; private set; }
        public string Body { get; private set; }
        public bool IsDeleted { get; private set; }
        public DateTime CreatedAt { get; private set; }
        public DateTime? EditedAt { get; private set; }
        public bool IsOwnComment { get; private set; }
        public bool CanEdit { get; private set; }
        public bool CanDelete { get; private set; }
        public IReadOnlyList<CommentReplyDto> Replies { get; private set; }
    }

    public sealed class CommentReplyDto
    {
        public CommentReplyDto(
            int id,
            int parentId,
            int authorId,
            string authorName,
            string authorInitials,
            string body,
            DateTime createdAt,
            DateTime? editedAt,
            bool isOwnComment,
            bool canEdit,
            bool canDelete)
        {
            Id = id;
            ParentId = parentId;
            AuthorId = authorId;
            AuthorName = authorName;
            AuthorInitials = authorInitials;
            Body = body;
            CreatedAt = createdAt;
            EditedAt = editedAt;
            IsOwnComment = isOwnComment;
            CanEdit = canEdit;
            CanDelete = canDelete;
        }

        public int Id { get; private set; }
        public int ParentId { get; private set; }
        public int AuthorId { get; private set; }
        public string AuthorName { get; private set; }
        public string AuthorInitials { get; private set; }
        public string Body { get; private set; }
        public DateTime CreatedAt { get; private set; }
        public DateTime? EditedAt { get; private set; }
        public bool IsOwnComment { get; private set; }
        public bool CanEdit { get; private set; }
        public bool CanDelete { get; private set; }
    }

    public sealed class CommentThreadViewDto
    {
        public CommentThreadViewDto(
            CommentThreadDto thread,
            bool isAuthenticated,
            bool canComment,
            string currentUserName,
            string currentUserInitials)
        {
            Thread = thread;
            IsAuthenticated = isAuthenticated;
            CanComment = canComment;
            CurrentUserName = currentUserName;
            CurrentUserInitials = currentUserInitials;
        }

        public CommentThreadDto Thread { get; private set; }
        public bool IsAuthenticated { get; private set; }
        public bool CanComment { get; private set; }
        public string CurrentUserName { get; private set; }
        public string CurrentUserInitials { get; private set; }
    }
}
