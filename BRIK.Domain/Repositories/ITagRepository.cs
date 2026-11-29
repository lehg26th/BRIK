using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Domain.Entities;

namespace BRIK.Domain.Repositories
{
    /// <summary>
    /// Access to the Tag aggregate. Returned tags are tracked by the same unit of work as
    /// IProblemRepository, so they can be passed to Problem.SetTags/AddTag safely.
    /// </summary>
    public interface ITagRepository
    {
        /// <returns>Null when not found.</returns>
        Task<Tag> GetByIdAsync(int id, CancellationToken cancellationToken);

        /// <summary>
        /// Tags whose id is in <paramref name="ids"/> (duplicates ignored). Unknown ids are skipped:
        /// compare the count with the requested ids to detect them.
        /// </summary>
        Task<IReadOnlyList<Tag>> GetByIdsAsync(IEnumerable<int> ids, CancellationToken cancellationToken);

        /// <summary>All tags ordered by name (filter list, admin page).</summary>
        Task<IReadOnlyList<Tag>> GetAllAsync(CancellationToken cancellationToken);

        /// <summary>Name uniqueness pre-check. <paramref name="excludeTagId"/> skips the tag being renamed.</summary>
        Task<bool> ExistsByNameAsync(string name, int? excludeTagId, CancellationToken cancellationToken);

        void Add(Tag tag);

        /// <summary>Deletes the tag; the ProblemTags rows cascade (tag is detached from every problem).</summary>
        void Remove(Tag tag);
    }
}
