using System;
using System.Collections.Generic;
using System.Linq;
using BRIK.Domain.Enums;

namespace BRIK.Application.Submissions
{
    public sealed class SubmissionHistoryDto
    {
        public SubmissionHistoryDto(IReadOnlyList<UserSubmissionItemDto> items)
        {
            Items = items ?? Array.Empty<UserSubmissionItemDto>();
            TotalSubmissions = Items.Count;
            AcceptedSubmissions = Items.Count(s =>
                s.Status == SubmissionStatus.Completed && s.Verdict == Verdict.Accepted);
            AcceptanceRatePercent = TotalSubmissions > 0
                ? (int)Math.Round((double)AcceptedSubmissions / TotalSubmissions * 100, MidpointRounding.AwayFromZero)
                : 0;
        }

        public IReadOnlyList<UserSubmissionItemDto> Items { get; private set; }
        public int TotalSubmissions { get; private set; }
        public int AcceptedSubmissions { get; private set; }
        public int AcceptanceRatePercent { get; private set; }
    }
}
