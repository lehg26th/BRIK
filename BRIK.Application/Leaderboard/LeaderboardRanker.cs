using System;
using System.Collections.Generic;
using System.Linq;
using BRIK.Domain.Enums;

namespace BRIK.Application.Leaderboard
{
    public sealed class LeaderboardUserSeed
    {
        public int UserId { get; set; }

        public string UserName { get; set; }

        public DateTime CreatedAtUtc { get; set; }
    }

    public sealed class LeaderboardAcceptedProblemSeed
    {
        public int UserId { get; set; }

        public int ProblemId { get; set; }

        public Difficulty Difficulty { get; set; }

        public DateTime AcceptedAtUtc { get; set; }
    }

    /// <summary>
    /// Pure scoring and tie-breaking logic for the leaderboard (F-34, GĐ-13):
    /// Easy = 1, Medium = 2, Hard = 3; each distinct problem counts once at its first Accepted Submit;
    /// ties are broken by earlier time to reach total score, then account creation, then UserId.
    /// </summary>
    public static class LeaderboardRanker
    {
        public static IReadOnlyList<LeaderboardEntryDto> BuildRankings(
            IEnumerable<LeaderboardUserSeed> users,
            IEnumerable<LeaderboardAcceptedProblemSeed> acceptedSubmissions)
        {
            if (users == null) throw new ArgumentNullException("users");

            var firstAcceptByUserProblem = new Dictionary<long, LeaderboardAcceptedProblemSeed>();
            if (acceptedSubmissions != null)
            {
                foreach (LeaderboardAcceptedProblemSeed item in acceptedSubmissions)
                {
                    if (item == null) continue;

                    long key = (((long)item.UserId) << 32) | (uint)item.ProblemId;
                    LeaderboardAcceptedProblemSeed existing;
                    if (!firstAcceptByUserProblem.TryGetValue(key, out existing)
                        || item.AcceptedAtUtc < existing.AcceptedAtUtc)
                    {
                        firstAcceptByUserProblem[key] = item;
                    }
                }
            }

            var statsByUser = new Dictionary<int, UserScoreAggregate>();
            foreach (LeaderboardAcceptedProblemSeed accepted in firstAcceptByUserProblem.Values)
            {
                UserScoreAggregate agg;
                if (!statsByUser.TryGetValue(accepted.UserId, out agg))
                {
                    agg = new UserScoreAggregate();
                    statsByUser[accepted.UserId] = agg;
                }

                switch (accepted.Difficulty)
                {
                    case Difficulty.Easy:
                        agg.EasyCount++;
                        break;
                    case Difficulty.Medium:
                        agg.MediumCount++;
                        break;
                    case Difficulty.Hard:
                        agg.HardCount++;
                        break;
                }

                if (!agg.LastScoreAtUtc.HasValue || accepted.AcceptedAtUtc > agg.LastScoreAtUtc.Value)
                {
                    agg.LastScoreAtUtc = accepted.AcceptedAtUtc;
                }
            }

            var ranked = new List<RankedCandidate>();
            foreach (LeaderboardUserSeed user in users)
            {
                if (user == null) continue;

                UserScoreAggregate agg;
                statsByUser.TryGetValue(user.UserId, out agg);

                int easy = agg != null ? agg.EasyCount : 0;
                int medium = agg != null ? agg.MediumCount : 0;
                int hard = agg != null ? agg.HardCount : 0;
                int points = (easy * (int)Difficulty.Easy)
                    + (medium * (int)Difficulty.Medium)
                    + (hard * (int)Difficulty.Hard);

                ranked.Add(new RankedCandidate
                {
                    UserId = user.UserId,
                    UserName = user.UserName ?? string.Empty,
                    CreatedAtUtc = user.CreatedAtUtc,
                    EasyCount = easy,
                    MediumCount = medium,
                    HardCount = hard,
                    TotalPoints = points,
                    LastScoreAtUtc = agg != null ? agg.LastScoreAtUtc : null
                });
            }

            List<RankedCandidate> ordered = ranked
                .OrderByDescending(x => x.TotalPoints)
                .ThenBy(x => x.LastScoreAtUtc ?? DateTime.MaxValue)
                .ThenBy(x => x.CreatedAtUtc)
                .ThenBy(x => x.UserId)
                .ToList();

            var result = new List<LeaderboardEntryDto>(ordered.Count);
            for (int i = 0; i < ordered.Count; i++)
            {
                RankedCandidate item = ordered[i];
                result.Add(new LeaderboardEntryDto
                {
                    Rank = i + 1,
                    UserId = item.UserId,
                    UserName = item.UserName,
                    EasyCount = item.EasyCount,
                    MediumCount = item.MediumCount,
                    HardCount = item.HardCount,
                    TotalPoints = item.TotalPoints,
                    LastScoreAtUtc = item.LastScoreAtUtc
                });
            }

            return result;
        }

        /// <summary>
        /// Filters and re-orders already-ranked leaderboard entries while keeping each user's global Rank intact.
        /// </summary>
        public static IReadOnlyList<LeaderboardEntryDto> FilterAndSort(
            IReadOnlyList<LeaderboardEntryDto> rankings,
            LeaderboardFilterOptions filter)
        {
            if (rankings == null) throw new ArgumentNullException("rankings");

            IEnumerable<LeaderboardEntryDto> query = rankings.Where(r => r != null);

            if (filter != null)
            {
                if (!string.IsNullOrWhiteSpace(filter.Search))
                {
                    string needle = filter.Search.Trim();
                    query = query.Where(r =>
                        r.UserName != null &&
                        r.UserName.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0);
                }

                if (filter.DifficultyFilter.HasValue)
                {
                    switch (filter.DifficultyFilter.Value)
                    {
                        case Difficulty.Easy:
                            query = query.Where(r => r.EasyCount > 0);
                            break;
                        case Difficulty.Medium:
                            query = query.Where(r => r.MediumCount > 0);
                            break;
                        case Difficulty.Hard:
                            query = query.Where(r => r.HardCount > 0);
                            break;
                    }
                }

                switch (filter.Sort)
                {
                    case LeaderboardSort.PointsDesc:
                        query = query.OrderByDescending(r => r.TotalPoints).ThenBy(r => r.Rank);
                        break;
                    case LeaderboardSort.SolvedDesc:
                        query = query.OrderByDescending(r => r.EasyCount + r.MediumCount + r.HardCount).ThenBy(r => r.Rank);
                        break;
                    case LeaderboardSort.HardDesc:
                        query = query.OrderByDescending(r => r.HardCount).ThenBy(r => r.Rank);
                        break;
                    default:
                        query = query.OrderBy(r => r.Rank);
                        break;
                }
            }
            else
            {
                query = query.OrderBy(r => r.Rank);
            }

            return query.ToList();
        }

        private sealed class UserScoreAggregate
        {
            public int EasyCount;
            public int MediumCount;
            public int HardCount;
            public DateTime? LastScoreAtUtc;
        }

        private sealed class RankedCandidate
        {
            public int UserId;
            public string UserName;
            public DateTime CreatedAtUtc;
            public int EasyCount;
            public int MediumCount;
            public int HardCount;
            public int TotalPoints;
            public DateTime? LastScoreAtUtc;
        }
    }
}
