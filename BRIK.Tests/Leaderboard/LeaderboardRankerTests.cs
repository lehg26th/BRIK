using System;
using System.Collections.Generic;
using BRIK.Application.Leaderboard;
using BRIK.Domain.Enums;
using Xunit;

namespace BRIK.Tests.Leaderboard
{
    public sealed class LeaderboardRankerTests
    {
        private static readonly DateTime BaseTime = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

        [Fact]
        public void Points_CountOncePerProblem_Easy1Medium2Hard3()
        {
            var users = new[]
            {
                new LeaderboardUserSeed { UserId = 1, UserName = "alice", CreatedAtUtc = BaseTime },
                new LeaderboardUserSeed { UserId = 2, UserName = "bob", CreatedAtUtc = BaseTime }
            };

            var accepted = new[]
            {
                // alice: 2 Easy (one solved 3 times), 1 Medium = 2*1 + 1*2 = 4 points
                new LeaderboardAcceptedProblemSeed { UserId = 1, ProblemId = 10, Difficulty = Difficulty.Easy, AcceptedAtUtc = BaseTime.AddMinutes(1) },
                new LeaderboardAcceptedProblemSeed { UserId = 1, ProblemId = 10, Difficulty = Difficulty.Easy, AcceptedAtUtc = BaseTime.AddMinutes(2) },
                new LeaderboardAcceptedProblemSeed { UserId = 1, ProblemId = 10, Difficulty = Difficulty.Easy, AcceptedAtUtc = BaseTime.AddMinutes(3) },
                new LeaderboardAcceptedProblemSeed { UserId = 1, ProblemId = 11, Difficulty = Difficulty.Easy, AcceptedAtUtc = BaseTime.AddMinutes(4) },
                new LeaderboardAcceptedProblemSeed { UserId = 1, ProblemId = 12, Difficulty = Difficulty.Medium, AcceptedAtUtc = BaseTime.AddMinutes(5) },

                // bob: 1 Medium, 1 Hard = 2 + 3 = 5 points
                new LeaderboardAcceptedProblemSeed { UserId = 2, ProblemId = 12, Difficulty = Difficulty.Medium, AcceptedAtUtc = BaseTime.AddMinutes(10) },
                new LeaderboardAcceptedProblemSeed { UserId = 2, ProblemId = 13, Difficulty = Difficulty.Hard, AcceptedAtUtc = BaseTime.AddMinutes(11) }
            };

            IReadOnlyList<LeaderboardEntryDto> rankings = LeaderboardRanker.BuildRankings(users, accepted);

            Assert.Equal(2, rankings.Count);

            Assert.Equal(1, rankings[0].Rank);
            Assert.Equal("bob", rankings[0].UserName);
            Assert.Equal(5, rankings[0].TotalPoints);
            Assert.Equal(0, rankings[0].EasyCount);
            Assert.Equal(1, rankings[0].MediumCount);
            Assert.Equal(1, rankings[0].HardCount);

            Assert.Equal(2, rankings[1].Rank);
            Assert.Equal("alice", rankings[1].UserName);
            Assert.Equal(4, rankings[1].TotalPoints);
            Assert.Equal(2, rankings[1].EasyCount);
            Assert.Equal(1, rankings[1].MediumCount);
            Assert.Equal(0, rankings[1].HardCount);
        }

        [Fact]
        public void TieBreak_EarlierLastScoreRanksHigher_AndDuplicateLaterAcceptDoesNotPenalize()
        {
            var users = new[]
            {
                new LeaderboardUserSeed { UserId = 1, UserName = "alice", CreatedAtUtc = BaseTime },
                new LeaderboardUserSeed { UserId = 2, UserName = "bob", CreatedAtUtc = BaseTime }
            };

            var accepted = new[]
            {
                // alice reaches 3 points at +5m, then re-submits problem 10 at +20m (should still count +5m)
                new LeaderboardAcceptedProblemSeed { UserId = 1, ProblemId = 10, Difficulty = Difficulty.Hard, AcceptedAtUtc = BaseTime.AddMinutes(5) },
                new LeaderboardAcceptedProblemSeed { UserId = 1, ProblemId = 10, Difficulty = Difficulty.Hard, AcceptedAtUtc = BaseTime.AddMinutes(20) },

                // bob reaches 3 points at +10m
                new LeaderboardAcceptedProblemSeed { UserId = 2, ProblemId = 10, Difficulty = Difficulty.Hard, AcceptedAtUtc = BaseTime.AddMinutes(10) }
            };

            IReadOnlyList<LeaderboardEntryDto> rankings = LeaderboardRanker.BuildRankings(users, accepted);

            Assert.Equal(2, rankings.Count);
            Assert.Equal("alice", rankings[0].UserName);
            Assert.Equal(1, rankings[0].Rank);
            Assert.Equal("bob", rankings[1].UserName);
            Assert.Equal(2, rankings[1].Rank);
        }

        [Fact]
        public void UsersWithZeroPoints_RankAfterScoredUsers_OrderedByCreatedAtThenUserId()
        {
            var users = new[]
            {
                new LeaderboardUserSeed { UserId = 3, UserName = "charlie", CreatedAtUtc = BaseTime.AddDays(2) },
                new LeaderboardUserSeed { UserId = 2, UserName = "bob", CreatedAtUtc = BaseTime.AddDays(1) },
                new LeaderboardUserSeed { UserId = 1, UserName = "alice", CreatedAtUtc = BaseTime.AddDays(3) }
            };

            var accepted = new[]
            {
                new LeaderboardAcceptedProblemSeed { UserId = 1, ProblemId = 1, Difficulty = Difficulty.Easy, AcceptedAtUtc = BaseTime.AddDays(4) }
            };

            IReadOnlyList<LeaderboardEntryDto> rankings = LeaderboardRanker.BuildRankings(users, accepted);

            Assert.Equal(3, rankings.Count);
            Assert.Equal("alice", rankings[0].UserName);
            Assert.Equal(1, rankings[0].TotalPoints);
            Assert.Equal("bob", rankings[1].UserName);
            Assert.Equal(0, rankings[1].TotalPoints);
            Assert.Equal("charlie", rankings[2].UserName);
            Assert.Equal(0, rankings[2].TotalPoints);
        }

        [Fact]
        public void FilterAndSort_FiltersSearchAndDifficulty_AndPreservesGlobalRank()
        {
            var rankings = new List<LeaderboardEntryDto>
            {
                new LeaderboardEntryDto { Rank = 1, UserId = 1, UserName = "alice_pro", EasyCount = 1, MediumCount = 0, HardCount = 3, TotalPoints = 10 },
                new LeaderboardEntryDto { Rank = 2, UserId = 2, UserName = "bob_dev", EasyCount = 5, MediumCount = 2, HardCount = 0, TotalPoints = 9 },
                new LeaderboardEntryDto { Rank = 3, UserId = 3, UserName = "alice_jr", EasyCount = 2, MediumCount = 1, HardCount = 1, TotalPoints = 7 }
            };

            IReadOnlyList<LeaderboardEntryDto> searchResult = LeaderboardRanker.FilterAndSort(
                rankings,
                new LeaderboardFilterOptions { Search = "ALICE" });
            Assert.Equal(2, searchResult.Count);
            Assert.Equal(1, searchResult[0].Rank);
            Assert.Equal(3, searchResult[1].Rank);

            IReadOnlyList<LeaderboardEntryDto> hardFiltered = LeaderboardRanker.FilterAndSort(
                rankings,
                new LeaderboardFilterOptions { DifficultyFilter = Difficulty.Hard });
            Assert.Equal(2, hardFiltered.Count);
            Assert.Equal("alice_pro", hardFiltered[0].UserName);
            Assert.Equal("alice_jr", hardFiltered[1].UserName);

            IReadOnlyList<LeaderboardEntryDto> solvedSorted = LeaderboardRanker.FilterAndSort(
                rankings,
                new LeaderboardFilterOptions { Sort = LeaderboardSort.SolvedDesc });
            Assert.Equal("bob_dev", solvedSorted[0].UserName);
            Assert.Equal(2, solvedSorted[0].Rank);
            Assert.Equal("alice_pro", solvedSorted[1].UserName);
            Assert.Equal("alice_jr", solvedSorted[2].UserName);

            IReadOnlyList<LeaderboardEntryDto> hardSorted = LeaderboardRanker.FilterAndSort(
                rankings,
                new LeaderboardFilterOptions { Sort = LeaderboardSort.HardDesc });
            Assert.Equal("alice_pro", hardSorted[0].UserName);
            Assert.Equal("alice_jr", hardSorted[1].UserName);
            Assert.Equal("bob_dev", hardSorted[2].UserName);
        }
    }
}
