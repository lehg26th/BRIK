using System.Threading;
using System.Threading.Tasks;
using BRIK.Domain.Entities;
using BRIK.Domain.ValueObjects;

namespace BRIK.Domain.Repositories
{
    /// <summary>
    /// Write-side access to the Problem aggregate (Problem + TestCases + tag set).
    /// Loaded aggregates contain HIDDEN tests: never map them to public pages (BR-19);
    /// public pages use read queries that project sample tests only.
    /// </summary>
    public interface IProblemRepository
    {
        /// <summary>Full tracked aggregate (all test cases + tags), ready for any Problem method.</summary>
        /// <returns>Null when not found.</returns>
        Task<Problem> GetForUpdateAsync(int id, CancellationToken cancellationToken);

        /// <summary>Same as <see cref="GetForUpdateAsync"/>, looked up by slug.</summary>
        /// <returns>Null when not found.</returns>
        Task<Problem> GetBySlugAsync(Slug slug, CancellationToken cancellationToken);

        /// <summary>BR-01 pre-check. <paramref name="excludeProblemId"/> skips the problem being edited.</summary>
        Task<bool> ExistsBySlugAsync(Slug slug, int? excludeProblemId, CancellationToken cancellationToken);

        /// <summary>BR-06: only published problems accept Run/Submit.</summary>
        Task<bool> IsPublishedAsync(int id, CancellationToken cancellationToken);

        void Add(Problem problem);

        /// <summary>
        /// Deletes the row of a test case returned by Problem.RemoveTestCase.
        /// Required: EF6 does not delete orphans of a required relationship by itself.
        /// </summary>
        void DeleteTestCase(TestCase testCase);
    }
}
