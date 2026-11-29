namespace BRIK.Infrastructure.Persistence.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class InitialCreate : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "dbo.Comments",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        ProblemId = c.Int(nullable: false),
                        AuthorId = c.Int(nullable: false),
                        ParentId = c.Int(),
                        Body = c.String(nullable: false, maxLength: 2000),
                        IsDeleted = c.Boolean(nullable: false),
                        EditedAt = c.DateTime(precision: 7, storeType: "datetime2"),
                        CreatedAt = c.DateTime(nullable: false, precision: 7, storeType: "datetime2"),
                    })
                .PrimaryKey(t => t.Id)
                .Index(t => new { t.ProblemId, t.CreatedAt })
                .Index(t => t.AuthorId)
                .Index(t => t.ParentId);
            
            CreateTable(
                "dbo.Problems",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        Title = c.String(nullable: false, maxLength: 200),
                        Slug = c.String(nullable: false, maxLength: 100),
                        Description = c.String(nullable: false),
                        Difficulty = c.Int(nullable: false),
                        FunctionSignature = c.String(nullable: false, maxLength: 2000),
                        TimeLimitMs = c.Int(nullable: false),
                        MemoryLimitMb = c.Int(nullable: false),
                        Status = c.Int(nullable: false),
                        CreatedAt = c.DateTime(nullable: false, precision: 7, storeType: "datetime2"),
                    })
                .PrimaryKey(t => t.Id)
                .Index(t => t.Slug, unique: true);
            
            CreateTable(
                "dbo.Tags",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        Name = c.String(nullable: false, maxLength: 50),
                        CreatedAt = c.DateTime(nullable: false, precision: 7, storeType: "datetime2"),
                    })
                .PrimaryKey(t => t.Id)
                .Index(t => t.Name, unique: true);
            
            CreateTable(
                "dbo.TestCases",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        ProblemId = c.Int(nullable: false),
                        Input = c.String(nullable: false),
                        ExpectedOutput = c.String(nullable: false),
                        IsHidden = c.Boolean(nullable: false),
                        Order = c.Int(nullable: false),
                        CreatedAt = c.DateTime(nullable: false, precision: 7, storeType: "datetime2"),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.Problems", t => t.ProblemId, cascadeDelete: true)
                .Index(t => new { t.ProblemId, t.Order }, unique: true);
            
            CreateTable(
                "dbo.Submissions",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        UserId = c.Int(nullable: false),
                        ProblemId = c.Int(nullable: false),
                        Language = c.Int(nullable: false),
                        Kind = c.Int(nullable: false),
                        SourceCode = c.String(nullable: false),
                        Status = c.Int(nullable: false),
                        Verdict = c.Int(),
                        PassedTests = c.Int(nullable: false),
                        TotalTests = c.Int(nullable: false),
                        RuntimeMs = c.Int(),
                        FailedSampleOrder = c.Int(),
                        CompileOutput = c.String(maxLength: 4000),
                        JudgedAt = c.DateTime(precision: 7, storeType: "datetime2"),
                        RowVersion = c.Binary(nullable: false, fixedLength: true, timestamp: true, storeType: "rowversion"),
                        CreatedAt = c.DateTime(nullable: false, precision: 7, storeType: "datetime2"),
                    })
                .PrimaryKey(t => t.Id)
                .Index(t => new { t.Status, t.Id })
                .Index(t => new { t.UserId, t.CreatedAt })
                .Index(t => new { t.ProblemId, t.Verdict });
            
            CreateTable(
                "dbo.Users",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        UserName = c.String(nullable: false, maxLength: 50),
                        Email = c.String(nullable: false, maxLength: 256),
                        PasswordHash = c.String(nullable: false, maxLength: 512),
                        Role = c.Int(nullable: false),
                        IsLocked = c.Boolean(nullable: false),
                        LockedUntil = c.DateTime(precision: 7, storeType: "datetime2"),
                        FailedLoginCount = c.Int(nullable: false),
                        FailedLoginWindowStart = c.DateTime(precision: 7, storeType: "datetime2"),
                        CreatedAt = c.DateTime(nullable: false, precision: 7, storeType: "datetime2"),
                    })
                .PrimaryKey(t => t.Id)
                .Index(t => t.UserName, unique: true)
                .Index(t => t.Email, unique: true);
            
            CreateTable(
                "dbo.ProblemTags",
                c => new
                    {
                        ProblemId = c.Int(nullable: false),
                        TagId = c.Int(nullable: false),
                    })
                .PrimaryKey(t => new { t.ProblemId, t.TagId })
                .ForeignKey("dbo.Problems", t => t.ProblemId, cascadeDelete: true)
                .ForeignKey("dbo.Tags", t => t.TagId, cascadeDelete: true)
                .Index(t => t.ProblemId)
                .Index(t => t.TagId);

            // Hand-written: references between aggregates have no navigation properties, so the
            // model (and the .resx snapshot) does not know these FKs. No cascade, to avoid
            // multiple cascade paths and accidental loss of submissions/comments.
            // Future migrations that touch these columns must drop/re-add the FKs by hand.
            AddForeignKey("dbo.Submissions", "UserId", "dbo.Users", "Id", cascadeDelete: false);
            AddForeignKey("dbo.Submissions", "ProblemId", "dbo.Problems", "Id", cascadeDelete: false);
            AddForeignKey("dbo.Comments", "ProblemId", "dbo.Problems", "Id", cascadeDelete: false);
            AddForeignKey("dbo.Comments", "AuthorId", "dbo.Users", "Id", cascadeDelete: false);
            AddForeignKey("dbo.Comments", "ParentId", "dbo.Comments", "Id", cascadeDelete: false);
        }
        
        public override void Down()
        {
            // Hand-written FKs (see Up).
            DropForeignKey("dbo.Comments", "ParentId", "dbo.Comments");
            DropForeignKey("dbo.Comments", "AuthorId", "dbo.Users");
            DropForeignKey("dbo.Comments", "ProblemId", "dbo.Problems");
            DropForeignKey("dbo.Submissions", "ProblemId", "dbo.Problems");
            DropForeignKey("dbo.Submissions", "UserId", "dbo.Users");

            DropForeignKey("dbo.TestCases", "ProblemId", "dbo.Problems");
            DropForeignKey("dbo.ProblemTags", "TagId", "dbo.Tags");
            DropForeignKey("dbo.ProblemTags", "ProblemId", "dbo.Problems");
            DropIndex("dbo.ProblemTags", new[] { "TagId" });
            DropIndex("dbo.ProblemTags", new[] { "ProblemId" });
            DropIndex("dbo.Users", new[] { "Email" });
            DropIndex("dbo.Users", new[] { "UserName" });
            DropIndex("dbo.Submissions", new[] { "ProblemId", "Verdict" });
            DropIndex("dbo.Submissions", new[] { "UserId", "CreatedAt" });
            DropIndex("dbo.Submissions", new[] { "Status", "Id" });
            DropIndex("dbo.TestCases", new[] { "ProblemId", "Order" });
            DropIndex("dbo.Tags", new[] { "Name" });
            DropIndex("dbo.Problems", new[] { "Slug" });
            DropIndex("dbo.Comments", new[] { "ParentId" });
            DropIndex("dbo.Comments", new[] { "AuthorId" });
            DropIndex("dbo.Comments", new[] { "ProblemId", "CreatedAt" });
            DropTable("dbo.ProblemTags");
            DropTable("dbo.Users");
            DropTable("dbo.Submissions");
            DropTable("dbo.TestCases");
            DropTable("dbo.Tags");
            DropTable("dbo.Problems");
            DropTable("dbo.Comments");
        }
    }
}
