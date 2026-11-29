using System;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Data.SqlClient;
using System.Linq;
using System.Reflection;
using BRIK.Domain.Entities;
using BRIK.Domain.Enums;
using BRIK.Infrastructure.Persistence;
using Xunit;

namespace BRIK.Tests.Infrastructure.Persistence
{
    [Collection(DatabaseCollection.Name)]
    [Trait("Category", "Database")]
    public class PersistenceTests
    {
        private static readonly DateTime Now = DatabaseFixture.Now;
        private readonly DatabaseFixture _fx;

        public PersistenceTests(DatabaseFixture fx)
        {
            _fx = fx;
        }

        /// <summary>Tags already exist, so they must be attached (Unchanged) before the problem graph is added.</summary>
        private int SaveProblemWithTags(Problem problem, params Tag[] existingTags)
        {
            using (var db = _fx.CreateContext())
            {
                foreach (var tag in existingTags) db.Tags.Attach(tag);
                db.Problems.Add(problem);
                db.SaveChanges();
                return problem.Id;
            }
        }

        // ---------- schema ----------

        [Fact]
        public void Migration_Applied_CreatesAllSevenTables()
        {
            using (var db = _fx.CreateContext())
            {
                var tables = db.Database.SqlQuery<string>(
                    "SELECT TABLE_NAME FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_TYPE = 'BASE TABLE'").ToList();

                foreach (var expected in new[] { "Users", "Problems", "TestCases", "Tags", "ProblemTags", "Submissions", "Comments" })
                    Assert.Contains(expected, tables);
            }
        }

        // ---------- round trips ----------

        [Fact]
        public void User_RoundTrip_PreservesValues()
        {
            var user = DatabaseFixture.NewUser();
            user.ChangeRole(Role.Admin);
            user.RegisterFailedLogin(Now);
            var id = _fx.SaveUser(user);

            using (var db = _fx.CreateContext())
            {
                var loaded = db.Users.Single(u => u.Id == id);
                Assert.Equal(user.UserName, loaded.UserName);
                Assert.Equal(user.Email, loaded.Email);
                Assert.Equal(user.PasswordHash, loaded.PasswordHash);
                Assert.Equal(Role.Admin, loaded.Role);
                Assert.False(loaded.IsLocked);
                Assert.Equal(1, loaded.FailedLoginCount);
                Assert.Equal(Now.Ticks, loaded.FailedLoginWindowStart.Value.Ticks);
                Assert.Null(loaded.LockedUntil);
                Assert.Equal(Now.Ticks, loaded.CreatedAt.Ticks);
            }
        }

        [Fact]
        public void Problem_RoundTrip_PreservesSlugEnumsTestCasesAndTags()
        {
            var tagA = Tag.Create(DatabaseFixture.Unique("t"), Now);
            var tagB = Tag.Create(DatabaseFixture.Unique("t"), Now);
            using (var db = _fx.CreateContext())
            {
                db.Tags.Add(tagA);
                db.Tags.Add(tagB);
                db.SaveChanges();
            }

            var problem = DatabaseFixture.NewProblem();
            problem.AddTestCase("1\n2", "3", false, 1, Now);
            problem.AddTestCase("  spaced  ", "x\n", true, 2, Now);
            problem.AddTag(tagA);
            problem.AddTag(tagB);
            problem.Publish();
            var id = SaveProblemWithTags(problem, tagA, tagB);

            using (var db = _fx.CreateContext())
            {
                var loaded = db.Problems.Include(p => p.TestCaseSet).Include(p => p.TagSet).Single(p => p.Id == id);

                Assert.Equal(problem.Title, loaded.Title);
                Assert.Equal(problem.Slug.Value, loaded.Slug.Value);
                Assert.Equal(problem.Description, loaded.Description);
                Assert.Equal(Difficulty.Medium, loaded.Difficulty);
                Assert.Equal(ProblemStatus.Published, loaded.Status);
                Assert.Equal(1500, loaded.TimeLimitMs);
                Assert.Equal(128, loaded.MemoryLimitMb);
                Assert.Equal(problem.FunctionSignature, loaded.FunctionSignature);
                Assert.Equal(Now.Ticks, loaded.CreatedAt.Ticks);

                var tests = loaded.TestCases.ToList();
                Assert.Equal(2, tests.Count);
                Assert.Equal(new[] { 1, 2 }, tests.Select(t => t.Order).ToArray());
                Assert.Equal(id, tests[0].ProblemId);
                Assert.Equal("1\n2", tests[0].Input);
                Assert.Equal("  spaced  ", tests[1].Input);
                Assert.Equal("x\n", tests[1].ExpectedOutput);
                Assert.False(tests[0].IsHidden);
                Assert.True(tests[1].IsHidden);

                Assert.Equal(2, loaded.Tags.Count);
                Assert.True(loaded.HasTag(tagA.Id));
                Assert.True(loaded.HasTag(tagB.Id));
            }
        }

        [Fact]
        public void Submission_RoundTrip_PreservesValuesAndLargeSource()
        {
            var userId = _fx.SaveUser(DatabaseFixture.NewUser());
            var problemId = _fx.SaveProblem(DatabaseFixture.NewProblem());
            var source = new string('x', Submission.MaxSourceLength);

            var submission = Submission.Create(userId, problemId, Language.Cpp, SubmissionKind.Submit, source, Now);
            submission.StartJudging();
            submission.Complete(Verdict.WrongAnswer, 2, 5, 321, 3, "warning: x", Now.AddMinutes(1));

            int id;
            using (var db = _fx.CreateContext())
            {
                db.Submissions.Add(submission);
                db.SaveChanges();
                id = submission.Id;
            }

            using (var db = _fx.CreateContext())
            {
                var loaded = db.Submissions.Single(s => s.Id == id);
                Assert.Equal(userId, loaded.UserId);
                Assert.Equal(problemId, loaded.ProblemId);
                Assert.Equal(Language.Cpp, loaded.Language);
                Assert.Equal(SubmissionKind.Submit, loaded.Kind);
                Assert.Equal(Submission.MaxSourceLength, loaded.SourceCode.Length);
                Assert.Equal(SubmissionStatus.Completed, loaded.Status);
                Assert.Equal(Verdict.WrongAnswer, loaded.Verdict);
                Assert.Equal(2, loaded.PassedTests);
                Assert.Equal(5, loaded.TotalTests);
                Assert.Equal(321, loaded.RuntimeMs);
                Assert.Equal(3, loaded.FailedSampleOrder);
                Assert.Equal("warning: x", loaded.CompileOutput);
                Assert.Equal(Now.AddMinutes(1).Ticks, loaded.JudgedAt.Value.Ticks);
                Assert.NotNull(loaded.RowVersion);
                Assert.Equal(8, loaded.RowVersion.Length);
            }
        }

        [Fact]
        public void Submission_PendingRoundTrip_KeepsNullableColumnsNull()
        {
            var userId = _fx.SaveUser(DatabaseFixture.NewUser());
            var problemId = _fx.SaveProblem(DatabaseFixture.NewProblem());
            var submission = Submission.Create(userId, problemId, Language.Python, SubmissionKind.Run, "print(1)", Now);

            using (var db = _fx.CreateContext())
            {
                db.Submissions.Add(submission);
                db.SaveChanges();
            }

            using (var db = _fx.CreateContext())
            {
                var loaded = db.Submissions.Single(s => s.Id == submission.Id);
                Assert.Equal(SubmissionStatus.Pending, loaded.Status);
                Assert.Null(loaded.Verdict);
                Assert.Null(loaded.RuntimeMs);
                Assert.Null(loaded.FailedSampleOrder);
                Assert.Null(loaded.CompileOutput);
                Assert.Null(loaded.JudgedAt);
            }
        }

        [Fact]
        public void Comment_WithReply_RoundTripKeepsParentLink()
        {
            var userId = _fx.SaveUser(DatabaseFixture.NewUser());
            var problemId = _fx.SaveProblem(DatabaseFixture.NewProblem());

            var root = Comment.Create(problemId, userId, "  root body  ", Now);
            using (var db = _fx.CreateContext())
            {
                db.Comments.Add(root);
                db.SaveChanges();
            }

            var reply = root.Reply(userId, "reply body", Now.AddSeconds(5));
            reply.Edit(userId, "reply edited", Now.AddSeconds(9));
            using (var db = _fx.CreateContext())
            {
                db.Comments.Add(reply);
                db.SaveChanges();
            }

            using (var db = _fx.CreateContext())
            {
                var loadedRoot = db.Comments.Single(c => c.Id == root.Id);
                var loadedReply = db.Comments.Single(c => c.Id == reply.Id);

                Assert.Equal("root body", loadedRoot.Body);
                Assert.Null(loadedRoot.ParentId);
                Assert.False(loadedRoot.IsReply);
                Assert.Equal(root.Id, loadedReply.ParentId);
                Assert.True(loadedReply.IsReply);
                Assert.Equal(problemId, loadedReply.ProblemId);
                Assert.Equal(userId, loadedReply.AuthorId);
                Assert.Equal("reply edited", loadedReply.Body);
                Assert.Equal(Now.AddSeconds(9).Ticks, loadedReply.EditedAt.Value.Ticks);
                Assert.False(loadedReply.IsDeleted);
            }
        }

        // ---------- unique indexes ----------

        [Fact]
        public void SaveChanges_DuplicateUserName_ThrowsDbUpdateException()
        {
            var first = DatabaseFixture.NewUser();
            _fx.SaveUser(first);
            var dup = User.Register(first.UserName, DatabaseFixture.Unique("e") + "@example.com", "h", Now);

            using (var db = _fx.CreateContext())
            {
                db.Users.Add(dup);
                Assert.Throws<DbUpdateException>(() => db.SaveChanges());
            }
        }

        [Fact]
        public void SaveChanges_DuplicateEmail_ThrowsDbUpdateException()
        {
            var first = DatabaseFixture.NewUser();
            _fx.SaveUser(first);
            var dup = User.Register(DatabaseFixture.Unique("u"), first.Email, "h", Now);

            using (var db = _fx.CreateContext())
            {
                db.Users.Add(dup);
                Assert.Throws<DbUpdateException>(() => db.SaveChanges());
            }
        }

        [Fact]
        public void SaveChanges_DuplicateSlug_ThrowsDbUpdateException()
        {
            var first = DatabaseFixture.NewProblem();
            _fx.SaveProblem(first);
            var dup = DatabaseFixture.NewProblem(first.Slug.Value);

            using (var db = _fx.CreateContext())
            {
                db.Problems.Add(dup);
                Assert.Throws<DbUpdateException>(() => db.SaveChanges());
            }
        }

        [Fact]
        public void SaveChanges_DuplicateTagName_ThrowsDbUpdateException()
        {
            var name = DatabaseFixture.Unique("t");
            using (var db = _fx.CreateContext())
            {
                db.Tags.Add(Tag.Create(name, Now));
                db.SaveChanges();
            }

            using (var db = _fx.CreateContext())
            {
                db.Tags.Add(Tag.Create(name, Now));
                Assert.Throws<DbUpdateException>(() => db.SaveChanges());
            }
        }

        [Fact]
        public void SaveChanges_DuplicateTestCaseOrderInProblem_ThrowsDbUpdateException()
        {
            var problem = DatabaseFixture.NewProblem();
            problem.AddTestCase("a", "b", false, 1, Now);
            problem.AddTestCase("c", "d", true, 2, Now);
            var id = _fx.SaveProblem(problem);

            using (var db = _fx.CreateContext())
            {
                var loaded = db.Problems.Include(p => p.TestCaseSet).Single(p => p.Id == id);
                var second = loaded.TestCases.Single(t => t.Order == 2);

                // The domain forbids this (BR-18); bypass it to prove the DB index is the last line of defense.
                typeof(TestCase).GetProperty("Order", BindingFlags.Public | BindingFlags.Instance).SetValue(second, 1);

                Assert.Throws<DbUpdateException>(() => db.SaveChanges());
            }
        }

        [Fact]
        public void SaveChanges_SameTestCaseOrderInDifferentProblems_IsAllowed()
        {
            var p1 = DatabaseFixture.NewProblem();
            p1.AddTestCase("a", "b", false, 1, Now);
            var p2 = DatabaseFixture.NewProblem();
            p2.AddTestCase("a", "b", false, 1, Now);

            _fx.SaveProblem(p1);
            _fx.SaveProblem(p2);

            using (var db = _fx.CreateContext())
            {
                Assert.Equal(1, db.Set<TestCase>().Count(t => t.ProblemId == p1.Id && t.Order == 1));
                Assert.Equal(1, db.Set<TestCase>().Count(t => t.ProblemId == p2.Id && t.Order == 1));
            }
        }

        // ---------- concurrency ----------

        [Fact]
        public void SaveChanges_TwoContextsClaimSameSubmission_SecondThrowsConcurrencyException()
        {
            var userId = _fx.SaveUser(DatabaseFixture.NewUser());
            var problemId = _fx.SaveProblem(DatabaseFixture.NewProblem());
            var submission = Submission.Create(userId, problemId, Language.CSharp, SubmissionKind.Submit, "code", Now);
            using (var db = _fx.CreateContext())
            {
                db.Submissions.Add(submission);
                db.SaveChanges();
            }

            using (var workerA = _fx.CreateContext())
            using (var workerB = _fx.CreateContext())
            {
                var a = workerA.Submissions.Single(s => s.Id == submission.Id);
                var b = workerB.Submissions.Single(s => s.Id == submission.Id);

                a.StartJudging();
                workerA.SaveChanges();

                b.StartJudging();
                Assert.Throws<DbUpdateConcurrencyException>(() => workerB.SaveChanges());
            }

            using (var db = _fx.CreateContext())
            {
                Assert.Equal(SubmissionStatus.Running, db.Submissions.Single(s => s.Id == submission.Id).Status);
            }
        }

        [Fact]
        public void SaveChanges_UpdatingSubmission_ChangesRowVersion()
        {
            var userId = _fx.SaveUser(DatabaseFixture.NewUser());
            var problemId = _fx.SaveProblem(DatabaseFixture.NewProblem());
            var submission = Submission.Create(userId, problemId, Language.Python, SubmissionKind.Run, "code", Now);
            byte[] before;
            using (var db = _fx.CreateContext())
            {
                db.Submissions.Add(submission);
                db.SaveChanges();
                before = (byte[])submission.RowVersion.Clone();
            }

            using (var db = _fx.CreateContext())
            {
                var loaded = db.Submissions.Single(s => s.Id == submission.Id);
                loaded.StartJudging();
                db.SaveChanges();
                Assert.NotEqual(before, loaded.RowVersion);
            }
        }

        // ---------- cascade / delete behaviour ----------

        [Fact]
        public void DeleteProblem_CascadesToTestCasesAndProblemTags_ButKeepsTags()
        {
            var tag = Tag.Create(DatabaseFixture.Unique("t"), Now);
            using (var db = _fx.CreateContext())
            {
                db.Tags.Add(tag);
                db.SaveChanges();
            }

            var problem = DatabaseFixture.NewProblem();
            problem.AddTestCase("a", "b", false, 1, Now);
            problem.AddTestCase("c", "d", true, 2, Now);
            problem.AddTag(tag);
            var id = SaveProblemWithTags(problem, tag);

            using (var db = _fx.CreateContext())
            {
                // Raw SQL so the cascade is performed by the database, not by EF.
                db.Database.ExecuteSqlCommand("DELETE FROM dbo.Problems WHERE Id = @p0", id);

                Assert.Equal(0, db.Database.SqlQuery<int>("SELECT COUNT(*) FROM dbo.TestCases WHERE ProblemId = @p0", id).Single());
                Assert.Equal(0, db.Database.SqlQuery<int>("SELECT COUNT(*) FROM dbo.ProblemTags WHERE ProblemId = @p0", id).Single());
                Assert.Equal(1, db.Tags.Count(t => t.Id == tag.Id));
            }
        }

        [Fact]
        public void RemoveTestCase_ThenSetRemove_DeletesOnlyThatRow()
        {
            var problem = DatabaseFixture.NewProblem();
            problem.AddTestCase("a", "1", false, 1, Now);
            problem.AddTestCase("b", "2", true, 2, Now);
            problem.AddTestCase("c", "3", true, 3, Now);
            var id = _fx.SaveProblem(problem);

            int removedId;
            using (var db = _fx.CreateContext())
            {
                var loaded = db.Problems.Include(p => p.TestCaseSet).Single(p => p.Id == id);
                var target = loaded.TestCases.Single(t => t.Order == 2);
                var removed = loaded.RemoveTestCase(target.Id);
                removedId = removed.Id;
                db.Set<TestCase>().Remove(removed);
                db.SaveChanges();
            }

            using (var db = _fx.CreateContext())
            {
                var remaining = db.Set<TestCase>().Where(t => t.ProblemId == id).OrderBy(t => t.Order).ToList();
                Assert.Equal(new[] { 1, 3 }, remaining.Select(t => t.Order).ToArray());
                Assert.DoesNotContain(remaining, t => t.Id == removedId);
            }
        }

        [Fact]
        public void DeleteUser_WithSubmission_IsRejectedByForeignKey()
        {
            var userId = _fx.SaveUser(DatabaseFixture.NewUser());
            var problemId = _fx.SaveProblem(DatabaseFixture.NewProblem());
            using (var db = _fx.CreateContext())
            {
                db.Submissions.Add(Submission.Create(userId, problemId, Language.Python, SubmissionKind.Run, "x", Now));
                db.SaveChanges();
            }

            using (var db = _fx.CreateContext())
            {
                db.Users.Remove(db.Users.Single(u => u.Id == userId));
                Assert.Throws<DbUpdateException>(() => db.SaveChanges());
            }
        }

        [Fact]
        public void DeleteProblem_WithSubmission_IsRejectedByForeignKey()
        {
            var userId = _fx.SaveUser(DatabaseFixture.NewUser());
            var problemId = _fx.SaveProblem(DatabaseFixture.NewProblem());
            using (var db = _fx.CreateContext())
            {
                db.Submissions.Add(Submission.Create(userId, problemId, Language.Python, SubmissionKind.Run, "x", Now));
                db.SaveChanges();
            }

            using (var db = _fx.CreateContext())
            {
                db.Problems.Remove(db.Problems.Single(p => p.Id == problemId));
                Assert.Throws<DbUpdateException>(() => db.SaveChanges());
            }
        }

        [Fact]
        public void DeleteProblem_WithComment_IsRejectedByForeignKey()
        {
            var userId = _fx.SaveUser(DatabaseFixture.NewUser());
            var problemId = _fx.SaveProblem(DatabaseFixture.NewProblem());
            using (var db = _fx.CreateContext())
            {
                db.Comments.Add(Comment.Create(problemId, userId, "hello", Now));
                db.SaveChanges();
            }

            using (var db = _fx.CreateContext())
            {
                db.Problems.Remove(db.Problems.Single(p => p.Id == problemId));
                Assert.Throws<DbUpdateException>(() => db.SaveChanges());
            }
        }

        [Fact]
        public void DeleteRootComment_WithReply_IsRejectedByForeignKey()
        {
            var userId = _fx.SaveUser(DatabaseFixture.NewUser());
            var problemId = _fx.SaveProblem(DatabaseFixture.NewProblem());
            var root = Comment.Create(problemId, userId, "root", Now);
            using (var db = _fx.CreateContext())
            {
                db.Comments.Add(root);
                db.SaveChanges();
            }
            var reply = root.Reply(userId, "reply", Now);
            using (var db = _fx.CreateContext())
            {
                db.Comments.Add(reply);
                db.SaveChanges();
            }

            using (var db = _fx.CreateContext())
            {
                db.Comments.Remove(db.Comments.Single(c => c.Id == root.Id));
                Assert.Throws<DbUpdateException>(() => db.SaveChanges());
            }
        }

        [Fact]
        public void SaveChanges_SubmissionForUnknownUser_IsRejectedByForeignKey()
        {
            var problemId = _fx.SaveProblem(DatabaseFixture.NewProblem());
            using (var db = _fx.CreateContext())
            {
                db.Submissions.Add(Submission.Create(int.MaxValue, problemId, Language.Python, SubmissionKind.Run, "x", Now));
                Assert.Throws<DbUpdateException>(() => db.SaveChanges());
            }
        }

        // ---------- column lengths ----------

        [Fact]
        public void Insert_TagNameLongerThanColumn_IsRejectedByDatabase()
        {
            var tooLong = new string('a', Tag.MaxNameLength + 1);
            using (var db = _fx.CreateContext())
            {
                // Domain blocks this value first (Guard); raw SQL proves the column itself is limited to 50.
                Assert.ThrowsAny<SqlException>(() => db.Database.ExecuteSqlCommand(
                    "INSERT INTO dbo.Tags (Name, CreatedAt) VALUES (@p0, SYSUTCDATETIME())", tooLong));
            }
        }

        [Fact]
        public void Insert_TagNameAtMaxLength_IsAccepted()
        {
            var name = new string('b', Tag.MaxNameLength - 12) + Guid.NewGuid().ToString("N").Substring(0, 12);
            using (var db = _fx.CreateContext())
            {
                db.Tags.Add(Tag.Create(name, Now));
                db.SaveChanges();
            }
            using (var db = _fx.CreateContext())
            {
                Assert.Equal(1, db.Tags.Count(t => t.Name == name));
            }
        }
    }
}
