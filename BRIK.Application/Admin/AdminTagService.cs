using System;
using System.Diagnostics;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Application.Common;
using BRIK.Domain.Common;
using BRIK.Domain.Entities;
using BRIK.Domain.Interfaces;

namespace BRIK.Application.Admin
{
    /// <summary>
    /// Creates, renames, and deletes algorithm tags for Admin (F-41, Q-28),
    /// enforcing Admin authorization, name length/uniqueness, and cascade detachment on delete.
    /// </summary>
    public sealed class AdminTagService : IAdminTagService
    {
        private const string NameRequiredMessage = "Vui lòng nhập tên tag.";
        private const string NameDuplicateMessage = "Tag đã tồn tại.";
        private const string TagNotFoundMessage = "Không tìm thấy tag.";

        private readonly ICurrentUser _currentUser;
        private readonly ITagRepository _tags;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IClock _clock;

        public AdminTagService(
            ICurrentUser currentUser,
            ITagRepository tags,
            IUnitOfWork unitOfWork,
            IClock clock)
        {
            if (currentUser == null) throw new ArgumentNullException("currentUser");
            if (tags == null) throw new ArgumentNullException("tags");
            if (unitOfWork == null) throw new ArgumentNullException("unitOfWork");
            if (clock == null) throw new ArgumentNullException("clock");

            _currentUser = currentUser;
            _tags = tags;
            _unitOfWork = unitOfWork;
            _clock = clock;
        }

        public async Task<Result<int>> CreateAsync(SaveAdminTagRequest request, CancellationToken cancellationToken)
        {
            Result auth = AdminAuthorization.RequireAdmin(_currentUser);
            if (auth.IsFailure)
            {
                return Result<int>.Failure(auth.Error);
            }

            Result<string> nameResult = ValidateAndNormalizeName(request);
            if (nameResult.IsFailure)
            {
                return Result<int>.Failure(nameResult.Error);
            }

            string name = nameResult.Value;
            if (await _tags.ExistsByNameAsync(name, null, cancellationToken).ConfigureAwait(false))
            {
                return Result<int>.Failure(DuplicateFailureError());
            }

            Tag tag;
            try
            {
                tag = Tag.Create(name, _clock.UtcNow);
            }
            catch (DomainException ex)
            {
                return Result<int>.Failure(DomainErrorMessages.ToError(ex));
            }

            _tags.Add(tag);

            Result saveResult = await SaveWithNameConflictAsync(cancellationToken).ConfigureAwait(false);
            if (saveResult.IsFailure)
            {
                return Result<int>.Failure(saveResult.Error);
            }

            Trace.TraceInformation(
                "Admin action: actorUserId={0}, action=TagCreate, targetTagId={1}",
                GetActorUserId(),
                tag.Id);
            return Result<int>.Success(tag.Id);
        }

        public async Task<Result> RenameAsync(int tagId, SaveAdminTagRequest request, CancellationToken cancellationToken)
        {
            Result auth = AdminAuthorization.RequireAdmin(_currentUser);
            if (auth.IsFailure)
            {
                return auth;
            }

            if (tagId <= 0)
            {
                return Result.Failure(TagNotFoundError());
            }

            Result<string> nameResult = ValidateAndNormalizeName(request);
            if (nameResult.IsFailure)
            {
                return Result.Failure(nameResult.Error);
            }

            Tag tag = await _tags.GetByIdAsync(tagId, cancellationToken).ConfigureAwait(false);
            if (tag == null)
            {
                return Result.Failure(TagNotFoundError());
            }

            string name = nameResult.Value;
            if (await _tags.ExistsByNameAsync(name, tagId, cancellationToken).ConfigureAwait(false))
            {
                return Result.Failure(DuplicateFailureError());
            }

            try
            {
                tag.Rename(name);
            }
            catch (DomainException ex)
            {
                return Result.Failure(DomainErrorMessages.ToError(ex));
            }

            Result saveResult = await SaveWithNameConflictAsync(cancellationToken).ConfigureAwait(false);
            if (saveResult.IsSuccess)
            {
                Trace.TraceInformation(
                    "Admin action: actorUserId={0}, action=TagRename, targetTagId={1}",
                    GetActorUserId(),
                    tag.Id);
            }

            return saveResult;
        }

        public async Task<Result<string>> DeleteAsync(int tagId, CancellationToken cancellationToken)
        {
            Result auth = AdminAuthorization.RequireAdmin(_currentUser);
            if (auth.IsFailure)
            {
                return Result<string>.Failure(auth.Error);
            }

            if (tagId <= 0)
            {
                return Result<string>.Failure(TagNotFoundError());
            }

            Tag tag = await _tags.GetByIdAsync(tagId, cancellationToken).ConfigureAwait(false);
            if (tag == null)
            {
                return Result<string>.Failure(TagNotFoundError());
            }

            string deletedName = tag.Name;
            _tags.Remove(tag);
            await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            Trace.TraceInformation(
                "Admin action: actorUserId={0}, action=TagDelete, targetTagId={1}",
                GetActorUserId(),
                tagId);
            return Result<string>.Success(deletedName);
        }

        private static Result<string> ValidateAndNormalizeName(SaveAdminTagRequest request)
        {
            string trimmed = request != null ? (request.Name ?? string.Empty).Trim() : string.Empty;
            if (trimmed.Length == 0)
            {
                return Result<string>.Failure(Error.Validation(
                    AdminTagErrorCodes.NameRequired,
                    NameRequiredMessage));
            }

            if (trimmed.Length > Tag.MaxNameLength)
            {
                return Result<string>.Failure(Error.Validation(
                    AdminTagErrorCodes.NameTooLong,
                    string.Format(CultureInfo.InvariantCulture, "Tên tag tối đa {0} ký tự.", Tag.MaxNameLength)));
            }

            return Result<string>.Success(trimmed);
        }

        private async Task<Result> SaveWithNameConflictAsync(CancellationToken cancellationToken)
        {
            try
            {
                await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
                return Result.Success();
            }
            catch (UniqueConstraintViolationException)
            {
                return Result.Failure(DuplicateFailureError());
            }
        }

        private int GetActorUserId()
        {
            return _currentUser.UserId.HasValue ? _currentUser.UserId.Value : 0;
        }

        private static Error DuplicateFailureError()
        {
            return Error.Conflict(AdminTagErrorCodes.NameDuplicate, NameDuplicateMessage);
        }

        private static Error TagNotFoundError()
        {
            return new Error(ErrorType.NotFound, AdminTagErrorCodes.TagNotFound, TagNotFoundMessage);
        }
    }
}
