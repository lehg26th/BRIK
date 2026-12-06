using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Common;
using BRIK.Application.Leaderboard;
using BRIK.Domain.Enums;

namespace BRIK.Infrastructure.Persistence.ReadStores
{
    /// <summary>
    /// EF6 read-only store for the public leaderboard (F-34, GĐ-13).
    /// Counts only completed <see cref="SubmissionKind.Submit"/> rows with <see cref="Verdict.Accepted"/>
    /// on non-draft problems; each problem is counted once at its first Accepted timestamp.
    /// </summary>
    internal sealed class EfLeaderboardReadStore : ILeaderboardReadStore
    {
        private readonly AppDbContext _db;

        public EfLeaderboardReadStore(AppDbContext db)
        {
            if (db == null) throw new ArgumentNullException("db");
            _db = db;
        }

        public PagedResult<LeaderboardEntryDto> GetPage(int skip, int take)
        {
            return GetPage(null, skip, take);
        }

        public PagedResult<LeaderboardEntryDto> GetPage(LeaderboardFilterOptions filter, int skip, int take)
        {
            List<LeaderboardUserSeed> users = BuildActiveUsersQuery().ToList();

            if (users.Count == 0)
            {
                return new PagedResult<LeaderboardEntryDto>(Array.Empty<LeaderboardEntryDto>(), 0);
            }

            List<LeaderboardAcceptedProblemSeed> accepted = BuildAcceptedQuery().ToList();
            IReadOnlyList<LeaderboardEntryDto> rankings = LeaderboardRanker.BuildRankings(users, accepted);
            IReadOnlyList<LeaderboardEntryDto> filtered = LeaderboardRanker.FilterAndSort(rankings, filter);

            List<LeaderboardEntryDto> pageItems = filtered
                .Skip(skip)
                .Take(take)
                .ToList();

            return new PagedResult<LeaderboardEntryDto>(pageItems, filtered.Count);
        }

        public async Task<LeaderboardCommunityStatsDto> GetCommunityStatsAsync(CancellationToken cancellationToken)
        {
            int rankedUsers = await _db.Users
                .AsNoTracking()
                .CountAsync(u => !u.IsLocked && u.Role == Role.User, cancellationToken)
                .ConfigureAwait(false);

            int judgedSubmissions = await _db.Submissions
                .AsNoTracking()
                .CountAsync(s => s.Kind == SubmissionKind.Submit && s.Status == SubmissionStatus.Completed, cancellationToken)
                .ConfigureAwait(false);

            int publishedProblems = await _db.Problems
                .AsNoTracking()
                .CountAsync(p => p.Status == ProblemStatus.Published, cancellationToken)
                .ConfigureAwait(false);

            return new LeaderboardCommunityStatsDto
            {
                RankedUsers = rankedUsers,
                JudgedSubmissions = judgedSubmissions,
                PublishedProblems = publishedProblems
            };
        }

        public async Task<UserRankSummaryDto> GetUserRankAsync(int userId, CancellationToken cancellationToken)
        {
            List<LeaderboardUserSeed> users = await BuildActiveUsersQuery()
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            if (users.Count == 0 || !users.Any(u => u.UserId == userId))
            {
                return null;
            }

            List<LeaderboardAcceptedProblemSeed> accepted = await BuildAcceptedQuery()
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            IReadOnlyList<LeaderboardEntryDto> rankings = LeaderboardRanker.BuildRankings(users, accepted);
            LeaderboardEntryDto match = rankings.FirstOrDefault(r => r.UserId == userId);
            if (match == null)
            {
                return null;
            }

            return new UserRankSummaryDto
            {
                Rank = match.Rank,
                UserId = match.UserId,
                UserName = match.UserName,
                EasyCount = match.EasyCount,
                MediumCount = match.MediumCount,
                HardCount = match.HardCount,
                TotalPoints = match.TotalPoints
            };
        }

        private IQueryable<LeaderboardUserSeed> BuildActiveUsersQuery()
        {
            return _db.Users
                .AsNoTracking()
                .Where(u => !u.IsLocked && u.Role == Role.User)
                .Select(u => new LeaderboardUserSeed
                {
                    UserId = u.Id,
                    UserName = u.UserName,
                    CreatedAtUtc = u.CreatedAt
                });
        }

        private IQueryable<LeaderboardAcceptedProblemSeed> BuildAcceptedQuery()
        {
            return _db.Submissions
                .AsNoTracking()
                .Where(s => s.Kind == SubmissionKind.Submit
                    && s.Status == SubmissionStatus.Completed
                    && s.Verdict == Verdict.Accepted)
                .Join(
                    _db.Problems.AsNoTracking().Where(p => p.Status != ProblemStatus.Draft),
                    s => s.ProblemId,
                    p => p.Id,
                    (s, p) => new { s.UserId, s.ProblemId, p.Difficulty, s.CreatedAt })
                .GroupBy(x => new { x.UserId, x.ProblemId, x.Difficulty })
                .Select(g => new LeaderboardAcceptedProblemSeed
                {
                    UserId = g.Key.UserId,
                    ProblemId = g.Key.ProblemId,
                    Difficulty = g.Key.Difficulty,
                    AcceptedAtUtc = g.Min(x => x.CreatedAt)
                });
        }
    }
}
