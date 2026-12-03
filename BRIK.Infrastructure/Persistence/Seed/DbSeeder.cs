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
            "Array", "Hash Table", "String", "Stack", "Dynamic Programming", "Math",
            "Sorting", "Binary Search", "Two Pointers", "Sliding Window", "Prefix Sum", "Divide and Conquer"
        };

        public static void Seed(AppDbContext db, DateTime now)
        {
            if (db == null) throw new ArgumentNullException("db");

            SeedTags(db, now);
            db.SaveChanges();   // tags must have ids before Problem.AddTag accepts them

            var tags = db.Tags.ToList().ToDictionary(t => t.Name, StringComparer.OrdinalIgnoreCase);

            foreach (var seed in BuildProblems())
            {
                if (ProblemExists(db, seed.Slug)) continue;

                var problem = Problem.Create(
                    seed.Title,
                    Slug.Create(seed.Slug),
                    seed.Description,
                    seed.Difficulty,
                    seed.Signature,
                    Problem.DefaultTimeLimitMs,
                    Problem.DefaultMemoryLimitMb,
                    now);

                int order = 1;
                foreach (var test in seed.Samples)
                {
                    problem.AddTestCase(test.Key, test.Value, false, order++, now);
                }

                foreach (var test in seed.Hidden)
                {
                    problem.AddTestCase(test.Key, test.Value, true, order++, now);
                }

                AttachTags(problem, tags, seed.Tags);
                if (seed.Publish)
                {
                    problem.Publish();
                }

                db.Problems.Add(problem);
            }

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

        private static bool ProblemExists(AppDbContext db, string slug)
        {
            return db.Problems.Any(p => p.SlugValue == slug);
        }

        private static void AttachTags(Problem problem, IDictionary<string, Tag> tags, IEnumerable<string> names)
        {
            foreach (var name in names)
            {
                Tag tag;
                if (!tags.TryGetValue(name, out tag))
                    throw new InvalidOperationException("Seed tag '" + name + "' was not found.");
                problem.AddTag(tag);
            }
        }

        private static IReadOnlyList<SeedProblem> BuildProblems()
        {
            return new List<SeedProblem>
            {
                new SeedProblem
                {
                    Title = "Two Sum",
                    Slug = "two-sum",
                    Difficulty = Difficulty.Easy,
                    Signature = Sig("twoSum", "int[]", "nums:int[]", "target:int"),
                    Description = "Cho mảng số nguyên `nums` và số nguyên `target`, trả về **chỉ số** của hai phần tử có tổng bằng `target`.\n\n"
                        + "Mỗi input có đúng một đáp án, không dùng một phần tử hai lần. Trả về hai chỉ số theo thứ tự tăng dần.\n\n"
                        + "**Ràng buộc:** `2 <= nums.length <= 10^4`, `-10^9 <= nums[i], target <= 10^9`."
                }.WithTags("Array", "Hash Table")
                    .Sample("[2,7,11,15]\n9", "[0,1]")
                    .Sample("[3,2,4]\n6", "[1,2]")
                    .HiddenTest("[3,3]\n6", "[0,1]")
                    .HiddenTest("[-1,-2,-3,-4,-5]\n-8", "[2,4]")
                    .HiddenTest("[0,4,3,0]\n0", "[0,3]"),

                new SeedProblem
                {
                    Title = "Valid Parentheses",
                    Slug = "valid-parentheses",
                    Difficulty = Difficulty.Easy,
                    Signature = Sig("isValid", "bool", "s:string"),
                    Description = "Cho chuỗi `s` chỉ gồm các ký tự `(`, `)`, `{`, `}`, `[`, `]`. Kiểm tra chuỗi có hợp lệ không:\n\n"
                        + "1. Mỗi dấu mở phải được đóng bởi dấu cùng loại.\n2. Các dấu mở phải được đóng đúng thứ tự.\n\n"
                        + "**Ràng buộc:** `1 <= s.length <= 10^4`."
                }.WithTags("String", "Stack")
                    .Sample("\"()\"", "true")
                    .Sample("\"()[]{}\"", "true")
                    .HiddenTest("\"(]\"", "false")
                    .HiddenTest("\"([)]\"", "false")
                    .HiddenTest("\"{[]}\"", "true")
                    .HiddenTest("\"(\"", "false"),

                new SeedProblem
                {
                    Title = "Climbing Stairs",
                    Slug = "climbing-stairs",
                    Difficulty = Difficulty.Easy,
                    Signature = Sig("climbStairs", "int", "n:int"),
                    Description = "Bạn leo cầu thang có `n` bậc, mỗi lần bước 1 hoặc 2 bậc. Có bao nhiêu cách khác nhau để lên tới đỉnh?\n\n"
                        + "**Ràng buộc:** `1 <= n <= 45`."
                }.WithTags("Dynamic Programming", "Math")
                    .Sample("2", "2")
                    .Sample("3", "3")
                    .HiddenTest("1", "1")
                    .HiddenTest("5", "8")
                    .HiddenTest("10", "89")
                    .HiddenTest("45", "1836311903"),

                new SeedProblem
                {
                    Title = "Best Time to Buy and Sell Stock",
                    Slug = "best-time-to-buy-and-sell-stock",
                    Difficulty = Difficulty.Easy,
                    Signature = Sig("maxProfit", "int", "prices:int[]"),
                    Description = "`prices[i]` là giá cổ phiếu ngày `i`. Chọn một ngày mua và một ngày bán **sau đó** để lãi lớn nhất. "
                        + "Trả về lãi lớn nhất, hoặc `0` nếu không thể có lãi.\n\n**Ràng buộc:** `1 <= prices.length <= 10^5`, `0 <= prices[i] <= 10^4`."
                }.WithTags("Array", "Dynamic Programming")
                    .Sample("[7,1,5,3,6,4]", "5")
                    .Sample("[7,6,4,3,1]", "0")
                    .HiddenTest("[1,2]", "1")
                    .HiddenTest("[2,4,1]", "2")
                    .HiddenTest("[3,2,6,5,0,3]", "4"),

                new SeedProblem
                {
                    Title = "Contains Duplicate",
                    Slug = "contains-duplicate",
                    Difficulty = Difficulty.Easy,
                    Signature = Sig("containsDuplicate", "bool", "nums:int[]"),
                    Description = "Trả về `true` nếu có giá trị xuất hiện ít nhất hai lần trong `nums`, ngược lại trả về `false`.\n\n"
                        + "**Ràng buộc:** `1 <= nums.length <= 10^5`."
                }.WithTags("Array", "Hash Table", "Sorting")
                    .Sample("[1,2,3,1]", "true")
                    .Sample("[1,2,3,4]", "false")
                    .HiddenTest("[1,1,1,3,3,4,3,2,4,2]", "true")
                    .HiddenTest("[5]", "false"),

                new SeedProblem
                {
                    Title = "Binary Search",
                    Slug = "binary-search",
                    Difficulty = Difficulty.Easy,
                    Signature = Sig("search", "int", "nums:int[]", "target:int"),
                    Description = "Cho mảng `nums` tăng dần (các phần tử khác nhau) và `target`. Trả về chỉ số của `target`, hoặc `-1` nếu không có. "
                        + "Yêu cầu độ phức tạp `O(log n)`.\n\n**Ràng buộc:** `1 <= nums.length <= 10^4`."
                }.WithTags("Array", "Binary Search")
                    .Sample("[-1,0,3,5,9,12]\n9", "4")
                    .Sample("[-1,0,3,5,9,12]\n2", "-1")
                    .HiddenTest("[5]\n5", "0")
                    .HiddenTest("[1,3,5,7]\n7", "3")
                    .HiddenTest("[1,3,5,7]\n0", "-1"),

                new SeedProblem
                {
                    Title = "Coin Change",
                    Slug = "coin-change",
                    Difficulty = Difficulty.Medium,
                    Signature = Sig("coinChange", "int", "coins:int[]", "amount:int"),
                    Description = "Cho các mệnh giá `coins` (mỗi loại có vô hạn đồng) và số tiền `amount`. Trả về số đồng xu ít nhất để đổi đúng `amount`, "
                        + "hoặc `-1` nếu không thể.\n\n**Ràng buộc:** `1 <= coins.length <= 12`, `0 <= amount <= 10^4`."
                }.WithTags("Array", "Dynamic Programming")
                    .Sample("[1,2,5]\n11", "3")
                    .Sample("[2]\n3", "-1")
                    .HiddenTest("[1]\n0", "0")
                    .HiddenTest("[2,5,10,1]\n27", "4")
                    .HiddenTest("[186,419,83,408]\n6249", "20"),

                new SeedProblem
                {
                    Title = "Longest Substring Without Repeating Characters",
                    Slug = "longest-substring-without-repeating-characters",
                    Difficulty = Difficulty.Medium,
                    Signature = Sig("lengthOfLongestSubstring", "int", "s:string"),
                    Description = "Cho chuỗi `s`, tìm độ dài chuỗi con liên tiếp dài nhất không có ký tự lặp lại.\n\n"
                        + "**Ràng buộc:** `0 <= s.length <= 5 * 10^4`."
                }.WithTags("Hash Table", "String", "Sliding Window")
                    .Sample("\"abcabcbb\"", "3")
                    .Sample("\"bbbbb\"", "1")
                    .HiddenTest("\"pwwkew\"", "3")
                    .HiddenTest("\"\"", "0")
                    .HiddenTest("\"dvdf\"", "3")
                    .HiddenTest("\" \"", "1"),

                new SeedProblem
                {
                    Title = "Maximum Subarray",
                    Slug = "maximum-subarray",
                    Difficulty = Difficulty.Medium,
                    Signature = Sig("maxSubArray", "int", "nums:int[]"),
                    Description = "Tìm mảng con liên tiếp (ít nhất một phần tử) có tổng lớn nhất và trả về tổng đó.\n\n"
                        + "**Ràng buộc:** `1 <= nums.length <= 10^5`, `-10^4 <= nums[i] <= 10^4`."
                }.WithTags("Array", "Dynamic Programming", "Divide and Conquer")
                    .Sample("[-2,1,-3,4,-1,2,1,-5,4]", "6")
                    .Sample("[1]", "1")
                    .HiddenTest("[5,4,-1,7,8]", "23")
                    .HiddenTest("[-3,-1,-2]", "-1"),

                new SeedProblem
                {
                    Title = "Product of Array Except Self",
                    Slug = "product-of-array-except-self",
                    Difficulty = Difficulty.Medium,
                    Signature = Sig("productExceptSelf", "int[]", "nums:int[]"),
                    Description = "Trả về mảng `answer` với `answer[i]` là tích mọi phần tử của `nums` trừ `nums[i]`. Không dùng phép chia, độ phức tạp `O(n)`.\n\n"
                        + "**Ràng buộc:** `2 <= nums.length <= 10^5`."
                }.WithTags("Array", "Prefix Sum")
                    .Sample("[1,2,3,4]", "[24,12,8,6]")
                    .Sample("[-1,1,0,-3,3]", "[0,0,9,0,0]")
                    .HiddenTest("[2,3]", "[3,2]")
                    .HiddenTest("[0,0]", "[0,0]")
                    .HiddenTest("[1,1,1]", "[1,1,1]"),

                new SeedProblem
                {
                    Title = "Median of Two Sorted Arrays",
                    Slug = "median-of-two-sorted-arrays",
                    Difficulty = Difficulty.Hard,
                    Signature = Sig("findMedianSortedArrays", "double", "nums1:int[]", "nums2:int[]"),
                    Description = "Cho hai mảng đã sắp xếp `nums1`, `nums2`. Trả về trung vị của hai mảng gộp lại, in với 5 chữ số thập phân. "
                        + "Yêu cầu `O(log(m + n))`.\n\n**Ràng buộc:** `0 <= m, n <= 1000`, `1 <= m + n`."
                }.WithTags("Array", "Binary Search", "Divide and Conquer")
                    .Sample("[1,3]\n[2]", "2.00000")
                    .Sample("[1,2]\n[3,4]", "2.50000")
                    .HiddenTest("[0,0]\n[0,0]", "0.00000")
                    .HiddenTest("[]\n[1]", "1.00000")
                    .HiddenTest("[2]\n[]", "2.00000"),

                new SeedProblem
                {
                    Title = "Trapping Rain Water",
                    Slug = "trapping-rain-water",
                    Difficulty = Difficulty.Hard,
                    Signature = Sig("trap", "int", "height:int[]"),
                    Description = "Cho `n` cột với chiều cao `height[i]` (độ rộng 1). Tính lượng nước đọng lại sau khi mưa.\n\n"
                        + "**Ràng buộc:** `1 <= n <= 2 * 10^4`, `0 <= height[i] <= 10^5`."
                }.WithTags("Array", "Two Pointers", "Stack", "Dynamic Programming")
                    .Sample("[0,1,0,2,1,0,1,3,2,1,2,1]", "6")
                    .Sample("[4,2,0,3,2,5]", "9")
                    .HiddenTest("[1]", "0")
                    .HiddenTest("[2,0,2]", "2")
                    .HiddenTest("[5,4,1,2]", "1"),

                new SeedProblem
                {
                    Title = "Edit Distance",
                    Slug = "edit-distance",
                    Difficulty = Difficulty.Hard,
                    Signature = Sig("minDistance", "int", "word1:string", "word2:string"),
                    Description = "Trả về số thao tác ít nhất (chèn, xóa, thay một ký tự) để biến `word1` thành `word2`.\n\n"
                        + "**Ràng buộc:** `0 <= word1.length, word2.length <= 500`."
                }.WithTags("String", "Dynamic Programming")
                    .Sample("\"horse\"\n\"ros\"", "3")
                    .Sample("\"intention\"\n\"execution\"", "5")
                    .HiddenTest("\"\"\n\"a\"", "1")
                    .HiddenTest("\"abc\"\n\"abc\"", "0")
                    .HiddenTest("\"kitten\"\n\"sitting\"", "3"),

                new SeedProblem
                {
                    Title = "Longest Valid Parentheses",
                    Slug = "longest-valid-parentheses",
                    Difficulty = Difficulty.Hard,
                    Signature = Sig("longestValidParentheses", "int", "s:string"),
                    Description = "Cho chuỗi chỉ gồm `(` và `)`, trả về độ dài chuỗi con liên tiếp dài nhất là dãy ngoặc hợp lệ.\n\n"
                        + "**Ràng buộc:** `0 <= s.length <= 3 * 10^4`.",
                    Publish = false
                }.WithTags("String", "Stack", "Dynamic Programming")
                    .Sample("\"(()\"", "2")
                    .Sample("\")()())\"", "4"),

                new SeedProblem
                {
                    Title = "Palindrome Number",
                    Slug = "palindrome-number",
                    Difficulty = Difficulty.Easy,
                    Signature = Sig("isPalindrome", "bool", "x:int"),
                    Description = "Cho số nguyên `x`, trả về `true` nếu `x` là số đối xứng (đọc xuôi và ngược giống nhau), ngược lại trả về `false`.\n\n"
                        + "**Ràng buộc:** `-2^31 <= x <= 2^31 - 1`."
                }.WithTags("Math")
                    .Sample("121", "true")
                    .Sample("-121", "false")
                    .HiddenTest("10", "false")
                    .HiddenTest("0", "true")
                    .HiddenTest("12321", "true")
                    .HiddenTest("12345", "false"),

                new SeedProblem
                {
                    Title = "Valid Anagram",
                    Slug = "valid-anagram",
                    Difficulty = Difficulty.Easy,
                    Signature = Sig("isAnagram", "bool", "s:string", "t:string"),
                    Description = "Cho hai chuỗi `s` và `t`, trả về `true` nếu `t` là hoán vị chữ cái (anagram) của `s`, ngược lại trả về `false`.\n\n"
                        + "**Ràng buộc:** `0 <= s.length, t.length <= 5 * 10^4`."
                }.WithTags("String", "Hash Table", "Sorting")
                    .Sample("\"anagram\"\n\"nagaram\"", "true")
                    .Sample("\"rat\"\n\"car\"", "false")
                    .HiddenTest("\"a\"\n\"ab\"", "false")
                    .HiddenTest("\"listen\"\n\"silent\"", "true")
                    .HiddenTest("\"\"\n\"\"", "true"),

                new SeedProblem
                {
                    Title = "Move Zeroes",
                    Slug = "move-zeroes",
                    Difficulty = Difficulty.Easy,
                    Signature = Sig("moveZeroes", "int[]", "nums:int[]"),
                    Description = "Cho mảng số nguyên `nums`, di chuyển tất cả số `0` về cuối mảng mà vẫn giữ nguyên thứ tự tương đối của các phần tử khác `0`, rồi trả về mảng kết quả.\n\n"
                        + "**Ràng buộc:** `1 <= nums.length <= 10^4`."
                }.WithTags("Array", "Two Pointers")
                    .Sample("[0,1,0,3,12]", "[1,3,12,0,0]")
                    .Sample("[0]", "[0]")
                    .HiddenTest("[1,2,3]", "[1,2,3]")
                    .HiddenTest("[0,0,1]", "[1,0,0]")
                    .HiddenTest("[4,0,5,0,0,6]", "[4,5,6,0,0,0]"),

                new SeedProblem
                {
                    Title = "Majority Element",
                    Slug = "majority-element",
                    Difficulty = Difficulty.Easy,
                    Signature = Sig("majorityElement", "int", "nums:int[]"),
                    Description = "Cho mảng `nums` có `n` phần tử, tìm phần tử đa số (xuất hiện nhiều hơn `n / 2` lần). Giả sử phần tử đa số luôn tồn tại.\n\n"
                        + "**Ràng buộc:** `1 <= nums.length <= 5 * 10^4`."
                }.WithTags("Array", "Hash Table", "Divide and Conquer")
                    .Sample("[3,2,3]", "3")
                    .Sample("[2,2,1,1,1,2,2]", "2")
                    .HiddenTest("[1]", "1")
                    .HiddenTest("[6,5,5]", "5")
                    .HiddenTest("[10,10,10,2,3]", "10"),

                new SeedProblem
                {
                    Title = "Single Number",
                    Slug = "single-number",
                    Difficulty = Difficulty.Easy,
                    Signature = Sig("singleNumber", "int", "nums:int[]"),
                    Description = "Cho mảng số nguyên không rỗng `nums`, mọi phần tử đều xuất hiện đúng hai lần ngoại trừ một phần tử duy nhất xuất hiện một lần. Hãy tìm phần tử đó với độ phức tạp thời gian `O(n)` và bộ nhớ `O(1)`.\n\n"
                        + "**Ràng buộc:** `1 <= nums.length <= 3 * 10^4`."
                }.WithTags("Array", "Math")
                    .Sample("[2,2,1]", "1")
                    .Sample("[4,1,2,1,2]", "4")
                    .HiddenTest("[1]", "1")
                    .HiddenTest("[-1,-1,-2]", "-2")
                    .HiddenTest("[7,3,5,3,5]", "7"),

                new SeedProblem
                {
                    Title = "Missing Number",
                    Slug = "missing-number",
                    Difficulty = Difficulty.Easy,
                    Signature = Sig("missingNumber", "int", "nums:int[]"),
                    Description = "Cho mảng `nums` chứa `n` số phân biệt nằm trong đoạn `[0, n]`. Trả về số duy nhất bị thiếu trong đoạn đó.\n\n"
                        + "**Ràng buộc:** `1 <= nums.length <= 10^4`."
                }.WithTags("Array", "Math", "Sorting")
                    .Sample("[3,0,1]", "2")
                    .Sample("[0,1]", "2")
                    .HiddenTest("[9,6,4,2,3,5,7,0,1]", "8")
                    .HiddenTest("[0]", "1")
                    .HiddenTest("[1]", "0"),

                new SeedProblem
                {
                    Title = "Fibonacci Number",
                    Slug = "fibonacci-number",
                    Difficulty = Difficulty.Easy,
                    Signature = Sig("fib", "int", "n:int"),
                    Description = "Cho số nguyên `n`, tính số Fibonacci thứ `n` với `F(0) = 0`, `F(1) = 1` và `F(n) = F(n - 1) + F(n - 2)`.\n\n"
                        + "**Ràng buộc:** `0 <= n <= 30`."
                }.WithTags("Math", "Dynamic Programming")
                    .Sample("2", "1")
                    .Sample("4", "3")
                    .HiddenTest("0", "0")
                    .HiddenTest("1", "1")
                    .HiddenTest("10", "55")
                    .HiddenTest("30", "832040"),

                new SeedProblem
                {
                    Title = "Container With Most Water",
                    Slug = "container-with-most-water",
                    Difficulty = Difficulty.Medium,
                    Signature = Sig("maxArea", "int", "height:int[]"),
                    Description = "Cho mảng `height` độ dài `n` biểu diễn `n` vách thẳng đứng. Chọn hai vách cùng với trục hoành tạo thành bể chứa nhiều nước nhất và trả về diện tích lớn nhất đó.\n\n"
                        + "**Ràng buộc:** `2 <= height.length <= 10^5`."
                }.WithTags("Array", "Two Pointers")
                    .Sample("[1,8,6,2,5,4,8,3,7]", "49")
                    .Sample("[1,1]", "1")
                    .HiddenTest("[4,3,2,1,4]", "16")
                    .HiddenTest("[1,2,1]", "2")
                    .HiddenTest("[2,3,4,5,18,17,6]", "17"),

                new SeedProblem
                {
                    Title = "Subarray Sum Equals K",
                    Slug = "subarray-sum-equals-k",
                    Difficulty = Difficulty.Medium,
                    Signature = Sig("subarraySum", "int", "nums:int[]", "k:int"),
                    Description = "Cho mảng số nguyên `nums` và số nguyên `k`, trả về tổng số mảng con liên tiếp có tổng bằng `k`.\n\n"
                        + "**Ràng buộc:** `1 <= nums.length <= 2 * 10^4`."
                }.WithTags("Array", "Hash Table", "Prefix Sum")
                    .Sample("[1,1,1]\n2", "2")
                    .Sample("[1,2,3]\n3", "2")
                    .HiddenTest("[1,-1,0]\n0", "3")
                    .HiddenTest("[3,4,7,2,-3,1,4,2]\n7", "4")
                    .HiddenTest("[0,0,0]\n0", "6"),

                new SeedProblem
                {
                    Title = "Daily Temperatures",
                    Slug = "daily-temperatures",
                    Difficulty = Difficulty.Medium,
                    Signature = Sig("dailyTemperatures", "int[]", "temperatures:int[]"),
                    Description = "Cho mảng nhiệt độ hàng ngày `temperatures`, trả về mảng `answer` trong đó `answer[i]` là số ngày phải chờ sau ngày `i` để có ngày ấm hơn; nếu không có ngày nào ấm hơn thì `answer[i] = 0`.\n\n"
                        + "**Ràng buộc:** `1 <= temperatures.length <= 10^5`."
                }.WithTags("Array", "Stack")
                    .Sample("[73,74,75,71,69,72,76,73]", "[1,1,4,2,1,1,0,0]")
                    .Sample("[30,40,50,60]", "[1,1,1,0]")
                    .HiddenTest("[30,60,90]", "[1,1,0]")
                    .HiddenTest("[90,80,70]", "[0,0,0]")
                    .HiddenTest("[55,38,53,81,61,93,97,32,43,78]", "[3,1,1,2,1,1,0,1,1,0]"),

                new SeedProblem
                {
                    Title = "House Robber",
                    Slug = "house-robber",
                    Difficulty = Difficulty.Medium,
                    Signature = Sig("rob", "int", "nums:int[]"),
                    Description = "Một dãy nhà có số tiền ở mỗi nhà là `nums[i]`. Không thể trộm hai nhà kề nhau trong cùng một đêm. Tính số tiền lớn nhất có thể lấy được.\n\n"
                        + "**Ràng buộc:** `1 <= nums.length <= 100`."
                }.WithTags("Array", "Dynamic Programming")
                    .Sample("[1,2,3,1]", "4")
                    .Sample("[2,7,9,3,1]", "12")
                    .HiddenTest("[0]", "0")
                    .HiddenTest("[2,1,1,2]", "4")
                    .HiddenTest("[5,3,4,11,2]", "16"),

                new SeedProblem
                {
                    Title = "Search in Rotated Sorted Array",
                    Slug = "search-in-rotated-sorted-array",
                    Difficulty = Difficulty.Medium,
                    Signature = Sig("searchRotated", "int", "nums:int[]", "target:int"),
                    Description = "Cho mảng `nums` vốn tăng dần (các phần tử phân biệt) đã bị xoay tại một vị trí trục chưa biết, và số nguyên `target`. Trả về chỉ số của `target` trong `O(log n)`, hoặc `-1` nếu không tìm thấy.\n\n"
                        + "**Ràng buộc:** `1 <= nums.length <= 5000`."
                }.WithTags("Array", "Binary Search")
                    .Sample("[4,5,6,7,0,1,2]\n0", "4")
                    .Sample("[4,5,6,7,0,1,2]\n3", "-1")
                    .HiddenTest("[1]\n0", "-1")
                    .HiddenTest("[1]\n1", "0")
                    .HiddenTest("[5,1,3]\n3", "2"),

                new SeedProblem
                {
                    Title = "Longest Increasing Subsequence",
                    Slug = "longest-increasing-subsequence",
                    Difficulty = Difficulty.Medium,
                    Signature = Sig("lengthOfLIS", "int", "nums:int[]"),
                    Description = "Cho mảng số nguyên `nums`, trả về độ dài của dãy con tăng nghiêm ngặt dài nhất.\n\n"
                        + "**Ràng buộc:** `1 <= nums.length <= 2500`."
                }.WithTags("Array", "Binary Search", "Dynamic Programming")
                    .Sample("[10,9,2,5,3,7,101,18]", "4")
                    .Sample("[0,1,0,3,2,3]", "4")
                    .HiddenTest("[7,7,7,7,7]", "1")
                    .HiddenTest("[1,3,6,7,9,4,10,5,6]", "6")
                    .HiddenTest("[4,10,4,3,8,9]", "3")
            };
        }

        private static string Sig(string name, string returns, params string[] parameters)
        {
            var items = parameters.Select(p =>
            {
                var parts = p.Split(':');
                return "{\"name\":\"" + parts[0] + "\",\"type\":\"" + parts[1] + "\"}";
            });

            return "{\"name\":\"" + name + "\",\"params\":[" + string.Join(",", items) + "],\"returns\":\"" + returns + "\"}";
        }

        private sealed class SeedProblem
        {
            public SeedProblem()
            {
                Tags = new List<string>();
                Samples = new List<KeyValuePair<string, string>>();
                Hidden = new List<KeyValuePair<string, string>>();
                Publish = true;
            }

            public string Title { get; set; }
            public string Slug { get; set; }
            public Difficulty Difficulty { get; set; }
            public string Signature { get; set; }
            public string Description { get; set; }
            public bool Publish { get; set; }
            public List<string> Tags { get; private set; }
            public List<KeyValuePair<string, string>> Samples { get; private set; }
            public List<KeyValuePair<string, string>> Hidden { get; private set; }

            public SeedProblem WithTags(params string[] tags)
            {
                Tags.AddRange(tags);
                return this;
            }

            public SeedProblem Sample(string input, string expected)
            {
                Samples.Add(new KeyValuePair<string, string>(input, expected));
                return this;
            }

            public SeedProblem HiddenTest(string input, string expected)
            {
                Hidden.Add(new KeyValuePair<string, string>(input, expected));
                return this;
            }
        }
    }
}
