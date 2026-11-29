using System;
using System.Data.Entity;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Domain.Entities;
using BRIK.Domain.Repositories;

namespace BRIK.Infrastructure.Persistence.Repositories
{
    internal sealed class CommentRepository : ICommentRepository
    {
        private readonly AppDbContext _db;

        public CommentRepository(AppDbContext db)
        {
            if (db == null) throw new ArgumentNullException("db");
            _db = db;
        }

        public Task<Comment> GetByIdAsync(int id, CancellationToken cancellationToken)
        {
            return _db.Comments.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        }

        public void Add(Comment comment)
        {
            if (comment == null) throw new ArgumentNullException("comment");
            _db.Comments.Add(comment);
        }
    }
}
