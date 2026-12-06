using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Application.Admin;
using BRIK.Application.Common;
using BRIK.Domain.Entities;
using BRIK.Domain.Interfaces;
using BRIK.Tests.TestUtilities;
using Xunit;

namespace BRIK.Tests.Application.Admin
{
    public sealed class AdminTagServiceTests
    {
        private static readonly DateTime Now = DomainTestHelper.Now;

        // ---------- CreateAsync ----------

        [Fact]
        public async Task CreateAsync_WhenRegularUser_ReturnsForbiddenWithoutTouchingPersistence()
        {
            var tags = new FakeTagRepository();
            var uow = new FakeUnitOfWork();
            var service = CreateService(RegularUser(), tags, uow);

            Result<int> result = await service.CreateAsync(new SaveAdminTagRequest("Array"), CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Forbidden, result.Error.Type);
            Assert.Empty(tags.Added);
            Assert.Equal(0, tags.ExistsCalls);
            Assert.Equal(0, uow.SaveCount);
        }

        [Fact]
        public async Task CreateAsync_WhenGuest_ReturnsForbiddenWithoutTouchingPersistence()
        {
            var tags = new FakeTagRepository();
            var uow = new FakeUnitOfWork();
            var service = CreateService(GuestUser(), tags, uow);

            Result<int> result = await service.CreateAsync(new SaveAdminTagRequest("Array"), CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Forbidden, result.Error.Type);
            Assert.Empty(tags.Added);
            Assert.Equal(0, uow.SaveCount);
        }

        [Fact]
        public async Task CreateAsync_NullRequest_ReturnsNameRequiredWithoutSaving()
        {
            var tags = new FakeTagRepository();
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(), tags, uow);

            Result<int> result = await service.CreateAsync(null, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Validation, result.Error.Type);
            Assert.Equal(AdminTagErrorCodes.NameRequired, result.Error.Code);
            Assert.Empty(tags.Added);
            Assert.Equal(0, uow.SaveCount);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   \r\n\t  ")]
        public async Task CreateAsync_BlankOrWhitespaceName_ReturnsNameRequiredWithoutSaving(string badName)
        {
            var tags = new FakeTagRepository();
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(), tags, uow);

            Result<int> result = await service.CreateAsync(new SaveAdminTagRequest(badName), CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Validation, result.Error.Type);
            Assert.Equal(AdminTagErrorCodes.NameRequired, result.Error.Code);
            Assert.Empty(tags.Added);
            Assert.Equal(0, uow.SaveCount);
        }

        [Fact]
        public async Task CreateAsync_NameOverMaxLength_ReturnsNameTooLongWithoutSaving()
        {
            var tags = new FakeTagRepository();
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(), tags, uow);
            string tooLong = new string('A', Tag.MaxNameLength + 1);

            Result<int> result = await service.CreateAsync(new SaveAdminTagRequest(tooLong), CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Validation, result.Error.Type);
            Assert.Equal(AdminTagErrorCodes.NameTooLong, result.Error.Code);
            Assert.Empty(tags.Added);
            Assert.Equal(0, uow.SaveCount);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task CreateAsync_NameAtMaxLengthBoundary_SucceedsAndTrims(bool withSurroundingSpaces)
        {
            var tags = new FakeTagRepository { NextId = 17 };
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(), tags, uow);
            string exact50 = new string('T', Tag.MaxNameLength);
            string input = withSurroundingSpaces ? "  " + exact50 + "  " : exact50;

            Result<int> result = await service.CreateAsync(new SaveAdminTagRequest(input), CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Equal(17, result.Value);
            Tag created = Assert.Single(tags.Added);
            Assert.Equal(exact50, created.Name);
            Assert.Equal(1, uow.SaveCount);
        }

        [Fact]
        public async Task CreateAsync_ValidNameWithWhitespace_TrimsNameUsesClockAndSaves()
        {
            var tags = new FakeTagRepository { NextId = 42 };
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(), tags, uow);

            Result<int> result = await service.CreateAsync(
                new SaveAdminTagRequest("  Dynamic Programming  "),
                CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Equal(42, result.Value);
            Assert.Equal(1, tags.ExistsCalls);
            Assert.Equal("Dynamic Programming", tags.LastNameChecked);
            Assert.Null(tags.LastExcludeTagIdChecked);

            Tag created = Assert.Single(tags.Added);
            Assert.Equal("Dynamic Programming", created.Name);
            Assert.Equal(Now, created.CreatedAt);
            Assert.Equal(1, uow.SaveCount);
        }

        [Fact]
        public async Task CreateAsync_DuplicateNamePreCheck_ReturnsNameDuplicateConflictWithoutAddingOrSaving()
        {
            Tag existing = Tag.Create("Array", Now).WithId(1);
            var tags = new FakeTagRepository(existing);
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(), tags, uow);

            Result<int> result = await service.CreateAsync(new SaveAdminTagRequest("  array  "), CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Conflict, result.Error.Type);
            Assert.Equal(AdminTagErrorCodes.NameDuplicate, result.Error.Code);
            Assert.Null(tags.LastExcludeTagIdChecked);
            Assert.Empty(tags.Added);
            Assert.Equal(0, uow.SaveCount);
        }

        [Fact]
        public async Task CreateAsync_UniqueConstraintViolationOnSave_ReturnsNameDuplicateConflict()
        {
            var tags = new FakeTagRepository();
            var uow = new FakeUnitOfWork { ExceptionToThrow = new UniqueConstraintViolationException("IX_Tags_Name") };
            var service = CreateService(AdminUser(), tags, uow);

            Result<int> result = await service.CreateAsync(new SaveAdminTagRequest("Graph"), CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Conflict, result.Error.Type);
            Assert.Equal(AdminTagErrorCodes.NameDuplicate, result.Error.Code);
        }

        [Fact]
        public async Task CreateAsync_OtherExceptionOnSave_Propagates()
        {
            var uow = new FakeUnitOfWork { ExceptionToThrow = new InvalidOperationException("db down") };
            var service = CreateService(AdminUser(), new FakeTagRepository(), uow);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.CreateAsync(new SaveAdminTagRequest("Graph"), CancellationToken.None));
        }

        // ---------- RenameAsync ----------

        [Fact]
        public async Task RenameAsync_WhenRegularUser_ReturnsForbiddenWithoutTouchingPersistence()
        {
            Tag tag = Tag.Create("Array", Now).WithId(1);
            var tags = new FakeTagRepository(tag);
            var uow = new FakeUnitOfWork();
            var service = CreateService(RegularUser(), tags, uow);

            Result result = await service.RenameAsync(1, new SaveAdminTagRequest("Arrays"), CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Forbidden, result.Error.Type);
            Assert.Equal("Array", tag.Name);
            Assert.Equal(0, tags.GetByIdCalls);
            Assert.Equal(0, uow.SaveCount);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-4)]
        public async Task RenameAsync_NonPositiveId_ReturnsTagNotFoundWithoutQueryingRepository(int invalidId)
        {
            var tags = new FakeTagRepository(Tag.Create("Array", Now).WithId(1));
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(), tags, uow);

            Result result = await service.RenameAsync(invalidId, new SaveAdminTagRequest("Arrays"), CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.NotFound, result.Error.Type);
            Assert.Equal(AdminTagErrorCodes.TagNotFound, result.Error.Code);
            Assert.Equal(0, tags.GetByIdCalls);
            Assert.Equal(0, uow.SaveCount);
        }

        [Fact]
        public async Task RenameAsync_MissingTag_ReturnsTagNotFoundWithoutSaving()
        {
            var tags = new FakeTagRepository(Tag.Create("Array", Now).WithId(1));
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(), tags, uow);

            Result result = await service.RenameAsync(999, new SaveAdminTagRequest("Graph"), CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.NotFound, result.Error.Type);
            Assert.Equal(AdminTagErrorCodes.TagNotFound, result.Error.Code);
            Assert.Equal(1, tags.GetByIdCalls);
            Assert.Equal(0, uow.SaveCount);
        }

        [Fact]
        public async Task RenameAsync_NullRequest_ReturnsNameRequiredWithoutSaving()
        {
            Tag tag = Tag.Create("Array", Now).WithId(1);
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(), new FakeTagRepository(tag), uow);

            Result result = await service.RenameAsync(1, null, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Validation, result.Error.Type);
            Assert.Equal(AdminTagErrorCodes.NameRequired, result.Error.Code);
            Assert.Equal("Array", tag.Name);
            Assert.Equal(0, uow.SaveCount);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   \t  ")]
        public async Task RenameAsync_BlankName_ReturnsNameRequiredWithoutSaving(string badName)
        {
            Tag tag = Tag.Create("Array", Now).WithId(1);
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(), new FakeTagRepository(tag), uow);

            Result result = await service.RenameAsync(1, new SaveAdminTagRequest(badName), CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Validation, result.Error.Type);
            Assert.Equal(AdminTagErrorCodes.NameRequired, result.Error.Code);
            Assert.Equal("Array", tag.Name);
            Assert.Equal(0, uow.SaveCount);
        }

        [Fact]
        public async Task RenameAsync_NameOverMaxLength_ReturnsNameTooLongWithoutSaving()
        {
            Tag tag = Tag.Create("Array", Now).WithId(1);
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(), new FakeTagRepository(tag), uow);

            Result result = await service.RenameAsync(
                1,
                new SaveAdminTagRequest(new string('Z', Tag.MaxNameLength + 1)),
                CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Validation, result.Error.Type);
            Assert.Equal(AdminTagErrorCodes.NameTooLong, result.Error.Code);
            Assert.Equal("Array", tag.Name);
            Assert.Equal(0, uow.SaveCount);
        }

        [Fact]
        public async Task RenameAsync_NameAtMaxLengthBoundary_TrimsUpdatesAndSaves()
        {
            Tag tag = Tag.Create("Array", Now).WithId(1);
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(), new FakeTagRepository(tag), uow);
            string exact50 = new string('B', Tag.MaxNameLength);

            Result result = await service.RenameAsync(
                1,
                new SaveAdminTagRequest("  " + exact50 + " "),
                CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Equal(exact50, tag.Name);
            Assert.Equal(1, uow.SaveCount);
        }

        [Fact]
        public async Task RenameAsync_DuplicateNameOfAnotherTag_ReturnsNameDuplicateWithoutModifyingOrSaving()
        {
            Tag array = Tag.Create("Array", Now).WithId(1);
            Tag math = Tag.Create("Math", Now).WithId(2);
            var tags = new FakeTagRepository(array, math);
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(), tags, uow);

            Result result = await service.RenameAsync(2, new SaveAdminTagRequest("  array  "), CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Conflict, result.Error.Type);
            Assert.Equal(AdminTagErrorCodes.NameDuplicate, result.Error.Code);
            Assert.Equal(2, tags.LastExcludeTagIdChecked);
            Assert.Equal("Math", math.Name);
            Assert.Equal(0, uow.SaveCount);
        }

        [Theory]
        [InlineData("Array")]
        [InlineData("  array  ")]
        [InlineData("ARRAY")]
        public async Task RenameAsync_SameNameOrDifferentCaseOnSameTag_SucceedsViaExcludeTagId(string newName)
        {
            Tag array = Tag.Create("Array", Now).WithId(1);
            Tag math = Tag.Create("Math", Now).WithId(2);
            var tags = new FakeTagRepository(array, math);
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(), tags, uow);

            Result result = await service.RenameAsync(1, new SaveAdminTagRequest(newName), CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Equal(1, tags.LastExcludeTagIdChecked);
            Assert.Equal(newName.Trim(), array.Name);
            Assert.Equal(1, uow.SaveCount);
        }

        [Fact]
        public async Task RenameAsync_UniqueConstraintViolationOnSave_ReturnsNameDuplicateConflict()
        {
            Tag array = Tag.Create("Array", Now).WithId(1);
            var tags = new FakeTagRepository(array);
            var uow = new FakeUnitOfWork { ExceptionToThrow = new UniqueConstraintViolationException("IX_Tags_Name") };
            var service = CreateService(AdminUser(), tags, uow);

            Result result = await service.RenameAsync(1, new SaveAdminTagRequest("Greedy"), CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Conflict, result.Error.Type);
            Assert.Equal(AdminTagErrorCodes.NameDuplicate, result.Error.Code);
        }

        // ---------- DeleteAsync ----------

        [Fact]
        public async Task DeleteAsync_WhenNotAdmin_ReturnsForbiddenWithoutTouchingPersistence()
        {
            Tag tag = Tag.Create("Array", Now).WithId(1);
            var tags = new FakeTagRepository(tag);
            var uow = new FakeUnitOfWork();
            var service = CreateService(RegularUser(), tags, uow);

            Result<string> result = await service.DeleteAsync(1, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Forbidden, result.Error.Type);
            Assert.Empty(tags.Removed);
            Assert.Equal(0, tags.GetByIdCalls);
            Assert.Equal(0, uow.SaveCount);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-2)]
        public async Task DeleteAsync_NonPositiveId_ReturnsTagNotFoundWithoutQueryingRepository(int invalidId)
        {
            var tags = new FakeTagRepository(Tag.Create("Array", Now).WithId(1));
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(), tags, uow);

            Result<string> result = await service.DeleteAsync(invalidId, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.NotFound, result.Error.Type);
            Assert.Equal(AdminTagErrorCodes.TagNotFound, result.Error.Code);
            Assert.Equal(0, tags.GetByIdCalls);
            Assert.Empty(tags.Removed);
            Assert.Equal(0, uow.SaveCount);
        }

        [Fact]
        public async Task DeleteAsync_MissingTag_ReturnsTagNotFoundWithoutRemovingOrSaving()
        {
            var tags = new FakeTagRepository(Tag.Create("Array", Now).WithId(1));
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(), tags, uow);

            Result<string> result = await service.DeleteAsync(999, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.NotFound, result.Error.Type);
            Assert.Equal(AdminTagErrorCodes.TagNotFound, result.Error.Code);
            Assert.Equal(1, tags.GetByIdCalls);
            Assert.Empty(tags.Removed);
            Assert.Equal(0, uow.SaveCount);
        }

        [Fact]
        public async Task DeleteAsync_ExistingTag_ReturnsDeletedNameCallsRemoveAndSaves()
        {
            Tag array = Tag.Create("Array", Now).WithId(5);
            var tags = new FakeTagRepository(array);
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(), tags, uow);

            Result<string> result = await service.DeleteAsync(5, CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Equal("Array", result.Value);
            Tag removed = Assert.Single(tags.Removed);
            Assert.Same(array, removed);
            Assert.Equal(1, uow.SaveCount);
        }

        private static AdminTagService CreateService(ICurrentUser currentUser, FakeTagRepository tags, FakeUnitOfWork uow)
        {
            return new AdminTagService(currentUser, tags, uow, new FixedClock(Now));
        }

        private static ICurrentUser AdminUser() { return new StubCurrentUser(true, 1, "admin", true); }
        private static ICurrentUser RegularUser() { return new StubCurrentUser(true, 2, "alice", false); }
        private static ICurrentUser GuestUser() { return new StubCurrentUser(false, null, null, false); }

        private sealed class FakeTagRepository : ITagRepository
        {
            private readonly List<Tag> _store;

            public FakeTagRepository(params Tag[] seed)
            {
                _store = new List<Tag>(seed);
            }

            public int NextId { get; set; } = 1;
            public int GetByIdCalls { get; private set; }
            public int ExistsCalls { get; private set; }
            public string LastNameChecked { get; private set; }
            public int? LastExcludeTagIdChecked { get; private set; }
            public List<Tag> Added { get; } = new List<Tag>();
            public List<Tag> Removed { get; } = new List<Tag>();

            public Task<Tag> GetByIdAsync(int id, CancellationToken cancellationToken)
            {
                GetByIdCalls++;
                return Task.FromResult(_store.FirstOrDefault(t => t.Id == id));
            }

            public Task<bool> ExistsByNameAsync(string name, int? excludeTagId, CancellationToken cancellationToken)
            {
                ExistsCalls++;
                LastNameChecked = name;
                LastExcludeTagIdChecked = excludeTagId;

                if (string.IsNullOrWhiteSpace(name))
                {
                    return Task.FromResult(false);
                }

                string trimmed = name.Trim();
                bool exists = _store.Any(t =>
                    string.Equals(t.Name, trimmed, StringComparison.OrdinalIgnoreCase)
                    && (!excludeTagId.HasValue || t.Id != excludeTagId.Value));
                return Task.FromResult(exists);
            }

            public void Add(Tag tag)
            {
                if (NextId > 0)
                {
                    tag.WithId(NextId++);
                }
                _store.Add(tag);
                Added.Add(tag);
            }

            public void Remove(Tag tag)
            {
                _store.Remove(tag);
                Removed.Add(tag);
            }

            public Task<IReadOnlyList<Tag>> GetByIdsAsync(IEnumerable<int> ids, CancellationToken cancellationToken) { throw new NotImplementedException(); }
            public Task<IReadOnlyList<Tag>> GetAllAsync(CancellationToken cancellationToken) { throw new NotImplementedException(); }
        }

        private sealed class FakeUnitOfWork : IUnitOfWork
        {
            public int SaveCount { get; private set; }
            public Exception ExceptionToThrow { get; set; }

            public Task<int> SaveChangesAsync(CancellationToken cancellationToken)
            {
                if (ExceptionToThrow != null)
                {
                    throw ExceptionToThrow;
                }

                SaveCount++;
                return Task.FromResult(1);
            }
        }

        private sealed class FixedClock : IClock
        {
            public FixedClock(DateTime utcNow) { UtcNow = utcNow; }
            public DateTime UtcNow { get; private set; }
        }

        private sealed class StubCurrentUser : ICurrentUser
        {
            public StubCurrentUser(bool authenticated, int? userId, string userName, bool isAdmin)
            {
                IsAuthenticated = authenticated;
                UserId = userId;
                UserName = userName;
                IsAdmin = isAdmin;
            }

            public bool IsAuthenticated { get; private set; }
            public int? UserId { get; private set; }
            public string UserName { get; private set; }
            public bool IsAdmin { get; private set; }
        }
    }
}
