using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Application.Common;
using BRIK.Domain.Entities;
using BRIK.Domain.Interfaces;

namespace BRIK.Application.Admin
{
    /// <summary>Admin read queries for listing all problems (F-16) and populating the edit form (F-17).</summary>
    public sealed class AdminProblemQueries : IAdminProblemQueries
    {
        private readonly ICurrentUser _currentUser;
        private readonly IAdminProblemReadStore _readStore;
        private readonly ITagRepository _tags;

        public AdminProblemQueries(
            ICurrentUser currentUser,
            IAdminProblemReadStore readStore,
            ITagRepository tags)
        {
            if (currentUser == null) throw new ArgumentNullException("currentUser");
            if (readStore == null) throw new ArgumentNullException("readStore");
            if (tags == null) throw new ArgumentNullException("tags");

            _currentUser = currentUser;
            _readStore = readStore;
            _tags = tags;
        }

        public async Task<Result<IReadOnlyList<AdminProblemListItemDto>>> GetProblemsAsync(CancellationToken cancellationToken)
        {
            Result auth = AdminAuthorization.RequireAdmin(_currentUser);
            if (auth.IsFailure)
            {
                return Result<IReadOnlyList<AdminProblemListItemDto>>.Failure(auth.Error);
            }

            IReadOnlyList<AdminProblemListItemDto> problems =
                await _readStore.GetProblemsAsync(cancellationToken).ConfigureAwait(false);
            return Result<IReadOnlyList<AdminProblemListItemDto>>.Success(problems);
        }

        public async Task<Result<AdminProblemEditDto>> GetForEditAsync(int id, CancellationToken cancellationToken)
        {
            Result auth = AdminAuthorization.RequireAdmin(_currentUser);
            if (auth.IsFailure)
            {
                return Result<AdminProblemEditDto>.Failure(auth.Error);
            }

            if (id <= 0)
            {
                return Result<AdminProblemEditDto>.Failure(Error.NotFound("Problem"));
            }

            AdminProblemEditDto problem =
                await _readStore.GetForEditAsync(id, cancellationToken).ConfigureAwait(false);
            if (problem == null)
            {
                return Result<AdminProblemEditDto>.Failure(Error.NotFound("Problem"));
            }

            return Result<AdminProblemEditDto>.Success(problem);
        }

        public async Task<Result<IReadOnlyList<AdminTagOptionDto>>> GetAvailableTagsAsync(CancellationToken cancellationToken)
        {
            Result auth = AdminAuthorization.RequireAdmin(_currentUser);
            if (auth.IsFailure)
            {
                return Result<IReadOnlyList<AdminTagOptionDto>>.Failure(auth.Error);
            }

            IReadOnlyList<Tag> tags = await _tags.GetAllAsync(cancellationToken).ConfigureAwait(false);
            var options = new List<AdminTagOptionDto>(tags.Count);
            foreach (Tag tag in tags)
            {
                options.Add(new AdminTagOptionDto { Id = tag.Id, Name = tag.Name });
            }

            return Result<IReadOnlyList<AdminTagOptionDto>>.Success(options.AsReadOnly());
        }
    }
}
