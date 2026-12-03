using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Xml;
using BRIK.Domain.Entities;
using Xunit;

namespace BRIK.Tests.Infrastructure.Persistence
{
    [Trait("Category", "Database")]
    public class SchemaAndSeedContentTests : IDisposable
    {
        private static readonly string[] ValidTypes = { "int", "long", "double", "bool", "string", "int[]", "string[]" };
        private readonly TestDatabase _database = new TestDatabase();

        public void Dispose()
        {
            _database.Dispose();
        }

        private class FkRow
        {
            public string ChildTable { get; set; }
            public string ChildColumn { get; set; }
            public string ParentTable { get; set; }
            public string DeleteAction { get; set; }
        }

        private List<FkRow> LoadForeignKeys()
        {
            using (var db = _database.CreateContext())
            {
                return db.Database.SqlQuery<FkRow>(
                    "SELECT OBJECT_NAME(fk.parent_object_id) AS ChildTable, pc.name AS ChildColumn, " +
                    "OBJECT_NAME(fk.referenced_object_id) AS ParentTable, fk.delete_referential_action_desc AS DeleteAction " +
                    "FROM sys.foreign_keys fk " +
                    "JOIN sys.foreign_key_columns fkc ON fkc.constraint_object_id = fk.object_id " +
                    "JOIN sys.columns pc ON pc.object_id = fkc.parent_object_id AND pc.column_id = fkc.parent_column_id").ToList();
            }
        }

        [Theory]
        [InlineData("Submissions", "UserId", "Users", "NO_ACTION")]
        [InlineData("Submissions", "ProblemId", "Problems", "NO_ACTION")]
        [InlineData("Comments", "ProblemId", "Problems", "NO_ACTION")]
        [InlineData("Comments", "AuthorId", "Users", "NO_ACTION")]
        [InlineData("Comments", "ParentId", "Comments", "NO_ACTION")]
        [InlineData("TestCases", "ProblemId", "Problems", "CASCADE")]
        [InlineData("ProblemTags", "ProblemId", "Problems", "CASCADE")]
        [InlineData("ProblemTags", "TagId", "Tags", "CASCADE")]
        public void ForeignKey_Exists_WithExpectedDeleteAction(string child, string column, string parent, string action)
        {
            var matches = LoadForeignKeys()
                .Where(f => f.ChildTable == child && f.ChildColumn == column && f.ParentTable == parent)
                .ToList();

            Assert.Single(matches);
            Assert.Equal(action, matches[0].DeleteAction);
        }

        [Fact]
        public void Seed_AfterTagRenamedToDifferentCase_IsIdempotentWithoutDuplicateTags()
        {
            using (var db = _database.CreateContext())
            {
                var array = db.Tags.Single(t => t.Name == "Array");
                array.Rename("array");
                db.SaveChanges();
            }

            _database.RunSeeder();

            using (var db = _database.CreateContext())
            {
                var names = db.Tags.Select(t => t.Name).ToList();
                Assert.Equal(12, names.Count);
                Assert.Equal(12, names.Select(n => n.ToLowerInvariant()).Distinct().Count());
                Assert.Contains("array", names);
                Assert.Equal(27, db.Problems.Count());
            }
        }

        [Fact]
        public void SeededProblems_HaveValidFunctionSignatureAndTestFormat()
        {
            using (var db = _database.CreateContext())
            {
                var problems = db.Problems.Include(p => p.TestCaseSet).ToList();
                Assert.Equal(27, problems.Count);

                foreach (var problem in problems)
                {
                    var sig = ParseSignature(problem.FunctionSignature);
                    Assert.False(string.IsNullOrWhiteSpace(sig.Name), problem.Slug.Value + ": name");
                    Assert.NotEmpty(sig.Params);
                    foreach (var p in sig.Params)
                    {
                        Assert.False(string.IsNullOrWhiteSpace(p.Name));
                        Assert.Contains(p.Type, ValidTypes);
                    }
                    Assert.Contains(sig.Returns, ValidTypes);

                    foreach (var test in problem.TestCases)
                    {
                        var lines = test.Input.Split('\n');
                        Assert.True(lines.Length == sig.Params.Count,
                            problem.Slug.Value + " test " + test.Order + ": input lines " + lines.Length + " != params " + sig.Params.Count);
                        foreach (var line in lines) AssertValidJsonValue(line);
                        AssertValidJsonValue(test.ExpectedOutput);
                    }
                }
            }
        }

        [DataContract]
        private class Param
        {
            [DataMember(Name = "name")] public string Name { get; set; }
            [DataMember(Name = "type")] public string Type { get; set; }
        }

        [DataContract]
        private class Signature
        {
            [DataMember(Name = "name")] public string Name { get; set; }
            [DataMember(Name = "params")] public List<Param> Params { get; set; }
            [DataMember(Name = "returns")] public string Returns { get; set; }
        }

        private static Signature ParseSignature(string json)
        {
            using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(json)))
            {
                return (Signature)new DataContractJsonSerializer(typeof(Signature)).ReadObject(stream);
            }
        }

        private static void AssertValidJsonValue(string text)
        {
            var bytes = Encoding.UTF8.GetBytes(text);
            using (var reader = JsonReaderWriterFactory.CreateJsonReader(bytes, XmlDictionaryReaderQuotas.Max))
            {
                while (reader.Read()) { }
            }
        }
    }
}
