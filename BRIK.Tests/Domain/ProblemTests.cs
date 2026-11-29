using System;
using System.Linq;
using BRIK.Domain.Common;
using BRIK.Domain.Entities;
using BRIK.Domain.Enums;
using BRIK.Domain.ValueObjects;
using BRIK.Tests.TestUtilities;
using Xunit;

namespace BRIK.Tests.Domain
{
    public class ProblemTests
    {
        private static readonly DateTime T0 = DomainTestHelper.Now;

        private static Problem NewProblem(int time = 2000, int mem = 256)
        {
            return Problem.Create("Two Sum", Slug.Create("two-sum"), "desc", Difficulty.Easy, "{}", time, mem, T0);
        }

        /// <summary>Draft problem with sample (order 1, id 10) and hidden (order 2, id 11).</summary>
        private static Problem WithTests(out TestCase sample, out TestCase hidden)
        {
            var p = NewProblem();
            sample = p.AddTestCase("1", "1", false, 1, T0).WithId(10);
            hidden = p.AddTestCase("2", "2", true, 2, T0).WithId(11);
            return p;
        }

        private static Problem Published(out TestCase sample, out TestCase hidden)
        {
            var p = WithTests(out sample, out hidden);
            p.Publish();
            return p;
        }

        // ---- Create / Update ----

        [Fact]
        public void Create_Valid_StartsAsDraftWithDetails()
        {
            var p = NewProblem();
            Assert.Equal(ProblemStatus.Draft, p.Status);
            Assert.False(p.IsPublished);
            Assert.Equal("Two Sum", p.Title);
            Assert.Equal("two-sum", p.Slug.Value);
            Assert.Equal(Difficulty.Easy, p.Difficulty);
            Assert.Equal(T0, p.CreatedAt);
            Assert.Empty(p.TestCases);
            Assert.Empty(p.Tags);
        }

        [Fact]
        public void Create_NullSlug_ThrowsRequired()
        {
            DomainTestHelper.AssertCode(DomainErrorCodes.Required,
                () => Problem.Create("t", null, "d", Difficulty.Easy, "{}", 1000, 256, T0));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("  ")]
        public void Create_BlankTitle_ThrowsRequired(string title)
        {
            DomainTestHelper.AssertCode(DomainErrorCodes.Required,
                () => Problem.Create(title, Slug.Create("a"), "d", Difficulty.Easy, "{}", 1000, 256, T0));
        }

        [Fact]
        public void Create_Title200Ok201TooLong()
        {
            Assert.NotNull(Problem.Create(new string('t', 200), Slug.Create("a"), "d", Difficulty.Easy, "{}", 1000, 256, T0));
            DomainTestHelper.AssertCode(DomainErrorCodes.TooLong,
                () => Problem.Create(new string('t', 201), Slug.Create("a"), "d", Difficulty.Easy, "{}", 1000, 256, T0));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("  ")]
        public void Create_BlankDescription_ThrowsRequired(string d)
        {
            DomainTestHelper.AssertCode(DomainErrorCodes.Required,
                () => Problem.Create("t", Slug.Create("a"), d, Difficulty.Easy, "{}", 1000, 256, T0));
        }

        [Fact]
        public void Create_LongDescription_IsAllowed()
        {
            Assert.NotNull(Problem.Create("t", Slug.Create("a"), new string('d', 100000), Difficulty.Easy, "{}", 1000, 256, T0));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(4)]
        public void Create_UndefinedDifficulty_ThrowsInvalidValue(int raw)
        {
            DomainTestHelper.AssertCode(DomainErrorCodes.InvalidValue,
                () => Problem.Create("t", Slug.Create("a"), "d", (Difficulty)raw, "{}", 1000, 256, T0));
        }

        [Fact]
        public void Create_FunctionSignature2000Ok2001TooLongBlankRequired()
        {
            Assert.NotNull(Problem.Create("t", Slug.Create("a"), "d", Difficulty.Easy, new string('s', 2000), 1000, 256, T0));
            DomainTestHelper.AssertCode(DomainErrorCodes.TooLong,
                () => Problem.Create("t", Slug.Create("a"), "d", Difficulty.Easy, new string('s', 2001), 1000, 256, T0));
            DomainTestHelper.AssertCode(DomainErrorCodes.Required,
                () => Problem.Create("t", Slug.Create("a"), "d", Difficulty.Easy, " ", 1000, 256, T0));
        }

        [Theory]
        [InlineData(1, true)]
        [InlineData(10000, true)]
        [InlineData(0, false)]
        [InlineData(-1, false)]
        [InlineData(10001, false)]
        public void Create_TimeLimitBoundaries(int ms, bool ok)
        {
            Action act = () => NewProblem(ms, 256);
            if (ok) act(); else DomainTestHelper.AssertCode(DomainErrorCodes.OutOfRange, act);
        }

        [Theory]
        [InlineData(1, true)]
        [InlineData(1024, true)]
        [InlineData(0, false)]
        [InlineData(-5, false)]
        [InlineData(1025, false)]
        public void Create_MemoryLimitBoundaries(int mb, bool ok)
        {
            Action act = () => NewProblem(2000, mb);
            if (ok) act(); else DomainTestHelper.AssertCode(DomainErrorCodes.OutOfRange, act);
        }

        [Fact]
        public void Update_Valid_ChangesDetailsKeepsStatus()
        {
            var p = NewProblem();
            p.Update("New", Slug.Create("new-slug"), "d2", Difficulty.Hard, "{x}", 3000, 128);
            Assert.Equal("New", p.Title);
            Assert.Equal("new-slug", p.Slug.Value);
            Assert.Equal(Difficulty.Hard, p.Difficulty);
            Assert.Equal(3000, p.TimeLimitMs);
            Assert.Equal(128, p.MemoryLimitMb);
            Assert.Equal(ProblemStatus.Draft, p.Status);
        }

        [Fact]
        public void Update_WhenPublished_IsAllowed()
        {
            TestCase s, h;
            var p = Published(out s, out h);
            p.Update("Fixed typo", Slug.Create("two-sum"), "d", Difficulty.Easy, "{}", 2000, 256);
            Assert.Equal("Fixed typo", p.Title);
            Assert.True(p.IsPublished);
        }

        [Fact]
        public void Update_InvalidLimit_ThrowsOutOfRange()
        {
            DomainTestHelper.AssertCode(DomainErrorCodes.OutOfRange,
                () => NewProblem().Update("t", Slug.Create("a"), "d", Difficulty.Easy, "{}", 0, 256));
        }

        // ---- Lifecycle BR-17 ----

        [Fact]
        public void Publish_DraftWithSampleAndHidden_BecomesPublished()
        {
            TestCase s, h;
            var p = WithTests(out s, out h);
            p.Publish();
            Assert.Equal(ProblemStatus.Published, p.Status);
        }

        [Fact]
        public void Publish_NoTests_ThrowsPublishRequiresTests()
        {
            DomainTestHelper.AssertCode(DomainErrorCodes.ProblemPublishRequiresTests, () => NewProblem().Publish());
        }

        [Fact]
        public void Publish_OnlySample_ThrowsPublishRequiresTests()
        {
            var p = NewProblem();
            p.AddTestCase("1", "1", false, 1, T0);
            DomainTestHelper.AssertCode(DomainErrorCodes.ProblemPublishRequiresTests, () => p.Publish());
            Assert.Equal(ProblemStatus.Draft, p.Status);
        }

        [Fact]
        public void Publish_OnlyHidden_ThrowsPublishRequiresTests()
        {
            var p = NewProblem();
            p.AddTestCase("1", "1", true, 1, T0);
            DomainTestHelper.AssertCode(DomainErrorCodes.ProblemPublishRequiresTests, () => p.Publish());
        }

        [Fact]
        public void Publish_WhenAlreadyPublished_ThrowsInvalidTransition()
        {
            TestCase s, h;
            var p = Published(out s, out h);
            DomainTestHelper.AssertCode(DomainErrorCodes.ProblemInvalidTransition, () => p.Publish());
        }

        [Fact]
        public void Publish_WhenArchived_ThrowsInvalidTransition()
        {
            TestCase s, h;
            var p = Published(out s, out h);
            p.Archive();
            DomainTestHelper.AssertCode(DomainErrorCodes.ProblemInvalidTransition, () => p.Publish());
        }

        [Fact]
        public void Publish_ArchivedWithoutTests_ReportsInvalidTransitionFirst()
        {
            // Status check precedes the test check; documents the order of rules.
            var p = NewProblem();
            p.AddTestCase("1", "1", false, 1, T0);
            p.AddTestCase("2", "2", true, 2, T0);
            p.Publish();
            p.Archive();
            DomainTestHelper.AssertCode(DomainErrorCodes.ProblemInvalidTransition, () => p.Publish());
        }

        [Fact]
        public void Archive_Published_BecomesArchived()
        {
            TestCase s, h;
            var p = Published(out s, out h);
            p.Archive();
            Assert.Equal(ProblemStatus.Archived, p.Status);
            Assert.False(p.IsPublished);
        }

        [Fact]
        public void Archive_Draft_ThrowsInvalidTransition()
        {
            DomainTestHelper.AssertCode(DomainErrorCodes.ProblemInvalidTransition, () => NewProblem().Archive());
        }

        [Fact]
        public void Archive_Twice_ThrowsInvalidTransition()
        {
            TestCase s, h;
            var p = Published(out s, out h);
            p.Archive();
            DomainTestHelper.AssertCode(DomainErrorCodes.ProblemInvalidTransition, () => p.Archive());
        }

        // ---- Test cases BR-18 ----

        [Fact]
        public void AddTestCase_Valid_AddedAndCounted()
        {
            var p = NewProblem();
            var t = p.AddTestCase("in", "out", false, 1, T0);
            Assert.Equal(1, p.SampleTestCount);
            Assert.Equal(0, p.HiddenTestCount);
            Assert.True(t.IsSample);
            Assert.Equal("in", t.Input);
            Assert.Equal(T0, t.CreatedAt);
        }

        [Fact]
        public void AddTestCase_DuplicateOrder_ThrowsOrderDuplicate()
        {
            var p = NewProblem();
            p.AddTestCase("1", "1", false, 1, T0);
            DomainTestHelper.AssertCode(DomainErrorCodes.TestCaseOrderDuplicate,
                () => p.AddTestCase("2", "2", true, 1, T0));
            Assert.Single(p.TestCases);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void AddTestCase_OrderBelowOne_ThrowsOutOfRange(int order)
        {
            DomainTestHelper.AssertCode(DomainErrorCodes.OutOfRange,
                () => NewProblem().AddTestCase("1", "1", false, order, T0));
        }

        [Fact]
        public void AddTestCase_OrderOne_Allowed()
        {
            Assert.Equal(1, NewProblem().AddTestCase("1", "1", false, 1, T0).Order);
        }

        [Theory]
        [InlineData(null, "x")]
        [InlineData("  ", "x")]
        [InlineData("x", null)]
        [InlineData("x", "")]
        public void AddTestCase_BlankInputOrOutput_ThrowsRequired(string input, string expected)
        {
            DomainTestHelper.AssertCode(DomainErrorCodes.Required,
                () => NewProblem().AddTestCase(input, expected, false, 1, T0));
        }

        [Fact]
        public void AddTestCase_KeepsInputVerbatim()
        {
            var t = NewProblem().AddTestCase(" 1 2\n", "3\n", false, 1, T0);
            Assert.Equal(" 1 2\n", t.Input);
            Assert.Equal("3\n", t.ExpectedOutput);
        }

        [Fact]
        public void TestCases_AreOrderedByOrder()
        {
            var p = NewProblem();
            p.AddTestCase("c", "c", false, 3, T0);
            p.AddTestCase("a", "a", false, 1, T0);
            p.AddTestCase("b", "b", true, 2, T0);
            Assert.Equal(new[] { 1, 2, 3 }, p.TestCases.Select(t => t.Order).ToArray());
        }

        [Fact]
        public void FindTestCase_IdZero_ReturnsNullEvenForTransientTest()
        {
            var p = NewProblem();
            p.AddTestCase("1", "1", false, 1, T0);
            Assert.Null(p.FindTestCase(0));
        }

        [Fact]
        public void UpdateTestCase_Draft_ChangesValues()
        {
            TestCase s, h;
            var p = WithTests(out s, out h);
            p.UpdateTestCase(10, "new", "newout", true, 5);
            Assert.Equal("new", s.Input);
            Assert.True(s.IsHidden);
            Assert.Equal(5, s.Order);
        }

        [Fact]
        public void UpdateTestCase_KeepingOwnOrder_IsAllowed()
        {
            TestCase s, h;
            var p = WithTests(out s, out h);
            p.UpdateTestCase(10, "new", "out", false, 1);
            Assert.Equal("new", s.Input);
        }

        [Fact]
        public void UpdateTestCase_OrderOfAnotherTest_ThrowsOrderDuplicate()
        {
            TestCase s, h;
            var p = WithTests(out s, out h);
            DomainTestHelper.AssertCode(DomainErrorCodes.TestCaseOrderDuplicate,
                () => p.UpdateTestCase(10, "x", "y", false, 2));
        }

        [Fact]
        public void UpdateTestCase_UnknownId_ThrowsNotFound()
        {
            TestCase s, h;
            var p = WithTests(out s, out h);
            DomainTestHelper.AssertCode(DomainErrorCodes.TestCaseNotFound,
                () => p.UpdateTestCase(999, "x", "y", false, 9));
        }

        [Fact]
        public void UpdateTestCase_IdZero_ThrowsNotFound()
        {
            var p = NewProblem();
            p.AddTestCase("1", "1", false, 1, T0);
            DomainTestHelper.AssertCode(DomainErrorCodes.TestCaseNotFound,
                () => p.UpdateTestCase(0, "x", "y", false, 9));
        }

        [Fact]
        public void UpdateTestCase_Published_ChangingLastHiddenToSample_ThrowsPublishedRequiresTests()
        {
            TestCase s, h;
            var p = Published(out s, out h);
            DomainTestHelper.AssertCode(DomainErrorCodes.ProblemPublishedRequiresTests,
                () => p.UpdateTestCase(11, "2", "2", false, 2));
            Assert.True(h.IsHidden);
        }

        [Fact]
        public void UpdateTestCase_Published_ChangingLastSampleToHidden_ThrowsPublishedRequiresTests()
        {
            TestCase s, h;
            var p = Published(out s, out h);
            DomainTestHelper.AssertCode(DomainErrorCodes.ProblemPublishedRequiresTests,
                () => p.UpdateTestCase(10, "1", "1", true, 1));
            Assert.False(s.IsHidden);
        }

        [Fact]
        public void UpdateTestCase_Published_ChangeContentOnly_IsAllowed()
        {
            TestCase s, h;
            var p = Published(out s, out h);
            p.UpdateTestCase(10, "changed", "changed", false, 1);
            Assert.Equal("changed", s.Input);
        }

        [Fact]
        public void UpdateTestCase_Published_FlipAllowedWhenAnotherOfSameKindExists()
        {
            TestCase s, h;
            var p = Published(out s, out h);
            var extra = p.AddTestCase("3", "3", false, 3, T0).WithId(12);
            p.UpdateTestCase(12, "3", "3", true, 3);
            Assert.True(extra.IsHidden);
            Assert.Equal(1, p.SampleTestCount);
            Assert.Equal(2, p.HiddenTestCount);
        }

        [Fact]
        public void UpdateTestCase_Draft_FlipLastHiddenToSample_IsAllowed()
        {
            TestCase s, h;
            var p = WithTests(out s, out h);
            p.UpdateTestCase(11, "2", "2", false, 2);
            Assert.Equal(0, p.HiddenTestCount);
        }

        [Fact]
        public void RemoveTestCase_Draft_RemovesAndReturnsIt()
        {
            TestCase s, h;
            var p = WithTests(out s, out h);
            var removed = p.RemoveTestCase(10);
            Assert.Same(s, removed);
            Assert.Single(p.TestCases);
            Assert.Equal(0, p.SampleTestCount);
        }

        [Fact]
        public void RemoveTestCase_UnknownId_ThrowsNotFound()
        {
            TestCase s, h;
            var p = WithTests(out s, out h);
            DomainTestHelper.AssertCode(DomainErrorCodes.TestCaseNotFound, () => p.RemoveTestCase(999));
        }

        [Fact]
        public void RemoveTestCase_PublishedLastSample_ThrowsPublishedRequiresTests()
        {
            TestCase s, h;
            var p = Published(out s, out h);
            DomainTestHelper.AssertCode(DomainErrorCodes.ProblemPublishedRequiresTests, () => p.RemoveTestCase(10));
            Assert.Equal(2, p.TestCases.Count);
        }

        [Fact]
        public void RemoveTestCase_PublishedLastHidden_ThrowsPublishedRequiresTests()
        {
            TestCase s, h;
            var p = Published(out s, out h);
            DomainTestHelper.AssertCode(DomainErrorCodes.ProblemPublishedRequiresTests, () => p.RemoveTestCase(11));
            Assert.Equal(2, p.TestCases.Count);
        }

        [Fact]
        public void RemoveTestCase_PublishedWithSpareOfSameKind_Succeeds()
        {
            TestCase s, h;
            var p = Published(out s, out h);
            p.AddTestCase("3", "3", false, 3, T0).WithId(12);
            p.RemoveTestCase(12);
            Assert.Equal(2, p.TestCases.Count);
        }

        [Fact]
        public void AddTestCase_WhenPublished_IsAllowed()
        {
            TestCase s, h;
            var p = Published(out s, out h);
            p.AddTestCase("3", "3", true, 3, T0);
            Assert.Equal(2, p.HiddenTestCount);
        }

        // ---- Tags ----

        private static Tag NewTag(string name, int id)
        {
            return Tag.Create(name, T0).WithId(id);
        }

        [Fact]
        public void AddTag_New_AddsAndHasTag()
        {
            var p = NewProblem();
            p.AddTag(NewTag("Array", 1));
            Assert.Single(p.Tags);
            Assert.True(p.HasTag(1));
            Assert.False(p.HasTag(2));
            Assert.False(p.HasTag(0));
        }

        [Fact]
        public void AddTag_SameInstanceTwice_IsNoOp()
        {
            var p = NewProblem();
            var tag = NewTag("Array", 1);
            p.AddTag(tag);
            p.AddTag(tag);
            Assert.Single(p.Tags);
        }

        [Fact]
        public void AddTag_DifferentInstanceSameId_IsNoOp()
        {
            var p = NewProblem();
            p.AddTag(NewTag("Array", 1));
            p.AddTag(NewTag("Array", 1));
            Assert.Single(p.Tags);
        }

        [Fact]
        public void AddTag_TransientTag_ThrowsTagNotPersisted()
        {
            var p = NewProblem();
            DomainTestHelper.AssertCode(DomainErrorCodes.TagNotPersisted, () => p.AddTag(Tag.Create("A", T0)));
            Assert.Empty(p.Tags);
        }

        [Fact]
        public void SetTags_OneTransientTag_ThrowsAndKeepsOldSet()
        {
            var p = NewProblem();
            p.AddTag(NewTag("A", 1));
            DomainTestHelper.AssertCode(DomainErrorCodes.TagNotPersisted,
                () => p.SetTags(new[] { NewTag("B", 2), Tag.Create("C", T0) }));
            Assert.Equal(new[] { 1 }, p.Tags.Select(t => t.Id).ToArray());
        }

        [Fact]
        public void SetTags_NullElementWithPersistedTags_IsSkipped()
        {
            var p = NewProblem();
            p.SetTags(new[] { null, NewTag("B", 2) });
            Assert.Equal(new[] { 2 }, p.Tags.Select(t => t.Id).ToArray());
        }

        [Fact]
        public void SampleTests_ExcludesHiddenAndIsOrderedByOrder()
        {
            var p = NewProblem();
            p.AddTestCase("c", "c", false, 3, T0);
            p.AddTestCase("h", "h", true, 2, T0);
            p.AddTestCase("a", "a", false, 1, T0);
            Assert.Equal(new[] { 1, 3 }, p.SampleTests.Select(t => t.Order).ToArray());
            Assert.All(p.SampleTests, t => Assert.False(t.IsHidden));
        }

        [Fact]
        public void SampleTests_OnlyHiddenTests_IsEmpty()
        {
            var p = NewProblem();
            p.AddTestCase("h", "h", true, 1, T0);
            Assert.Empty(p.SampleTests);
        }

        [Fact]
        public void TestCases_StillIncludesHiddenAndSample()
        {
            var p = NewProblem();
            p.AddTestCase("s", "s", false, 1, T0);
            p.AddTestCase("h", "h", true, 2, T0);
            Assert.Equal(2, p.TestCases.Count);
            Assert.Contains(p.TestCases, t => t.IsHidden);
            Assert.Contains(p.TestCases, t => !t.IsHidden);
        }

        [Fact]
        public void AddTag_Null_ThrowsRequired()
        {
            DomainTestHelper.AssertCode(DomainErrorCodes.Required, () => NewProblem().AddTag(null));
        }

        [Fact]
        public void RemoveTag_Existing_ReturnsTrue()
        {
            var p = NewProblem();
            p.AddTag(NewTag("Array", 1));
            Assert.True(p.RemoveTag(1));
            Assert.Empty(p.Tags);
        }

        [Fact]
        public void RemoveTag_Missing_ReturnsFalse()
        {
            var p = NewProblem();
            p.AddTag(NewTag("Array", 1));
            Assert.False(p.RemoveTag(2));
            Assert.False(p.RemoveTag(0));
            Assert.Single(p.Tags);
        }

        [Fact]
        public void SetTags_ReplacesWholeSetAndIgnoresDuplicatesAndNulls()
        {
            var p = NewProblem();
            p.AddTag(NewTag("A", 1));
            p.AddTag(NewTag("B", 2));
            p.SetTags(new[] { NewTag("B", 2), NewTag("C", 3), NewTag("C", 3), null });
            Assert.Equal(new[] { 2, 3 }, p.Tags.Select(t => t.Id).OrderBy(i => i).ToArray());
        }

        [Fact]
        public void SetTags_Null_ClearsAll()
        {
            var p = NewProblem();
            p.AddTag(NewTag("A", 1));
            p.SetTags(null);
            Assert.Empty(p.Tags);
        }

        // ---- Tag entity ----

        [Fact]
        public void Tag_Create_TrimsAndEnforcesLength()
        {
            Assert.Equal("Array", Tag.Create("  Array ", T0).Name);
            Assert.NotNull(Tag.Create(new string('t', 50), T0));
            DomainTestHelper.AssertCode(DomainErrorCodes.TooLong, () => Tag.Create(new string('t', 51), T0));
            DomainTestHelper.AssertCode(DomainErrorCodes.Required, () => Tag.Create(" ", T0));
        }

        [Fact]
        public void Tag_Rename_ValidatesAndUpdates()
        {
            var t = Tag.Create("A", T0);
            t.Rename(" B ");
            Assert.Equal("B", t.Name);
            DomainTestHelper.AssertCode(DomainErrorCodes.Required, () => t.Rename(null));
        }
    }
}
