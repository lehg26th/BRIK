using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using BRIK.Domain.Entities;
using BRIK.Domain.Enums;
using BRIK.Domain.ValueObjects;
using BRIK.Infrastructure.Security;

namespace BRIK.Infrastructure.Persistence.Seed
{
    /// <summary>
    /// Demo/reference data, called from <c>Migrations.Configuration.Seed</c>, which EF6 runs after
    /// EVERY <c>Update-Database</c> (not only the first one, and not only in Debug).
    ///
    /// Idempotent by natural key: tags by <see cref="Tag.Name"/>, problems by Slug. A row is only
    /// inserted when it does not exist yet; existing rows are never updated or overwritten.
    /// Consequence (accepted for this project): a seeded tag/problem that an admin deleted or renamed
    /// is created again on the next Update-Database.
    ///
    /// Name/slug matching follows the database: the default SQL Server collation is case-insensitive,
    /// so the existence checks (translated to SQL) ignore case, and the in-memory tag lookup uses
    /// <see cref="StringComparer.OrdinalIgnoreCase"/> as well (an admin renaming "Array" to "array"
    /// does not break the seed). The Tags.Name unique index guarantees no case-only duplicates.
    /// Slugs are always lower-case (Slug value object), so they compare the same either way.
    ///
    /// FunctionSignature format (agreed in Q-16):
    ///   {"name":"&lt;method&gt;","params":[{"name":"&lt;p&gt;","type":"&lt;t&gt;"},...],"returns":"&lt;t&gt;"}
    ///   with t in { int, long, double, bool, string, int[], string[] }.
    /// Test input: one line per parameter, in parameter order, each line a JSON value;
    /// expected output is a single JSON value.
    ///
    /// Seeds the initial admin account when an admin password is configured in AppSettings
    /// ("Seed:AdminPassword") and no Admin account exists yet.
    /// </summary>
    internal static class DbSeeder
    {
        public const string AdminPasswordSettingKey = "Seed:AdminPassword";
        public const string DefaultAdminUserName = "admin";
        public const string DefaultAdminEmail = "admin@brik.local";

        /// <summary>Fixed UTC time for seeded rows (deterministic, no DateTime.Now).</summary>
        public static readonly DateTime SeedTimestampUtc = new DateTime(2026, 11, 29, 0, 0, 0, DateTimeKind.Utc);

        private static readonly string[] TagNames =
        {
            "Array", "String", "Hash Table", "Math", "Two Pointers", "Dynamic Programming"
        };

        public static void Seed(AppDbContext db, DateTime now)
        {
            if (db == null) throw new ArgumentNullException("db");

            SeedTags(db, now);
            db.SaveChanges();   // tags must have ids before Problem.AddTag accepts them

            var tags = db.Tags.ToList().ToDictionary(t => t.Name, StringComparer.OrdinalIgnoreCase);

            SeedTwoSum(db, tags, now);
            SeedValidParentheses(db, tags, now);
            SeedLongestSubstring(db, tags, now);
            SeedAdmin(db, ConfigurationManager.AppSettings[AdminPasswordSettingKey], now);
            db.SaveChanges();
        }

        public static bool SeedAdmin(AppDbContext db, string adminPassword, DateTime now)
        {
            if (db == null) throw new ArgumentNullException("db");
            if (string.IsNullOrWhiteSpace(adminPassword)) return false;

            bool exists = db.Users.Any(u =>
                u.Role == Role.Admin
                || u.UserName == DefaultAdminUserName
                || u.Email == DefaultAdminEmail);
            if (exists) return false;

            var hasher = new Pbkdf2PasswordHasher();
            var admin = User.Register(DefaultAdminUserName, DefaultAdminEmail, hasher.Hash(adminPassword), now);
            admin.ChangeRole(Role.Admin);
            db.Users.Add(admin);
            return true;
        }

        private static void SeedTags(AppDbContext db, DateTime now)
        {
            foreach (var name in TagNames)
            {
                var exists = db.Tags.Any(t => t.Name == name);
                if (!exists) db.Tags.Add(Tag.Create(name, now));
            }
        }

        private static void SeedTwoSum(AppDbContext db, IDictionary<string, Tag> tags, DateTime now)
        {
            const string slug = "two-sum";
            if (ProblemExists(db, slug)) return;

            var problem = Problem.Create(
                "Two Sum",
                Slug.Create(slug),
                "Cho mảng số nguyên `nums` và số nguyên `target`, trả về **chỉ số** của hai phần tử có tổng bằng `target`.\n\n" +
                "Mỗi input có đúng một đáp án, không dùng một phần tử hai lần. Trả về hai chỉ số theo thứ tự tăng dần.\n\n" +
                "**Ràng buộc:** `2 <= nums.length <= 10^4`, `-10^9 <= nums[i], target <= 10^9`.",
                Difficulty.Easy,
                "{\"name\":\"twoSum\",\"params\":[{\"name\":\"nums\",\"type\":\"int[]\"},{\"name\":\"target\",\"type\":\"int\"}],\"returns\":\"int[]\"}",
                Problem.DefaultTimeLimitMs,
                Problem.DefaultMemoryLimitMb,
                now);

            problem.AddTestCase("[2,7,11,15]\n9", "[0,1]", false, 1, now);
            problem.AddTestCase("[3,2,4]\n6", "[1,2]", false, 2, now);
            problem.AddTestCase("[3,3]\n6", "[0,1]", true, 3, now);
            problem.AddTestCase("[-1,-2,-3,-4,-5]\n-8", "[2,4]", true, 4, now);
            problem.AddTestCase("[0,4,3,0]\n0", "[0,3]", true, 5, now);

            AttachTags(problem, tags, "Array", "Hash Table");
            problem.Publish();
            db.Problems.Add(problem);
        }

        private static void SeedValidParentheses(AppDbContext db, IDictionary<string, Tag> tags, DateTime now)
        {
            const string slug = "valid-parentheses";
            if (ProblemExists(db, slug)) return;

            var problem = Problem.Create(
                "Valid Parentheses",
                Slug.Create(slug),
                "Cho chuỗi `s` chỉ gồm các ký tự `(`, `)`, `{`, `}`, `[`, `]`. Trả về `true` nếu chuỗi hợp lệ:\n\n" +
                "1. Mỗi dấu mở được đóng bởi dấu đóng cùng loại.\n" +
                "2. Các dấu mở được đóng đúng thứ tự.\n\n" +
                "**Ràng buộc:** `1 <= s.length <= 10^4`.",
                Difficulty.Easy,
                "{\"name\":\"isValid\",\"params\":[{\"name\":\"s\",\"type\":\"string\"}],\"returns\":\"bool\"}",
                Problem.DefaultTimeLimitMs,
                Problem.DefaultMemoryLimitMb,
                now);

            problem.AddTestCase("\"()\"", "true", false, 1, now);
            problem.AddTestCase("\"()[]{}\"", "true", false, 2, now);
            problem.AddTestCase("\"(]\"", "false", false, 3, now);
            problem.AddTestCase("\"([)]\"", "false", true, 4, now);
            problem.AddTestCase("\"{[]}\"", "true", true, 5, now);
            problem.AddTestCase("\"((\"", "false", true, 6, now);

            AttachTags(problem, tags, "String");
            problem.Publish();
            db.Problems.Add(problem);
        }

        private static void SeedLongestSubstring(AppDbContext db, IDictionary<string, Tag> tags, DateTime now)
        {
            const string slug = "longest-substring-without-repeating-characters";
            if (ProblemExists(db, slug)) return;

            var problem = Problem.Create(
                "Longest Substring Without Repeating Characters",
                Slug.Create(slug),
                "Cho chuỗi `s`, tìm độ dài của **chuỗi con liên tiếp** dài nhất không có ký tự lặp lại.\n\n" +
                "**Ràng buộc:** `0 <= s.length <= 5 * 10^4`, `s` gồm chữ cái, chữ số, ký hiệu và khoảng trắng.",
                Difficulty.Medium,
                "{\"name\":\"lengthOfLongestSubstring\",\"params\":[{\"name\":\"s\",\"type\":\"string\"}],\"returns\":\"int\"}",
                Problem.DefaultTimeLimitMs,
                Problem.DefaultMemoryLimitMb,
                now);

            problem.AddTestCase("\"abcabcbb\"", "3", false, 1, now);
            problem.AddTestCase("\"bbbbb\"", "1", false, 2, now);
            problem.AddTestCase("\"pwwkew\"", "3", false, 3, now);
            problem.AddTestCase("\"\"", "0", true, 4, now);
            problem.AddTestCase("\" \"", "1", true, 5, now);
            problem.AddTestCase("\"dvdf\"", "3", true, 6, now);
            problem.AddTestCase("\"abba\"", "2", true, 7, now);

            AttachTags(problem, tags, "String", "Hash Table", "Two Pointers");
            problem.Publish();
            db.Problems.Add(problem);
        }

        private static bool ProblemExists(AppDbContext db, string slug)
        {
            return db.Problems.Any(p => p.SlugValue == slug);
        }

        private static void AttachTags(Problem problem, IDictionary<string, Tag> tags, params string[] names)
        {
            foreach (var name in names)
            {
                Tag tag;
                if (!tags.TryGetValue(name, out tag))
                    throw new InvalidOperationException("Seed tag '" + name + "' was not found.");
                problem.AddTag(tag);
            }
        }
    }
}
