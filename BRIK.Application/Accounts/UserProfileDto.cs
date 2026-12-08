using System;
using System.Collections.Generic;
using BRIK.Domain.Enums;

namespace BRIK.Application.Accounts
{
    /// <summary>
    /// Signed-in user's profile and personal statistics (F-06, F-33, GĐ-05).
    /// Statistics count only completed <see cref="SubmissionKind.Submit"/> rows on non-draft problems.
    /// </summary>
    public sealed class UserProfileDto
    {
        /// <summary>Maximum number of algorithm skills (tags) shown on the profile.</summary>
        public const int MaxSkillCount = 8;

        public UserProfileDto()
        {
            Skills = Array.Empty<ProfileSkillDto>();
        }

        public int UserId { get; set; }

        public string UserName { get; set; }

        public string Email { get; set; }

        public Role Role { get; set; }

        public DateTime CreatedAt { get; set; }

        public int TotalPoints { get; set; }

        public int SolvedTotal { get; set; }

        public int TotalProblems { get; set; }

        public int EasySolved { get; set; }

        public int EasyTotal { get; set; }

        public int MediumSolved { get; set; }

        public int MediumTotal { get; set; }

        public int HardSolved { get; set; }

        public int HardTotal { get; set; }

        public int CSharpSolved { get; set; }

        public int PythonSolved { get; set; }

        public int CppSolved { get; set; }

        public int TotalSubmissions { get; set; }

        public int AcceptedSubmissions { get; set; }

        public int WrongAnswerSubmissions { get; set; }

        public int TimeLimitSubmissions { get; set; }

        public int OtherFailedSubmissions { get; set; }

        public int BestStreakDays { get; set; }

        /// <summary>
        /// Top tags of distinct problems solved via Accepted Submit, ordered by solved count desc then tag name asc,
        /// capped at <see cref="MaxSkillCount"/>. Never null.
        /// </summary>
        public IReadOnlyList<ProfileSkillDto> Skills { get; set; }

        public double AcceptanceRatePercent
        {
            get
            {
                if (TotalSubmissions <= 0)
                {
                    return 0.0;
                }

                return Math.Round(AcceptedSubmissions * 100.0 / TotalSubmissions, 1, MidpointRounding.AwayFromZero);
            }
        }

        /// <summary>
        /// Computes the longest run of consecutive calendar days present in <paramref name="activeDates"/>.
        /// </summary>
        public static int CalculateBestStreakDays(IEnumerable<DateTime> activeDates)
        {
            return StreakCalculator.CalculateBestStreakDays(activeDates);
        }
    }
}
