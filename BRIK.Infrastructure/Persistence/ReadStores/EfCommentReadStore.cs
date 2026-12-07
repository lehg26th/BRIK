using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Application.Comments;

namespace BRIK.Infrastructure.Persistence.ReadStores
{
    internal sealed class EfCommentReadStore : ICommentReadStore
    {
        private readonly AppDbContext _db;

        public EfCommentReadStore(AppDbContext db)
        {
            if (db == null) throw new ArgumentNullException("db");
            _db = db;
        }

        public async Task<CommentThreadDto> GetThreadAsync(
            int problemId,
            int? currentUserId,
            bool isAdmin,
            CancellationToken cancellationToken)
        {
            var rows = await (
                from c in _db.Comments.AsNoTracking()
                join u in _db.Users.AsNoTracking() on c.AuthorId equals u.Id into userGroup
                from author in userGroup.DefaultIfEmpty()
                where c.ProblemId == problemId
                select new CommentRow
                {
                    Id = c.Id,
                    ProblemId = c.ProblemId,
                    AuthorId = c.AuthorId,
                    AuthorName = author != null ? author.UserName : "Người dùng",
                    ParentId = c.ParentId,
                    Body = c.Body,
                    IsDeleted = c.IsDeleted,
                    CreatedAt = c.CreatedAt,
                    EditedAt = c.EditedAt
                })
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            int totalCount = rows.Count(r => !r.IsDeleted);

            var repliesByParent = new Dictionary<int, List<CommentReplyDto>>();
            foreach (var r in rows.Where(x => x.ParentId.HasValue && !x.IsDeleted)
                                  .OrderBy(x => x.CreatedAt)
                                  .ThenBy(x => x.Id))
            {
                int parentId = r.ParentId.Value;
                List<CommentReplyDto> list;
                if (!repliesByParent.TryGetValue(parentId, out list))
                {
                    list = new List<CommentReplyDto>();
                    repliesByParent[parentId] = list;
                }

                bool isOwn = currentUserId.HasValue && currentUserId.Value == r.AuthorId;
                list.Add(new CommentReplyDto(
                    r.Id,
                    parentId,
                    r.AuthorId,
                    r.AuthorName,
                    CommentService.BuildInitials(r.AuthorName),
                    r.Body,
                    r.CreatedAt,
                    r.EditedAt,
                    isOwn,
                    isOwn,
                    isOwn || isAdmin));
            }

            var rootItems = new List<CommentItemDto>();
            foreach (var r in rows.Where(x => !x.ParentId.HasValue)
                                  .OrderByDescending(x => x.CreatedAt)
                                  .ThenByDescending(x => x.Id))
            {
                List<CommentReplyDto> replies;
                if (!repliesByParent.TryGetValue(r.Id, out replies))
                {
                    replies = new List<CommentReplyDto>();
                }

                if (r.IsDeleted && replies.Count == 0)
                {
                    continue;
                }

                bool isOwn = !r.IsDeleted && currentUserId.HasValue && currentUserId.Value == r.AuthorId;
                string body = r.IsDeleted ? "[đã xóa]" : r.Body;
                string authorName = r.IsDeleted ? "Người dùng" : r.AuthorName;
                string initials = r.IsDeleted ? "—" : CommentService.BuildInitials(r.AuthorName);

                rootItems.Add(new CommentItemDto(
                    r.Id,
                    r.ProblemId,
                    r.AuthorId,
                    authorName,
                    initials,
                    body,
                    r.IsDeleted,
                    r.CreatedAt,
                    r.EditedAt,
                    isOwn,
                    isOwn,
                    !r.IsDeleted && (isOwn || isAdmin),
                    replies));
            }

            return new CommentThreadDto(problemId, totalCount, rootItems);
        }

        private sealed class CommentRow
        {
            public int Id { get; set; }
            public int ProblemId { get; set; }
            public int AuthorId { get; set; }
            public string AuthorName { get; set; }
            public int? ParentId { get; set; }
            public string Body { get; set; }
            public bool IsDeleted { get; set; }
            public DateTime CreatedAt { get; set; }
            public DateTime? EditedAt { get; set; }
        }
    }
}
