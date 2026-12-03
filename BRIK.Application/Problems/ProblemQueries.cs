using System;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Application.Common;
using BRIK.Domain.ValueObjects;

namespace BRIK.Application.Problems
{
    /// <summary>
    /// Coordinates problem list/detail read queries, enforcing page size limits (NF-13),
    /// current-user context (F-11), and visibility rules (GĐ-09, BR-19).
    /// </summary>
    public sealed class ProblemQueries : IProblemQueries
    {
        public const int DefaultPageSize = 10;
        public const int MaxPageSize = 100;

        private readonly IProblemReadStore _readStore;
        private readonly ICurrentUser _currentUser;

        public ProblemQueries(IProblemReadStore readStore, ICurrentUser currentUser)
        {
            if (readStore == null) throw new ArgumentNullException("readStore");
            if (currentUser == null) throw new ArgumentNullException("currentUser");

            _readStore = readStore;
            _currentUser = currentUser;
        }

        public PagedResult<ProblemListItemDto> Search(ProblemFilter filter, int skip, int take)
        {
            var normalizedFilter = filter ?? new ProblemFilter();
            var safeSkip = NormalizeSkip(skip);
            var safeTake = ClampTake(take);
            var userId = GetAuthenticatedUserId();

            return _readStore.Search(normalizedFilter, safeSkip, safeTake, userId);
        }

        public Task<PagedResult<ProblemListItemDto>> SearchAsync(ProblemFilter filter, int skip, int take, CancellationToken cancellationToken)
        {
            var normalizedFilter = filter ?? new ProblemFilter();
            var safeSkip = NormalizeSkip(skip);
            var safeTake = ClampTake(take);
            var userId = GetAuthenticatedUserId();

            return _readStore.SearchAsync(normalizedFilter, safeSkip, safeTake, userId, cancellationToken);
        }

        public async Task<Result<ProblemDetailDto>> GetBySlugAsync(string slug, CancellationToken cancellationToken)
        {
            Slug parsedSlug;
            if (!Slug.TryCreate(slug, out parsedSlug))
                return Result<ProblemDetailDto>.Failure(Error.NotFound("Problem"));

            var detail = await _readStore.GetDetailBySlugAsync(parsedSlug.Value, _currentUser.IsAdmin, cancellationToken);
            if (detail == null)
                return Result<ProblemDetailDto>.Failure(Error.NotFound("Problem"));

            return Result<ProblemDetailDto>.Success(detail);
        }

        private int? GetAuthenticatedUserId()
        {
            if (!_currentUser.IsAuthenticated || !_currentUser.UserId.HasValue)
                return null;

            return _currentUser.UserId.Value;
        }

        private static int NormalizeSkip(int skip)
        {
            return skip < 0 ? 0 : skip;
        }

        private static int ClampTake(int take)
        {
            return Math.Min(Math.Max(take, 1), MaxPageSize);
        }
    }
}
