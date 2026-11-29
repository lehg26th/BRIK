using System;
using System.Data.Entity;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Domain.Entities;
using BRIK.Domain.Enums;
using BRIK.Domain.Repositories;

namespace BRIK.Infrastructure.Persistence.Repositories
{
    /// <remarks>Uses Kind/Verdict columns, never the ignored IsAccepted / CountsTowardStatistics.</remarks>
    internal sealed class SubmissionRepository : ISubmissionRepository
    {
        private readonly AppDbContext _db;

        public SubmissionRepository(AppDbContext db)
        {
            if (db == null) throw new ArgumentNullException("db");
            _db = db;
        }

        public Task<Submission> GetByIdAsync(int id, CancellationToken cancellationToken)
        {
            return _db.Submissions.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        }

        public void Add(Submission submission)
        {
            if (submission == null) throw new ArgumentNullException("submission");
            _db.Submissions.Add(submission);
        }

        public Task<int> CountSinceAsync(int userId, DateTime sinceUtc, CancellationToken cancellationToken)
        {
            return _db.Submissions.CountAsync(s => s.UserId == userId && s.CreatedAt >= sinceUtc, cancellationToken);
        }

        public Task<bool> HasAcceptedSubmitAsync(int userId, int problemId, CancellationToken cancellationToken)
        {
            return _db.Submissions.AnyAsync(s => s.UserId == userId
                                                 && s.ProblemId == problemId
                                                 && s.Kind == SubmissionKind.Submit
                                                 && s.Verdict == Verdict.Accepted,
                                            cancellationToken);
        }
    }
}
