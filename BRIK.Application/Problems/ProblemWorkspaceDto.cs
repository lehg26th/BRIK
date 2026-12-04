using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using BRIK.Domain.Enums;

namespace BRIK.Application.Problems
{
    /// <summary>
    /// Everything /Problems/Detail.aspx needs to render a problem workspace (UC-05, F-13, F-14, F-20):
    /// the public detail (sample tests only), starter code per language generated from the BR-24 signature,
    /// and whether the current user may submit. Immutable.
    /// </summary>
    public sealed class ProblemWorkspaceDto
    {
        private static readonly IReadOnlyDictionary<Language, string> NoStarterCodes =
            new ReadOnlyDictionary<Language, string>(new Dictionary<Language, string>());

        public ProblemWorkspaceDto(
            ProblemDetailDto detail,
            IDictionary<Language, string> starterCodes,
            bool isAuthenticated,
            bool canSubmit)
        {
            if (detail == null) throw new ArgumentNullException("detail");

            Detail = detail;
            StarterCodes = starterCodes == null || starterCodes.Count == 0
                ? NoStarterCodes
                : new ReadOnlyDictionary<Language, string>(new Dictionary<Language, string>(starterCodes));
            IsAuthenticated = isAuthenticated;
            CanSubmit = canSubmit;
        }

        /// <summary>Public problem detail. Contains sample tests only, never hidden tests (BR-19).</summary>
        public ProblemDetailDto Detail { get; private set; }

        /// <summary>
        /// Starter code keyed by language. Contains only the languages whose template was generated;
        /// empty when the stored signature is invalid.
        /// </summary>
        public IReadOnlyDictionary<Language, string> StarterCodes { get; private set; }

        /// <summary>True when at least one language has starter code (false when the stored signature is invalid).</summary>
        public bool HasStarterCode
        {
            get { return StarterCodes.Count > 0; }
        }

        /// <summary>False for guests: the page shows "Đăng nhập để nộp bài" instead of the submit button (GĐ-19).</summary>
        public bool IsAuthenticated { get; private set; }

        /// <summary>True only for a signed-in user on a Published problem (GĐ-09: Draft/Archived cannot be submitted).</summary>
        public bool CanSubmit { get; private set; }
    }
}
