using System;
using BRIK.Domain.Common;

namespace BRIK.Domain.Entities
{
    /// <summary>
    /// Comment on a problem, or a one-level reply to a root comment (BR-15).
    /// Only the author edits; author or Admin deletes (BR-16, soft delete).
    /// "Author must have an Accepted Submit for the problem" (BR-14) needs submission data
    /// outside this aggregate, so it is enforced in Application before calling Create/Reply.
    /// </summary>
    public class Comment : BaseEntity
    {
        public const int MaxBodyLength = 2000;   // GĐ-17

        protected Comment() { }   // EF6

        public int ProblemId { get; private set; }
        public int AuthorId { get; private set; }

        /// <summary>Root comment id for replies; null for root comments.</summary>
        public int? ParentId { get; private set; }

        /// <summary>Plain text (no Markdown, GĐ-17); encoded on display.</summary>
        public string Body { get; private set; }

        public bool IsDeleted { get; private set; }
        public DateTime? EditedAt { get; private set; }

        public bool IsReply
        {
            get { return ParentId.HasValue; }
        }

        /// <summary>Creates a root comment.</summary>
        public static Comment Create(int problemId, int authorId, string body, DateTime now)
        {
            return new Comment
            {
                ProblemId = Guard.PositiveId(problemId, "Problem"),
                AuthorId = Guard.PositiveId(authorId, "Author"),
                Body = ValidateBody(body),
                CreatedAt = now
            };
        }

        /// <summary>
        /// Creates a reply to this (saved, root, not deleted) comment. The reply inherits ProblemId,
        /// so "parent belongs to the same problem" (BR-15) holds by construction.
        /// </summary>
        public Comment Reply(int authorId, string body, DateTime now)
        {
            if (IsTransient)
                throw new DomainException(DomainErrorCodes.InvalidValue, "Cannot reply to an unsaved comment.");
            if (IsReply)
                throw new DomainException(DomainErrorCodes.CommentReplyDepth, "Replies can only be one level deep.");
            if (IsDeleted)
                throw new DomainException(DomainErrorCodes.CommentDeleted, "Cannot reply to a deleted comment.");

            var reply = Create(ProblemId, authorId, body, now);
            reply.ParentId = Id;
            return reply;
        }

        /// <summary>Edits the body; only the author may edit (BR-16).</summary>
        public void Edit(int editorId, string body, DateTime now)
        {
            if (!IsAuthoredBy(editorId))
                throw new DomainException(DomainErrorCodes.CommentNotAuthor, "Only the author can edit this comment.");
            if (IsDeleted)
                throw new DomainException(DomainErrorCodes.CommentDeleted, "Cannot edit a deleted comment.");

            Body = ValidateBody(body);
            EditedAt = now;
        }

        /// <summary>Soft delete by the author or an Admin (BR-16). Deleting twice is a no-op.</summary>
        public void Delete(int actorId, bool actorIsAdmin)
        {
            if (!CanBeDeletedBy(actorId, actorIsAdmin))
                throw new DomainException(DomainErrorCodes.CommentNotAuthor, "Only the author or an admin can delete this comment.");
            IsDeleted = true;
        }

        public bool IsAuthoredBy(int userId)
        {
            return userId != 0 && AuthorId == userId;
        }

        public bool CanBeDeletedBy(int userId, bool isAdmin)
        {
            return isAdmin || IsAuthoredBy(userId);
        }

        private static string ValidateBody(string body)
        {
            return Guard.RequiredTrimmed(body, MaxBodyLength, "Comment");
        }
    }
}
