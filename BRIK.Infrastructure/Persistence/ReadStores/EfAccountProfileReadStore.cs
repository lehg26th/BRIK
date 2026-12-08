using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Application.Accounts;
using BRIK.Domain.Enums;

namespace BRIK.Infrastructure.Persistence.ReadStores
{
    /// <summary>
    /// EF6 read-only store for user profile, personal statistics (F-06, F-33, GĐ-05)
    /// and lightweight session lock/role checks (F-09, GĐ-04).
    /// </summary>
    internal sealed class EfAccountProfileReadStore : IAccountProfileReadStore
    {
        private readonly AppDbContext _db;
        private readonly IClock _clock;

        public EfAccountProfileReadStore(AppDbContext db, IClock clock)
        {
            if (db == null) throw new ArgumentNullException("db");
            if (clock == null) throw new ArgumentNullException("clock");
            _db = db;
            _clock = clock;
        }

        public async Task<UserProfileDto> GetProfileAsync(int userId, CancellationToken cancellationToken)
        {
            var user = await _db.Users
                .AsNoTracking()
                .Where(u => u.Id == userId)
                .Select(u => new
                {
                    u.Id,
                    u.UserName,
                    u.Email,
                    u.Role,
                    u.CreatedAt
                })
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false);

            if (user == null)
            {
                return null;
            }

            var publishedTotals = await _db.Problems
                .AsNoTracking()
                .Where(p => p.Status == ProblemStatus.Published)
                .GroupBy(p => p.Difficulty)
                .Select(g => new { Difficulty = g.Key, Count = g.Count() })
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            // Distinct problems accepted by Submit (BR-10, BR-13, GĐ-09: Archived problems retain earned credit).
            List<Difficulty> solvedDifficulties = await _db.Submissions
                .AsNoTracking()
                .Where(s => s.UserId == userId
                    && s.Kind == SubmissionKind.Submit
                    && s.Status == SubmissionStatus.Completed
                    && s.Verdict == Verdict.Accepted)
                .Select(s => s.ProblemId)
                .Distinct()
                .Join(
                    _db.Problems.AsNoTracking().Where(p => p.Status != ProblemStatus.Draft),
                    problemId => problemId,
                    p => p.Id,
                    (problemId, p) => p.Difficulty)
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            // Distinct problems solved per language (BR-10).
            var solvedByLanguage = await _db.Submissions
                .AsNoTracking()
                .Where(s => s.UserId == userId
                    && s.Kind == SubmissionKind.Submit
                    && s.Status == SubmissionStatus.Completed
                    && s.Verdict == Verdict.Accepted)
                .Join(
                    _db.Problems.AsNoTracking().Where(p => p.Status != ProblemStatus.Draft),
                    s => s.ProblemId,
                    p => p.Id,
                    (s, p) => new { s.Language, s.ProblemId })
                .Distinct()
                .GroupBy(x => x.Language)
                .Select(g => new { Language = g.Key, Count = g.Count() })
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            // Algorithm skills: tags of distinct non-draft problems accepted by Submit (same criteria as solved count).
            IQueryable<int> acceptedProblemIds = _db.Submissions
                .AsNoTracking()
                .Where(s => s.UserId == userId
                    && s.Kind == SubmissionKind.Submit
                    && s.Status == SubmissionStatus.Completed
                    && s.Verdict == Verdict.Accepted)
                .Select(s => s.ProblemId);

            var skillRows = await _db.Problems
                .AsNoTracking()
                .Where(p => p.Status != ProblemStatus.Draft && acceptedProblemIds.Contains(p.Id))
                .SelectMany(p => p.TagSet)
                .GroupBy(t => new { t.Id, t.Name })
                .Select(g => new { g.Key.Name, Count = g.Count() })
                .OrderByDescending(x => x.Count)
                .ThenBy(x => x.Name)
                .Take(UserProfileDto.MaxSkillCount)
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            List<ProfileSkillDto> skills = skillRows
                .Select(x => new ProfileSkillDto { TagName = x.Name, SolvedCount = x.Count })
                .ToList();

            // Completed Submit breakdown by verdict (excludes InternalError per GĐ-24).
            var verdictCounts = await _db.Submissions
                .AsNoTracking()
                .Where(s => s.UserId == userId
                    && s.Kind == SubmissionKind.Submit
                    && s.Status == SubmissionStatus.Completed
                    && s.Verdict.HasValue
                    && s.Verdict != Verdict.InternalError)
                .GroupBy(s => s.Verdict.Value)
                .Select(g => new { Verdict = g.Key, Count = g.Count() })
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            // Completed Submit UTC timestamps for best streak in Vietnam time (excludes Run & InternalError).
            List<DateTime> submitTimestamps = await LoadCompletedSubmitTimestampsAsync(userId, cancellationToken)
                .ConfigureAwait(false);
            StreakSummaryDto streak = StreakCalculator.CalculateFromUtcTimestamps(submitTimestamps, _clock.UtcNow);

            int easySolved = solvedDifficulties.Count(d => d == Difficulty.Easy);
            int mediumSolved = solvedDifficulties.Count(d => d == Difficulty.Medium);
            int hardSolved = solvedDifficulties.Count(d => d == Difficulty.Hard);

            int easyTotal = publishedTotals.Where(t => t.Difficulty == Difficulty.Easy).Sum(t => t.Count);
            int mediumTotal = publishedTotals.Where(t => t.Difficulty == Difficulty.Medium).Sum(t => t.Count);
            int hardTotal = publishedTotals.Where(t => t.Difficulty == Difficulty.Hard).Sum(t => t.Count);

            int acceptedSubmissions = verdictCounts.Where(c => c.Verdict == Verdict.Accepted).Sum(c => c.Count);
            int waSubmissions = verdictCounts.Where(c => c.Verdict == Verdict.WrongAnswer).Sum(c => c.Count);
            int tleSubmissions = verdictCounts.Where(c => c.Verdict == Verdict.TimeLimitExceeded).Sum(c => c.Count);
            int totalSubmissions = verdictCounts.Sum(c => c.Count);
            int otherFailed = totalSubmissions - acceptedSubmissions - waSubmissions - tleSubmissions;

            return new UserProfileDto
            {
                UserId = user.Id,
                UserName = user.UserName,
                Email = user.Email,
                Role = user.Role,
                CreatedAt = user.CreatedAt,
                TotalPoints = (easySolved * (int)Difficulty.Easy)
                    + (mediumSolved * (int)Difficulty.Medium)
                    + (hardSolved * (int)Difficulty.Hard),
                SolvedTotal = easySolved + mediumSolved + hardSolved,
                TotalProblems = easyTotal + mediumTotal + hardTotal,
                EasySolved = easySolved,
                EasyTotal = easyTotal,
                MediumSolved = mediumSolved,
                MediumTotal = mediumTotal,
                HardSolved = hardSolved,
                HardTotal = hardTotal,
                CSharpSolved = solvedByLanguage.Where(x => x.Language == Language.CSharp).Sum(x => x.Count),
                PythonSolved = solvedByLanguage.Where(x => x.Language == Language.Python).Sum(x => x.Count),
                CppSolved = solvedByLanguage.Where(x => x.Language == Language.Cpp).Sum(x => x.Count),
                TotalSubmissions = totalSubmissions,
                AcceptedSubmissions = acceptedSubmissions,
                WrongAnswerSubmissions = waSubmissions,
                TimeLimitSubmissions = tleSubmissions,
                OtherFailedSubmissions = otherFailed,
                BestStreakDays = streak.BestStreakDays,
                Skills = skills
            };
        }

        public async Task<ActiveUserStateDto> GetActiveUserStateAsync(int userId, CancellationToken cancellationToken)
        {
            DateTime utcNow = _clock.UtcNow;
            ActiveUserStateDto state = await _db.Users
                .AsNoTracking()
                .Where(u => u.Id == userId)
                .Select(u => new ActiveUserStateDto
                {
                    UserId = u.Id,
                    UserName = u.UserName,
                    Role = u.Role,
                    IsLocked = u.IsLocked || (u.LockedUntil.HasValue && u.LockedUntil.Value > utcNow)
                })
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false);

            if (state == null || state.IsLocked)
            {
                return state;
            }

            List<DateTime> submitTimestamps = await LoadCompletedSubmitTimestampsAsync(userId, cancellationToken)
                .ConfigureAwait(false);
            state.Streak = StreakCalculator.CalculateFromUtcTimestamps(submitTimestamps, _clock.UtcNow);
            return state;
        }

        private Task<List<DateTime>> LoadCompletedSubmitTimestampsAsync(int userId, CancellationToken cancellationToken)
        {
            return _db.Submissions
                .AsNoTracking()
                .Where(s => s.UserId == userId
                    && s.Kind == SubmissionKind.Submit
                    && s.Status == SubmissionStatus.Completed
                    && s.Verdict.HasValue
                    && s.Verdict != Verdict.InternalError)
                .Select(s => s.CreatedAt)
                .ToListAsync(cancellationToken);
        }
    }
}
