using System;
using System.Collections.Generic;
using System.Linq;
using BRIK.Domain.Common;
using BRIK.Domain.Enums;
using BRIK.Domain.ValueObjects;

namespace BRIK.Domain.Entities
{
    /// <summary>
    /// Problem aggregate root. Owns its <see cref="TestCase"/>s and its tag set (ProblemTags).
    /// Enforces lengths (BR-03), limits, lifecycle (BR-17) and test Order uniqueness (BR-18).
    /// Slug uniqueness (BR-01) is a DB/Application rule.
    /// </summary>
    public class Problem : BaseEntity
    {
        public const int MaxTitleLength = 200;
        public const int MaxSlugLength = ValueObjects.Slug.MaxLength;
        public const int MaxFunctionSignatureLength = 2000;

        public const int DefaultTimeLimitMs = 2000;    // GĐ-07
        public const int DefaultMemoryLimitMb = 256;   // GĐ-07
        public const int MinTimeLimitMs = 1;
        public const int MaxTimeLimitMs = 10000;       // assumption, Q-14
        public const int MinMemoryLimitMb = 1;
        public const int MaxMemoryLimitMb = 1024;      // assumption, Q-14

        private Slug _slug;

        protected Problem()   // EF6
        {
            TestCaseSet = new List<TestCase>();
            TagSet = new List<Tag>();
        }

        public string Title { get; private set; }

        /// <summary>Persisted column "Slug" (mapped by Infrastructure). Use <see cref="Slug"/> elsewhere.</summary>
        internal string SlugValue { get; private set; }

        public Slug Slug
        {
            get
            {
                if (_slug == null || !string.Equals(_slug.Value, SlugValue, StringComparison.Ordinal))
                    _slug = SlugValue == null ? null : ValueObjects.Slug.Create(SlugValue);
                return _slug;
            }
        }

        /// <summary>Markdown source (rendered and sanitized by the web layer).</summary>
        public string Description { get; private set; }

        public Difficulty Difficulty { get; private set; }

        /// <summary>JSON function signature; its schema is validated in Application (Q-16).</summary>
        public string FunctionSignature { get; private set; }

        public int TimeLimitMs { get; private set; }
        public int MemoryLimitMb { get; private set; }
        public ProblemStatus Status { get; private set; }

        /// <summary>EF6 navigation (one-to-many, cascade). Mutate only through Problem methods.</summary>
        internal ICollection<TestCase> TestCaseSet { get; private set; }

        /// <summary>EF6 navigation (many-to-many via ProblemTags). Mutate only through Problem methods.</summary>
        internal ICollection<Tag> TagSet { get; private set; }

        /// <summary>
        /// ALL test cases (sample AND hidden), ordered by <see cref="TestCase.Order"/>.
        /// For Admin and JudgeWorker only; public pages must use <see cref="SampleTests"/> (BR-19).
        /// </summary>
        public IReadOnlyCollection<TestCase> TestCases
        {
            get { return TestCaseSet.OrderBy(t => t.Order).ToList().AsReadOnly(); }
        }

        /// <summary>Sample (non-hidden) tests only, ordered by Order. Safe for public pages (BR-19).</summary>
        public IReadOnlyCollection<TestCase> SampleTests
        {
            get { return TestCaseSet.Where(t => !t.IsHidden).OrderBy(t => t.Order).ToList().AsReadOnly(); }
        }

        public IReadOnlyCollection<Tag> Tags
        {
            get { return TagSet.ToList().AsReadOnly(); }
        }

        public bool IsPublished
        {
            get { return Status == ProblemStatus.Published; }
        }

        public int SampleTestCount
        {
            get { return TestCaseSet.Count(t => !t.IsHidden); }
        }

        public int HiddenTestCount
        {
            get { return TestCaseSet.Count(t => t.IsHidden); }
        }

        /// <summary>True when the test set satisfies BR-17 (≥ 1 sample and ≥ 1 hidden).</summary>
        public bool HasRequiredTests
        {
            get { return SampleTestCount >= 1 && HiddenTestCount >= 1; }
        }

        /// <summary>New problems always start as <see cref="ProblemStatus.Draft"/> (F-17).</summary>
        public static Problem Create(string title, Slug slug, string description, Difficulty difficulty,
                                     string functionSignature, int timeLimitMs, int memoryLimitMb, DateTime now)
        {
            var problem = new Problem { Status = ProblemStatus.Draft, CreatedAt = now };
            problem.ApplyDetails(title, slug, description, difficulty, functionSignature, timeLimitMs, memoryLimitMb);
            return problem;
        }

        /// <summary>Edits details; allowed in any status (fixing a typo in a published problem).</summary>
        public void Update(string title, Slug slug, string description, Difficulty difficulty,
                           string functionSignature, int timeLimitMs, int memoryLimitMb)
        {
            ApplyDetails(title, slug, description, difficulty, functionSignature, timeLimitMs, memoryLimitMb);
        }

        /// <summary>Draft → Published; requires ≥ 1 sample and ≥ 1 hidden test (BR-17, GĐ-08).</summary>
        public void Publish()
        {
            if (Status != ProblemStatus.Draft)
                throw new DomainException(DomainErrorCodes.ProblemInvalidTransition, "Only a draft problem can be published.");
            if (!HasRequiredTests)
                throw new DomainException(DomainErrorCodes.ProblemPublishRequiresTests,
                    "A problem needs at least one sample test and one hidden test to be published.");
            Status = ProblemStatus.Published;
        }

        /// <summary>Published → Archived. Archived is terminal (Q-07).</summary>
        public void Archive()
        {
            if (Status != ProblemStatus.Published)
                throw new DomainException(DomainErrorCodes.ProblemInvalidTransition, "Only a published problem can be archived.");
            Status = ProblemStatus.Archived;
        }

        public TestCase FindTestCase(int testCaseId)
        {
            return TestCaseSet.FirstOrDefault(t => t.Id == testCaseId && testCaseId != 0);
        }

        /// <summary>Adds a test; Order must be unique within the problem (BR-18).</summary>
        public TestCase AddTestCase(string input, string expectedOutput, bool isHidden, int order, DateTime now)
        {
            EnsureOrderIsFree(order, null);
            var testCase = TestCase.Create(Id, input, expectedOutput, isHidden, order, now);
            TestCaseSet.Add(testCase);
            return testCase;
        }

        /// <summary>
        /// Updates a test. Keeps Order unique (BR-18) and, if published, keeps ≥ 1 sample and ≥ 1 hidden (GĐ-08).
        /// </summary>
        public void UpdateTestCase(int testCaseId, string input, string expectedOutput, bool isHidden, int order)
        {
            var testCase = GetTestCase(testCaseId);
            EnsureOrderIsFree(order, testCase);

            if (IsPublished)
            {
                var others = TestCaseSet.Where(t => !ReferenceEquals(t, testCase)).ToList();
                EnsurePublishedInvariant(others.Count(t => !t.IsHidden) + (isHidden ? 0 : 1),
                                         others.Count(t => t.IsHidden) + (isHidden ? 1 : 0));
            }

            testCase.Update(input, expectedOutput, isHidden, order);
        }

        /// <summary>
        /// Removes a test and returns it so the repository can delete the row
        /// (EF6 does not delete orphans of a required relationship by itself).
        /// </summary>
        public TestCase RemoveTestCase(int testCaseId)
        {
            var testCase = GetTestCase(testCaseId);

            if (IsPublished)
            {
                EnsurePublishedInvariant(SampleTestCount - (testCase.IsHidden ? 0 : 1),
                                         HiddenTestCount - (testCase.IsHidden ? 1 : 0));
            }

            TestCaseSet.Remove(testCase);
            return testCase;
        }

        public bool HasTag(int tagId)
        {
            return tagId != 0 && TagSet.Any(t => t.Id == tagId);
        }

        /// <summary>
        /// Adds an existing (saved) tag; adding one that is already present is a no-op.
        /// Tag is its own aggregate, so Problem never creates tags through this collection.
        /// </summary>
        public void AddTag(Tag tag)
        {
            EnsurePersistedTag(tag);
            if (TagSet.Any(t => IsSameTag(t, tag))) return;
            TagSet.Add(tag);
        }

        /// <summary>Removes a tag by id; returns false when the problem did not have it.</summary>
        public bool RemoveTag(int tagId)
        {
            var tag = TagSet.FirstOrDefault(t => t.Id == tagId && tagId != 0);
            return tag != null && TagSet.Remove(tag);
        }

        /// <summary>
        /// Replaces the whole tag set (admin edit form). Duplicates are ignored.
        /// All tags must be saved; validated before any change, so a failure leaves the set untouched.
        /// </summary>
        public void SetTags(IEnumerable<Tag> tags)
        {
            var wanted = (tags ?? Enumerable.Empty<Tag>()).Where(t => t != null).ToList();
            foreach (var tag in wanted) EnsurePersistedTag(tag);

            foreach (var existing in TagSet.ToList())
            {
                if (!wanted.Any(t => IsSameTag(t, existing))) TagSet.Remove(existing);
            }

            foreach (var tag in wanted) AddTag(tag);
        }

        private void ApplyDetails(string title, Slug slug, string description, Difficulty difficulty,
                                  string functionSignature, int timeLimitMs, int memoryLimitMb)
        {
            if (slug == null) throw new DomainException(DomainErrorCodes.Required, "Slug is required.");

            Title = Guard.RequiredTrimmed(title, MaxTitleLength, "Title");
            SlugValue = slug.Value;
            _slug = slug;
            Description = Guard.RequiredVerbatim(description, "Description");
            Difficulty = Guard.DefinedEnum(difficulty, "Difficulty");
            FunctionSignature = Guard.RequiredTrimmed(functionSignature, MaxFunctionSignatureLength, "Function signature");
            TimeLimitMs = Guard.InRange(timeLimitMs, MinTimeLimitMs, MaxTimeLimitMs, "Time limit (ms)");
            MemoryLimitMb = Guard.InRange(memoryLimitMb, MinMemoryLimitMb, MaxMemoryLimitMb, "Memory limit (MB)");
        }

        private TestCase GetTestCase(int testCaseId)
        {
            var testCase = FindTestCase(testCaseId);
            if (testCase == null)
                throw new DomainException(DomainErrorCodes.TestCaseNotFound, "Test case does not belong to this problem.");
            return testCase;
        }

        private void EnsureOrderIsFree(int order, TestCase except)
        {
            if (TestCaseSet.Any(t => t.Order == order && !ReferenceEquals(t, except)))
                throw new DomainException(DomainErrorCodes.TestCaseOrderDuplicate, "Test case order " + order + " already exists.");
        }

        private static void EnsurePublishedInvariant(int sampleCount, int hiddenCount)
        {
            if (sampleCount < 1 || hiddenCount < 1)
                throw new DomainException(DomainErrorCodes.ProblemPublishedRequiresTests,
                    "A published problem must keep at least one sample test and one hidden test.");
        }

        private static void EnsurePersistedTag(Tag tag)
        {
            if (tag == null) throw new DomainException(DomainErrorCodes.Required, "Tag is required.");
            if (tag.IsTransient)
                throw new DomainException(DomainErrorCodes.TagNotPersisted, "Only saved tags can be attached to a problem.");
        }

        private static bool IsSameTag(Tag a, Tag b)
        {
            if (ReferenceEquals(a, b)) return true;
            return a.Id != 0 && a.Id == b.Id;
        }
    }
}
