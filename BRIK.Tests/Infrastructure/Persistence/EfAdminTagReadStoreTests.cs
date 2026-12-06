using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application;
using BRIK.Application.Abstractions;
using BRIK.Application.Admin;
using BRIK.Application.Common;
using BRIK.Domain.Entities;
using BRIK.Domain.Interfaces;
using BRIK.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace BRIK.Tests.Infrastructure.Persistence
{
    [Collection(DatabaseCollection.Name)]
    [Trait("Category", "Database")]
    public sealed class EfAdminTagReadStoreTests
    {
        private static readonly DateTime Now = DatabaseFixture.Now;
        private readonly DatabaseFixture _fx;

        public EfAdminTagReadStoreTests(DatabaseFixture fx)
        {
            _fx = fx;
        }

        [Fact]
        public async Task GetTagsAsync_CountsProblemTagsAndOrdersByName()
        {
            Tag tagZeta;
            Tag tagAlpha;
            Tag tagMid;
            string publishedTitle;
            string draftTitle;

            using (var db = _fx.CreateContext())
            {
                // Insert out of alphabetical order to verify SQL ORDER BY Name.
                tagZeta = Tag.Create(DatabaseFixture.Unique("Zeta-"), Now);
                tagAlpha = Tag.Create(DatabaseFixture.Unique("Alpha-"), Now);
                tagMid = Tag.Create(DatabaseFixture.Unique("Mid-"), Now);

                db.Tags.Add(tagZeta);
                db.Tags.Add(tagAlpha);
                db.Tags.Add(tagMid);
                db.SaveChanges();

                Problem publishedProblem = DatabaseFixture.NewProblem(DatabaseFixture.Unique("tag-pub-"));
                publishedProblem.AddTestCase("1", "1", false, 1, Now);
                publishedProblem.AddTestCase("2", "2", true, 2, Now);
                publishedProblem.Publish();
                publishedProblem.SetTags(new[] { tagAlpha, tagMid });

                Problem draftProblem = DatabaseFixture.NewProblem(DatabaseFixture.Unique("tag-drf-"));
                draftProblem.SetTags(new[] { tagAlpha });

                db.Problems.Add(publishedProblem);
                db.Problems.Add(draftProblem);
                db.SaveChanges();

                publishedTitle = publishedProblem.Title;
                draftTitle = draftProblem.Title;
            }

            using (ServiceProvider provider = BuildProvider())
            using (IServiceScope scope = provider.CreateScope())
            {
                var readStore = scope.ServiceProvider.GetRequiredService<IAdminTagReadStore>();
                IReadOnlyList<AdminTagListItemDto> items = await readStore.GetTagsAsync(CancellationToken.None);

                int alphaIndex = FindIndex(items, tagAlpha.Id);
                int midIndex = FindIndex(items, tagMid.Id);
                int zetaIndex = FindIndex(items, tagZeta.Id);

                Assert.True(alphaIndex >= 0);
                Assert.True(midIndex > alphaIndex);
                Assert.True(zetaIndex > midIndex);

                Assert.Equal(tagAlpha.Name, items[alphaIndex].Name);
                Assert.Equal(2, items[alphaIndex].ProblemCount);
                Assert.Equal(new[] { publishedTitle, draftTitle }, items[alphaIndex].ProblemTitles);
                Assert.Equal(Now, items[alphaIndex].CreatedAt);

                Assert.Equal(1, items[midIndex].ProblemCount);
                Assert.Equal(new[] { publishedTitle }, items[midIndex].ProblemTitles);
                Assert.Equal(0, items[zetaIndex].ProblemCount);
                Assert.Empty(items[zetaIndex].ProblemTitles);
            }
        }

        [Fact]
        public async Task TagRepository_Remove_DeletesProblemTagsLinksWithoutDeletingProblems()
        {
            int victimTagId;
            int survivorTagId;
            int problemWithBothId;
            int problemWithVictimOnlyId;

            using (var db = _fx.CreateContext())
            {
                Tag victim = Tag.Create(DatabaseFixture.Unique("Victim-"), Now);
                Tag survivor = Tag.Create(DatabaseFixture.Unique("Survivor-"), Now);
                db.Tags.Add(victim);
                db.Tags.Add(survivor);
                db.SaveChanges();

                victimTagId = victim.Id;
                survivorTagId = survivor.Id;

                Problem problemWithBoth = DatabaseFixture.NewProblem(DatabaseFixture.Unique("tag-both-"));
                problemWithBoth.SetTags(new[] { victim, survivor });

                Problem problemWithVictimOnly = DatabaseFixture.NewProblem(DatabaseFixture.Unique("tag-only-"));
                problemWithVictimOnly.SetTags(new[] { victim });

                db.Problems.Add(problemWithBoth);
                db.Problems.Add(problemWithVictimOnly);
                db.SaveChanges();

                problemWithBothId = problemWithBoth.Id;
                problemWithVictimOnlyId = problemWithVictimOnly.Id;
            }

            using (ServiceProvider provider = BuildProvider())
            {
                using (IServiceScope scope = provider.CreateScope())
                {
                    var store = scope.ServiceProvider.GetRequiredService<IAdminTagReadStore>();
                    IReadOnlyList<AdminTagListItemDto> before = await store.GetTagsAsync(CancellationToken.None);
                    Assert.Equal(2, before.Single(t => t.Id == victimTagId).ProblemCount);
                    Assert.Equal(1, before.Single(t => t.Id == survivorTagId).ProblemCount);
                }

                using (IServiceScope scope = provider.CreateScope())
                {
                    var tags = scope.ServiceProvider.GetRequiredService<ITagRepository>();
                    var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

                    Tag victim = await tags.GetByIdAsync(victimTagId, CancellationToken.None);
                    Assert.NotNull(victim);
                    tags.Remove(victim);
                    await uow.SaveChangesAsync(CancellationToken.None);
                }

                using (IServiceScope scope = provider.CreateScope())
                {
                    var store = scope.ServiceProvider.GetRequiredService<IAdminTagReadStore>();
                    IReadOnlyList<AdminTagListItemDto> after = await store.GetTagsAsync(CancellationToken.None);
                    Assert.DoesNotContain(after, t => t.Id == victimTagId);
                    Assert.Equal(1, after.Single(t => t.Id == survivorTagId).ProblemCount);
                }
            }

            using (var db = _fx.CreateContext())
            {
                Assert.False(db.Tags.Any(t => t.Id == victimTagId));
                int joinRows = db.Database.SqlQuery<int>(
                    "SELECT COUNT(*) FROM dbo.ProblemTags WHERE TagId = @p0",
                    victimTagId).Single();
                Assert.Equal(0, joinRows);

                Problem bothReloaded = db.Problems.Include("TagSet").Single(p => p.Id == problemWithBothId);
                Problem onlyReloaded = db.Problems.Include("TagSet").Single(p => p.Id == problemWithVictimOnlyId);

                Tag remaining = Assert.Single(bothReloaded.Tags);
                Assert.Equal(survivorTagId, remaining.Id);
                Assert.Empty(onlyReloaded.Tags);
            }
        }

        [Fact]
        public async Task AdminTagService_EndToEndWithDatabase_EnforcesUniquenessAndCrud()
        {
            string tagName1 = DatabaseFixture.Unique("DbTag1-");
            string tagName2 = DatabaseFixture.Unique("DbTag2-");

            using (ServiceProvider provider = BuildProvider())
            using (IServiceScope scope = provider.CreateScope())
            {
                var service = scope.ServiceProvider.GetRequiredService<IAdminTagService>();
                var queries = scope.ServiceProvider.GetRequiredService<IAdminTagQueries>();

                Result<int> create1 = await service.CreateAsync(new SaveAdminTagRequest("  " + tagName1 + "  "), CancellationToken.None);
                Assert.True(create1.IsSuccess);
                int id1 = create1.Value;

                // Duplicate case-variant rejected by DB-backed ExistsByNameAsync.
                Result<int> dupCreate = await service.CreateAsync(new SaveAdminTagRequest(tagName1.ToUpperInvariant()), CancellationToken.None);
                Assert.True(dupCreate.IsFailure);
                Assert.Equal(AdminTagErrorCodes.NameDuplicate, dupCreate.Error.Code);

                // Renaming same tag to different case succeeds.
                Result renameSelfCase = await service.RenameAsync(id1, new SaveAdminTagRequest(tagName1.ToLowerInvariant()), CancellationToken.None);
                Assert.True(renameSelfCase.IsSuccess);

                Result<int> create2 = await service.CreateAsync(new SaveAdminTagRequest(tagName2), CancellationToken.None);
                Assert.True(create2.IsSuccess);
                int id2 = create2.Value;

                // Renaming tag 2 to tag 1's name fails.
                Result renameDup = await service.RenameAsync(id2, new SaveAdminTagRequest(tagName1), CancellationToken.None);
                Assert.True(renameDup.IsFailure);
                Assert.Equal(AdminTagErrorCodes.NameDuplicate, renameDup.Error.Code);

                Result<string> delete2 = await service.DeleteAsync(id2, CancellationToken.None);
                Assert.True(delete2.IsSuccess);
                Assert.Equal(tagName2, delete2.Value);

                Result<IReadOnlyList<AdminTagListItemDto>> listed = await queries.GetTagsAsync(CancellationToken.None);
                Assert.True(listed.IsSuccess);
                Assert.Contains(listed.Value, t => t.Id == id1 && t.Name == tagName1.ToLowerInvariant());
                Assert.DoesNotContain(listed.Value, t => t.Id == id2);
            }
        }

        private ServiceProvider BuildProvider()
        {
            var services = new ServiceCollection();
            services.AddApplication();
            services.AddInfrastructure(_fx.Database.ConnectionString);
            services.AddScoped<ICurrentUser, AdminStubUser>();
            return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
        }

        private static int FindIndex(IReadOnlyList<AdminTagListItemDto> items, int tagId)
        {
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i].Id == tagId)
                {
                    return i;
                }
            }
            return -1;
        }

        private sealed class AdminStubUser : ICurrentUser
        {
            public bool IsAuthenticated { get { return true; } }
            public int? UserId { get { return 1; } }
            public string UserName { get { return "admin"; } }
            public bool IsAdmin { get { return true; } }
        }
    }
}
