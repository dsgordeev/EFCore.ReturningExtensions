using EFCore.ReturningExtensions.Extensions;
using EFCore.ReturningExtensions.Tests.Data;
using Microsoft.EntityFrameworkCore;

namespace EFCore.ReturningExtensions.Tests
{
    public sealed partial class MergeWithReturningTests
    {
        [TestClass]
        public sealed class Postgres : MergeWithReturningTests<PgUsersDbContext>
        {
            [TestMethod]
            public void Merged_When2QueryableAndMixed_ReturnMergeWithOutputClause()
            {
                // Arrange
                using var ctx = GetDbContext();

                // Act
                var query = ctx.Users.Merged(
                    ctx.Users.Where(x => x.Name.Length < 10000).Select(x => new { x.Id, Args = x.Name })
                        .OrderBy(x => x.Id).Take(2),
                    u => u.Id,
                    v => v.Id,
                    z => z.SetProperty(q => q.Name, (u, v) => (u.Args + v.Name).Substring(0, 10)).On((u, v) => u.Id == v.Id),
                    z => z.SetProperty(q => q.Name, u => (u.Args + "_")).On(v => v.Id == 1000L),
                    z => z.SetProperty(q => q.Name, v => (v.Name + "+").Substring(0, 10)).On(u => u.Id <= 10000L),
                    (u, v) => new { u.Id, FArgs = v.Name, TArgs = u.Name, u.Name });

                // Assert
                Assert.AreEqual("""
                                -- @__p_0='2'
                                WITH OLD AS (
                                    SELECT "Id", "Name"
                                    FROM "User"
                                ),
                                u AS (
                                    MERGE INTO "User" AS u
                                    USING ( 
                                        SELECT u0."Id", u0."Name" AS "Args"
                                        FROM "User" AS u0
                                        WHERE length(u0."Name")::int < 10000
                                        ORDER BY u0."Id"
                                        LIMIT @__p_0) AS src_u 
                                    ON u."Id" = src_u."Id"
                                
                                    WHEN MATCHED AND src_u."Id" = u."Id" THEN 
                                    UPDATE SET 
                                    "Name" = substring(src_u."Args" || u."Name", 1, 10)
                                
                                    WHEN NOT MATCHED BY TARGET AND src_u."Id" = 1000 THEN 
                                    INSERT ("Name") VALUES ("Args" || '_') 
                                
                                    WHEN NOT MATCHED BY SOURCE AND u."Id" <= 10000 THEN 
                                    UPDATE SET 
                                    "Name" = substring(u."Name" || '+', 1, 10)
                                
                                    RETURNING u."Id", u."Name"
                                )
                                SELECT u."Id", OLD."Name" AS "FArgs", u."Name" AS "TArgs", u."Name"
                                FROM u
                                LEFT JOIN OLD ON OLD."Id" = u."Id"
                                """, query.ToQueryString());
            }

            [TestMethod]
            public void Merged_When2QueryableAndInserted_ReturnMergeWithOutputClause()
            {
                // Arrange
                using var ctx = GetDbContext();

                // Act
                var query = ctx.Users.Merged(
                    ctx.Users.Where(x => x.Name.Length < 10000).Select(x => new { x.Id, Args = x.Name })
                        .OrderBy(x => x.Id).Take(2),
                    u => u.Id,
                    v => v.Id,
                    z => z.SetProperty(q => q.Name, (u, v) => (u.Args + v.Name).Substring(0, 10)).On((u, v) => u.Id == v.Id),
                    z => z.SetProperty(q => q.Name, u => (u.Args + "_")).On(v => v.Id == 1000L),
                    z => z.SetProperty(q => q.Name, v => (v.Name + "+").Substring(0, 10)).On(u => u.Id == 1000L),
                    (u, v) => u);

                // Assert
                Assert.AreEqual("""
                                -- @__p_0='2'
                                MERGE INTO "User" AS u
                                USING ( 
                                    SELECT u0."Id", u0."Name" AS "Args"
                                    FROM "User" AS u0
                                    WHERE length(u0."Name")::int < 10000
                                    ORDER BY u0."Id"
                                    LIMIT @__p_0) AS src_u 
                                ON u."Id" = src_u."Id"

                                WHEN MATCHED AND src_u."Id" = u."Id" THEN 
                                UPDATE SET 
                                "Name" = substring(src_u."Args" || u."Name", 1, 10)

                                WHEN NOT MATCHED BY TARGET AND src_u."Id" = 1000 THEN 
                                INSERT ("Name") VALUES ("Args" || '_') 

                                WHEN NOT MATCHED BY SOURCE AND u."Id" = 1000 THEN 
                                UPDATE SET 
                                "Name" = substring(u."Name" || '+', 1, 10)

                                RETURNING u."Id", u."Name"
                                """, query.ToQueryString());
            }

            [TestMethod]
            public void Merged_When2QueryableAndDeleted_ReturnMergeWithOutputClause()
            {
                // Arrange
                using var ctx = GetDbContext();

                // Act
                var query = ctx.Users.Merged(
                    ctx.Users.Where(x => x.Name.Length < 10000).Select(x => new { x.Id, Args = x.Name })
                        .OrderBy(x => x.Id).Take(2),
                    u => u.Id,
                    v => v.Id,
                    z => z.SetProperty(q => q.Name, (u, v) => (u.Args + v.Name).Substring(0, 10)).On((u, v) => u.Id == v.Id),
                    z => z.SetProperty(q => q.Name, u => (u.Args + "_")).On(v => v.Id == 1000L),
                    z => z.SetProperty(q => q.Name, v => (v.Name + "+").Substring(0, 10)).On(u => u.Id <= 10000L),
                    (u, v) => v);

                // Assert
                Assert.AreEqual("""
                                -- @__p_0='2'
                                WITH OLD AS (
                                    SELECT "Id", "Name"
                                    FROM "User"
                                ),
                                u AS (
                                    MERGE INTO "User" AS u
                                    USING ( 
                                        SELECT u0."Id", u0."Name" AS "Args"
                                        FROM "User" AS u0
                                        WHERE length(u0."Name")::int < 10000
                                        ORDER BY u0."Id"
                                        LIMIT @__p_0) AS src_u 
                                    ON u."Id" = src_u."Id"
                                
                                    WHEN MATCHED AND src_u."Id" = u."Id" THEN 
                                    UPDATE SET 
                                    "Name" = substring(src_u."Args" || u."Name", 1, 10)
                                
                                    WHEN NOT MATCHED BY TARGET AND src_u."Id" = 1000 THEN 
                                    INSERT ("Name") VALUES ("Args" || '_') 
                                
                                    WHEN NOT MATCHED BY SOURCE AND u."Id" <= 10000 THEN 
                                    UPDATE SET 
                                    "Name" = substring(u."Name" || '+', 1, 10)
                                
                                    RETURNING u."Id", u."Name"
                                )
                                SELECT OLD."Id", OLD."Name"
                                FROM u
                                LEFT JOIN OLD ON OLD."Id" = u."Id"
                                """, query.ToQueryString());
            }

            [TestMethod]
            public void Merged_When2EnumerableAndMixed_ReturnMergeWithOutputClause()
            {
                // Arrange
                using var ctx = GetDbContext();

                // Act
                var query = ctx.Users.Merged(
                    new[] { new { Id = 1001L, Args = "V1" }, new { Id = 1002L, Args = "V2" } }.AsQueryable(),
                    u => u.Id,
                    v => v.Id,
                    z => z.SetProperty(q => q.Name, (u, v) => (u.Args + v.Name).Substring(0, 10)).On((u, v) => u.Id == v.Id),
                    z => z.SetProperty(q => q.Name, u => (u.Args + "_")).On(v => v.Id <= 1000L),
                    z => z.SetProperty(q => q.Name, v => (v.Name + "+").Substring(0, 10)).On(u => u.Id <= 10000L),
                    (u, v) => new { u.Id, FArgs = v.Name + u.Name, TArgs = u.Name, u.Name });

                // Assert
                Assert.AreEqual("""
                                WITH OLD AS (
                                    SELECT "Id", "Name"
                                    FROM "User"
                                ),
                                u AS (
                                    MERGE INTO "User" AS u
                                    USING ( 
                                        VALUES (1001, 'V1'), (1002, 'V2')) AS src_u ("Id", "Args")
                                    ON u."Id" = src_u."Id"
                                
                                    WHEN MATCHED AND src_u."Id" = u."Id" THEN 
                                    UPDATE SET 
                                    "Name" = substring(src_u."Args" || u."Name", 1, 10)
                                
                                    WHEN NOT MATCHED BY TARGET AND src_u."Id" <= 1000 THEN 
                                    INSERT ("Name") VALUES ("Args" || '_') 
                                
                                    WHEN NOT MATCHED BY SOURCE AND u."Id" <= 10000 THEN 
                                    UPDATE SET 
                                    "Name" = substring(u."Name" || '+', 1, 10)
                                
                                    RETURNING u."Id", u."Name"
                                )
                                SELECT u."Id", OLD."Name" || u."Name" AS "FArgs", u."Name" AS "TArgs", u."Name"
                                FROM u
                                LEFT JOIN OLD ON OLD."Id" = u."Id"
                                """, query.ToQueryString());
            }

            [TestMethod]
            public void Merged_When2EnumerableAndInserted_ReturnMergeWithOutputClause()
            {
                // Arrange
                using var ctx = GetDbContext();

                // Act
                var query = ctx.Users.Merged(
                    new[] { new { Id = 1001L, Args = "V1" }, new { Id = 1002L, Args = "V2" } }.AsQueryable(),
                    u => u.Id,
                    v => v.Id,
                    z => z.SetProperty(q => q.Name, (u, v) => (u.Args + v.Name).Substring(0, 10)).On((u, v) => u.Id == v.Id),
                    z => z.SetProperty(q => q.Name, u => (u.Args + "_")).On(v => v.Id == 1000L),
                    z => z.SetProperty(q => q.Name, v => (v.Name + "+").Substring(0, 10)).On(u => u.Id <= 10000L),
                    (u, v) => u);

                // Assert
                Assert.AreEqual("""
                                MERGE INTO "User" AS u
                                USING ( 
                                    VALUES (1001, 'V1'), (1002, 'V2')) AS src_u ("Id", "Args")
                                ON u."Id" = src_u."Id"

                                WHEN MATCHED AND src_u."Id" = u."Id" THEN 
                                UPDATE SET 
                                "Name" = substring(src_u."Args" || u."Name", 1, 10)

                                WHEN NOT MATCHED BY TARGET AND src_u."Id" = 1000 THEN 
                                INSERT ("Name") VALUES ("Args" || '_') 

                                WHEN NOT MATCHED BY SOURCE AND u."Id" <= 10000 THEN 
                                UPDATE SET 
                                "Name" = substring(u."Name" || '+', 1, 10)

                                RETURNING u."Id", u."Name"
                                """, query.ToQueryString());
            }

            [TestMethod]
            public void Merged_When2EnumerableAndDeleted_ReturnMergeWithOutputClause()
            {
                // Arrange
                using var ctx = GetDbContext();

                // Act
                var query = ctx.Users.Merged(
                    new[] { new { Id = 1001L, Args = "V1" }, new { Id = 1002L, Args = "V2" } }.AsQueryable(),
                    u => u.Id,
                    v => v.Id,
                    z => z.SetProperty(q => q.Name, (u, v) => (u.Args + v.Name).Substring(0, 10)).On((u, v) => u.Id == v.Id),
                    z => z.SetProperty(q => q.Name, u => (u.Args + "_")).On(v => v.Id < 100L),
                    z => z.SetProperty(q => q.Name, v => (v.Name + "+").Substring(0, 10)).On(u => u.Id <= 10000L),
                    (u, v) => v);

                // Assert
                Assert.AreEqual("""
                                WITH OLD AS (
                                    SELECT "Id", "Name"
                                    FROM "User"
                                ),
                                u AS (
                                    MERGE INTO "User" AS u
                                    USING ( 
                                        VALUES (1001, 'V1'), (1002, 'V2')) AS src_u ("Id", "Args")
                                    ON u."Id" = src_u."Id"
                                
                                    WHEN MATCHED AND src_u."Id" = u."Id" THEN 
                                    UPDATE SET 
                                    "Name" = substring(src_u."Args" || u."Name", 1, 10)
                                
                                    WHEN NOT MATCHED BY TARGET AND src_u."Id" < 100 THEN 
                                    INSERT ("Name") VALUES ("Args" || '_') 
                                
                                    WHEN NOT MATCHED BY SOURCE AND u."Id" <= 10000 THEN 
                                    UPDATE SET 
                                    "Name" = substring(u."Name" || '+', 1, 10)
                                
                                    RETURNING u."Id", u."Name"
                                )
                                SELECT OLD."Id", OLD."Name"
                                FROM u
                                LEFT JOIN OLD ON OLD."Id" = u."Id"
                                """, query.ToQueryString());
            }

            [TestMethod]
            public void Merged_WhenQueryableAndMixed_ReturnMergeWithOutputClause()
            {
                // Arrange
                using var ctx = GetDbContext();

                // Act
                var query = ctx.Users.Merged(
                    ctx.Users.Where(x => x.Name.Length < 10000).Select(x => new { x.Id, Args = x.Name })
                        .OrderBy(x => x.Id).Take(2),
                    u => u.Id,
                    v => v.Id,
                    z => z.SetProperty(q => q.Name, (u, v) => (u.Args + v.Name).Substring(0, 10)).On((u, v) => u.Id == v.Id),
                    z => z.SetProperty(q => q.Name, u => (u.Args + "_")).On(v => v.Id == 1000L),
                    z => z.SetProperty(q => q.Name, v => (v.Name + "+").Substring(0, 10)).On(u => u.Id <= 10000L),
                    u => new { u.Id, Args = u.Name, u.Name });

                // Assert
                Assert.AreEqual("""
                                -- @__p_0='2'
                                MERGE INTO "User" AS u
                                USING ( 
                                    SELECT u0."Id", u0."Name" AS "Args"
                                    FROM "User" AS u0
                                    WHERE length(u0."Name")::int < 10000
                                    ORDER BY u0."Id"
                                    LIMIT @__p_0) AS src_u 
                                ON u."Id" = src_u."Id"

                                WHEN MATCHED AND src_u."Id" = u."Id" THEN 
                                UPDATE SET 
                                "Name" = substring(src_u."Args" || u."Name", 1, 10)

                                WHEN NOT MATCHED BY TARGET AND src_u."Id" = 1000 THEN 
                                INSERT ("Name") VALUES ("Args" || '_') 

                                WHEN NOT MATCHED BY SOURCE AND u."Id" <= 10000 THEN 
                                UPDATE SET 
                                "Name" = substring(u."Name" || '+', 1, 10)

                                RETURNING u."Id", u."Name" AS "Args", u."Name"
                                """, query.ToQueryString());
            }

            [TestMethod]
            public void Merged_WhenQueryableAndInserted_ReturnMergeWithOutputClause()
            {
                // Arrange
                using var ctx = GetDbContext();

                // Act
                var query = ctx.Users.Merged(
                    ctx.Users.Where(x => x.Name.Length < 10000).Select(x => new { x.Id, Args = x.Name })
                        .OrderBy(x => x.Id).Take(2),
                    u => u.Id,
                    v => v.Id,
                    z => z.SetProperty(q => q.Name, (u, v) => (u.Args + v.Name).Substring(0, 10)).On((u, v) => u.Id == v.Id),
                    z => z.SetProperty(q => q.Name, u => (u.Args + "_")).On(v => v.Id == 1000L),
                    z => z.SetProperty(q => q.Name, v => (v.Name + "+").Substring(0, 10)).On(u => u.Id == 1000L),
                    u => u);

                // Assert
                Assert.AreEqual("""
                                -- @__p_0='2'
                                MERGE INTO "User" AS u
                                USING ( 
                                    SELECT u0."Id", u0."Name" AS "Args"
                                    FROM "User" AS u0
                                    WHERE length(u0."Name")::int < 10000
                                    ORDER BY u0."Id"
                                    LIMIT @__p_0) AS src_u 
                                ON u."Id" = src_u."Id"

                                WHEN MATCHED AND src_u."Id" = u."Id" THEN 
                                UPDATE SET 
                                "Name" = substring(src_u."Args" || u."Name", 1, 10)

                                WHEN NOT MATCHED BY TARGET AND src_u."Id" = 1000 THEN 
                                INSERT ("Name") VALUES ("Args" || '_') 

                                WHEN NOT MATCHED BY SOURCE AND u."Id" = 1000 THEN 
                                UPDATE SET 
                                "Name" = substring(u."Name" || '+', 1, 10)

                                RETURNING u."Id", u."Name"
                                """, query.ToQueryString());
            }

            [TestMethod]
            public void Merged_WhenQueryableAndSourceOnlyUpdate_ReturnMergeWithOutputClause()
            {
                // Arrange
                using var ctx = GetDbContext();

                // Act
                var query = ctx.Users.Merged(
                    ctx.Users.Where(x => x.Name.Length < 10000).Select(x => new { x.Id, Args = x.Name })
                        .OrderBy(x => x.Id).Take(2),
                    u => u.Id,
                    v => v.Id,
                    z => z.SetProperty(q => q.Name, (u, v) => u.Args.Substring(0, 10)).On((u, v) => u.Id == v.Id),
                    z => z.SetProperty(q => q.Name, u => (u.Args + "_")).On(v => v.Id == 1000L),
                    z => z.SetProperty(q => q.Name, v => (v.Name + "+").Substring(0, 10)).On(u => u.Id == 1000L),
                    u => u);

                // Assert
                Assert.AreEqual("""
                                -- @__p_0='2'
                                MERGE INTO "User" AS u
                                USING ( 
                                    SELECT u0."Id", u0."Name" AS "Args"
                                    FROM "User" AS u0
                                    WHERE length(u0."Name")::int < 10000
                                    ORDER BY u0."Id"
                                    LIMIT @__p_0) AS src_u 
                                ON u."Id" = src_u."Id"

                                WHEN MATCHED AND src_u."Id" = u."Id" THEN 
                                UPDATE SET 
                                "Name" = substring(src_u."Args", 1, 10)

                                WHEN NOT MATCHED BY TARGET AND src_u."Id" = 1000 THEN 
                                INSERT ("Name") VALUES ("Args" || '_') 

                                WHEN NOT MATCHED BY SOURCE AND u."Id" = 1000 THEN 
                                UPDATE SET 
                                "Name" = substring(u."Name" || '+', 1, 10)
                                
                                RETURNING u."Id", u."Name"
                                """, query.ToQueryString());
            }

            [TestMethod]
            public void Merged_WhenQueryableAndTargetOnlyUpdate_ReturnMergeWithOutputClause()
            {
                // Arrange
                using var ctx = GetDbContext();

                // Act
                var query = ctx.Users.Merged(
                    ctx.Users.Where(x => x.Name.Length < 10000).Select(x => new { x.Id, Args = x.Name })
                        .OrderBy(x => x.Id).Take(2),
                    u => u.Id,
                    v => v.Id,
                    z => z.SetProperty(q => q.Name, (u, v) => v.Name.Substring(0, 10)).On((u, v) => u.Id == v.Id),
                    z => z.SetProperty(q => q.Name, u => (u.Args + "_")).On(v => v.Id == 1000L),
                    z => z.SetProperty(q => q.Name, v => (v.Name + "+").Substring(0, 10)).On(u => u.Id == 1000L),
                    u => u);

                // Assert
                Assert.AreEqual("""
                                -- @__p_0='2'
                                MERGE INTO "User" AS u
                                USING ( 
                                    SELECT u0."Id", u0."Name" AS "Args"
                                    FROM "User" AS u0
                                    WHERE length(u0."Name")::int < 10000
                                    ORDER BY u0."Id"
                                    LIMIT @__p_0) AS src_u 
                                ON u."Id" = src_u."Id"
                                
                                WHEN MATCHED AND src_u."Id" = u."Id" THEN 
                                UPDATE SET 
                                "Name" = substring(u."Name", 1, 10)
                                
                                WHEN NOT MATCHED BY TARGET AND src_u."Id" = 1000 THEN 
                                INSERT ("Name") VALUES ("Args" || '_') 
                                
                                WHEN NOT MATCHED BY SOURCE AND u."Id" = 1000 THEN 
                                UPDATE SET 
                                "Name" = substring(u."Name" || '+', 1, 10)
                                
                                RETURNING u."Id", u."Name"
                                """, query.ToQueryString());
            }

            [TestMethod]
            public void Merged_WhenQueryableAndConstantUpdate_ReturnMergeWithOutputClause()
            {
                // Arrange
                using var ctx = GetDbContext();

                // Act
                var query = ctx.Users.Merged(
                    ctx.Users.Where(x => x.Name.Length < 10000).Select(x => new { x.Id, Args = x.Name })
                        .OrderBy(x => x.Id).Take(2),
                    u => u.Id,
                    v => v.Id,
                    z => z.SetProperty(q => q.Name, (u, v) => "args").On((u, v) => true),
                    z => z.SetProperty(q => q.Name, u => (u.Args + "_")).On(v => v.Id == 1000L),
                    z => z.SetProperty(q => q.Name, v => (v.Name + "+").Substring(0, 10)).On(u => u.Id == 1000L),
                    u => u);

                // Assert
                Assert.AreEqual("""
                                -- @__p_0='2'
                                MERGE INTO "User" AS u
                                USING ( 
                                    SELECT u0."Id", u0."Name" AS "Args"
                                    FROM "User" AS u0
                                    WHERE length(u0."Name")::int < 10000
                                    ORDER BY u0."Id"
                                    LIMIT @__p_0) AS src_u 
                                ON u."Id" = src_u."Id"

                                WHEN MATCHED AND 1 = 1 THEN 
                                UPDATE SET 
                                "Name" = 'args'

                                WHEN NOT MATCHED BY TARGET AND src_u."Id" = 1000 THEN 
                                INSERT ("Name") VALUES ("Args" || '_') 

                                WHEN NOT MATCHED BY SOURCE AND u."Id" = 1000 THEN 
                                UPDATE SET 
                                "Name" = substring(u."Name" || '+', 1, 10)

                                RETURNING u."Id", u."Name"
                                """, query.ToQueryString());
            }

            [TestMethod]
            public void Merged_WhenQueryableAndConstantInsert_ReturnMergeWithOutputClause()
            {
                // Arrange
                using var ctx = GetDbContext();

                // Act
                var query = ctx.Users.Merged(
                    ctx.Users.Where(x => x.Name.Length < 10000).Select(x => new { x.Id, Args = x.Name })
                        .OrderBy(x => x.Id).Take(2),
                    u => u.Id,
                    v => v.Id,
                    z => z.SetProperty(q => q.Name, (u, v) => (u.Args + v.Name).Substring(0, 10)).On((u, v) => u.Id == v.Id),
                    z => z.SetProperty(q => q.Name, u => "_").On(v => true),
                    z => z.SetProperty(q => q.Name, v => (v.Name + "+").Substring(0, 10)).On(u => u.Id == 1000L),
                    u => u);

                // Assert
                Assert.AreEqual("""
                                -- @__p_0='2'
                                MERGE INTO "User" AS u
                                USING ( 
                                    SELECT u0."Id", u0."Name" AS "Args"
                                    FROM "User" AS u0
                                    WHERE length(u0."Name")::int < 10000
                                    ORDER BY u0."Id"
                                    LIMIT @__p_0) AS src_u 
                                ON u."Id" = src_u."Id"

                                WHEN MATCHED AND src_u."Id" = u."Id" THEN 
                                UPDATE SET 
                                "Name" = substring(src_u."Args" || u."Name", 1, 10)

                                WHEN NOT MATCHED BY TARGET AND 1 = 1 THEN 
                                INSERT ("Name") VALUES ('_') 

                                WHEN NOT MATCHED BY SOURCE AND u."Id" = 1000 THEN 
                                UPDATE SET 
                                "Name" = substring(u."Name" || '+', 1, 10)

                                RETURNING u."Id", u."Name"
                                """, query.ToQueryString());
            }

            [TestMethod]
            public void Merged_WhenQueryableAndConstantDelete_ReturnMergeWithOutputClause()
            {
                // Arrange
                using var ctx = GetDbContext();

                // Act
                var query = ctx.Users.Merged(
                    ctx.Users.Where(x => x.Name.Length < 10000).Select(x => new { x.Id, Args = x.Name })
                        .OrderBy(x => x.Id).Take(2),
                    u => u.Id,
                    v => v.Id,
                    z => z.SetProperty(q => q.Name, (u, v) => (u.Args + v.Name).Substring(0, 10)).On((u, v) => u.Id == v.Id),
                    z => z.SetProperty(q => q.Name, u => (u.Args + "_")).On(v => v.Id == 1000L),
                    z => z.SetProperty(q => q.Name, v => "+++++").On(u => true),
                    u => u);

                // Assert
                Assert.AreEqual("""
                                -- @__p_0='2'
                                MERGE INTO "User" AS u
                                USING ( 
                                    SELECT u0."Id", u0."Name" AS "Args"
                                    FROM "User" AS u0
                                    WHERE length(u0."Name")::int < 10000
                                    ORDER BY u0."Id"
                                    LIMIT @__p_0) AS src_u 
                                ON u."Id" = src_u."Id"

                                WHEN MATCHED AND src_u."Id" = u."Id" THEN 
                                UPDATE SET 
                                "Name" = substring(src_u."Args" || u."Name", 1, 10)

                                WHEN NOT MATCHED BY TARGET AND src_u."Id" = 1000 THEN 
                                INSERT ("Name") VALUES ("Args" || '_') 

                                WHEN NOT MATCHED BY SOURCE AND 1 = 1 THEN 
                                UPDATE SET 
                                "Name" = '+++++'

                                RETURNING u."Id", u."Name"
                                """, query.ToQueryString());
            }

            [TestMethod]
            public void Merged_WhenEnumerableAndMixed_ReturnMergeWithOutputClause()
            {
                // Arrange
                using var ctx = GetDbContext();

                // Act
                var query = ctx.Users.Merged(
                    new[] { new { Id = 1001L, Args = "V1" }, new { Id = 1002L, Args = "V2" } }.AsQueryable(),
                    u => u.Id,
                    v => v.Id,
                    z => z.SetProperty(q => q.Name, (u, v) => (u.Args + v.Name).Substring(0, 10)).On((u, v) => u.Id == v.Id),
                    z => z.SetProperty(q => q.Name, u => (u.Args + "_")).On(v => v.Id <= 1000L),
                    z => z.SetProperty(q => q.Name, v => (v.Name + "+").Substring(0, 10)).On(u => u.Id <= 10000L),
                    u => new { u.Id, TArgs = u.Name, u.Name });

                // Assert
                Assert.AreEqual("""
                                MERGE INTO "User" AS u
                                USING ( 
                                    VALUES (1001, 'V1'), (1002, 'V2')) AS src_u ("Id", "Args")
                                ON u."Id" = src_u."Id"
                                
                                WHEN MATCHED AND src_u."Id" = u."Id" THEN 
                                UPDATE SET 
                                "Name" = substring(src_u."Args" || u."Name", 1, 10)
                                
                                WHEN NOT MATCHED BY TARGET AND src_u."Id" <= 1000 THEN 
                                INSERT ("Name") VALUES ("Args" || '_') 
                                
                                WHEN NOT MATCHED BY SOURCE AND u."Id" <= 10000 THEN 
                                UPDATE SET 
                                "Name" = substring(u."Name" || '+', 1, 10)
                                
                                RETURNING u."Id", u."Name" AS "TArgs", u."Name"
                                """, query.ToQueryString());
            }

            [TestMethod]
            public void Merged_WhenEnumerableAndInserted_ReturnMergeWithOutputClause()
            {
                // Arrange
                using var ctx = GetDbContext();

                // Act
                var query = ctx.Users.Merged(
                    new[] { new { Id = 1001L, Args = "V1" }, new { Id = 1002L, Args = "V2" } }.AsQueryable(),
                    u => u.Id,
                    v => v.Id,
                    z => z.SetProperty(q => q.Name, (u, v) => (u.Args + v.Name).Substring(0, 10)).On((u, v) => u.Id == v.Id),
                    z => z.SetProperty(q => q.Name, u => (u.Args + "_")).On(v => v.Id == 1000L),
                    z => z.SetProperty(q => q.Name, v => (v.Name + "+").Substring(0, 10)).On(u => u.Id <= 10000L),
                    u => u);

                // Assert
                Assert.AreEqual("""
                                MERGE INTO "User" AS u
                                USING ( 
                                    VALUES (1001, 'V1'), (1002, 'V2')) AS src_u ("Id", "Args")
                                ON u."Id" = src_u."Id"

                                WHEN MATCHED AND src_u."Id" = u."Id" THEN 
                                UPDATE SET 
                                "Name" = substring(src_u."Args" || u."Name", 1, 10)

                                WHEN NOT MATCHED BY TARGET AND src_u."Id" = 1000 THEN 
                                INSERT ("Name") VALUES ("Args" || '_') 

                                WHEN NOT MATCHED BY SOURCE AND u."Id" <= 10000 THEN 
                                UPDATE SET 
                                "Name" = substring(u."Name" || '+', 1, 10)

                                RETURNING u."Id", u."Name"
                                """, query.ToQueryString());
            }

            [TestMethod]
            public void Merged_EnumerableAndSourceOnlyUpdate_ReturnMergeWithOutputClause()
            {
                // Arrange
                using var ctx = GetDbContext();

                // Act
                var query = ctx.Users.Merged(
                    new[] { new { Id = 1001L, Args = "V1" }, new { Id = 1002L, Args = "V2" } }.AsQueryable(),
                    u => u.Id,
                    v => v.Id,
                    z => z.SetProperty(q => q.Name, (u, v) => u.Args.Substring(0, 10)).On((u, v) => u.Id == v.Id),
                    z => z.SetProperty(q => q.Name, u => (u.Args + "_")).On(v => v.Id == 1000L),
                    z => z.SetProperty(q => q.Name, v => (v.Name + "+").Substring(0, 10)).On(u => u.Id == 1000L),
                    u => u);

                // Assert
                Assert.AreEqual("""
                                MERGE INTO "User" AS u
                                USING ( 
                                    VALUES (1001, 'V1'), (1002, 'V2')) AS src_u ("Id", "Args")
                                ON u."Id" = src_u."Id"

                                WHEN MATCHED AND src_u."Id" = u."Id" THEN 
                                UPDATE SET 
                                "Name" = substring(src_u."Args", 1, 10)

                                WHEN NOT MATCHED BY TARGET AND src_u."Id" = 1000 THEN 
                                INSERT ("Name") VALUES ("Args" || '_') 

                                WHEN NOT MATCHED BY SOURCE AND u."Id" = 1000 THEN 
                                UPDATE SET 
                                "Name" = substring(u."Name" || '+', 1, 10)

                                RETURNING u."Id", u."Name"
                                """, query.ToQueryString());
            }

            [TestMethod]
            public void Merged_EnumerableAndTargetOnlyUpdate_ReturnMergeWithOutputClause()
            {
                // Arrange
                using var ctx = GetDbContext();

                // Act
                var query = ctx.Users.Merged(
                    new[] { new { Id = 1001L, Args = "V1" }, new { Id = 1002L, Args = "V2" } }.AsQueryable(),
                    u => u.Id,
                    v => v.Id,
                    z => z.SetProperty(q => q.Name, (u, v) => v.Name.Substring(0, 10)).On((u, v) => u.Id == v.Id),
                    z => z.SetProperty(q => q.Name, u => (u.Args + "_")).On(v => v.Id == 1000L),
                    z => z.SetProperty(q => q.Name, v => (v.Name + "+").Substring(0, 10)).On(u => u.Id == 1000L),
                    u => u);

                // Assert
                Assert.AreEqual("""
                                MERGE INTO "User" AS u
                                USING ( 
                                    VALUES (1001, 'V1'), (1002, 'V2')) AS src_u ("Id", "Args")
                                ON u."Id" = src_u."Id"
                                
                                WHEN MATCHED AND src_u."Id" = u."Id" THEN 
                                UPDATE SET 
                                "Name" = substring(u."Name", 1, 10)
                                
                                WHEN NOT MATCHED BY TARGET AND src_u."Id" = 1000 THEN 
                                INSERT ("Name") VALUES ("Args" || '_') 
                                
                                WHEN NOT MATCHED BY SOURCE AND u."Id" = 1000 THEN 
                                UPDATE SET 
                                "Name" = substring(u."Name" || '+', 1, 10)
                                
                                RETURNING u."Id", u."Name"
                                """, query.ToQueryString());
            }

            [TestMethod]
            public void Merged_EnumerableAndConstantUpdate_ReturnMergeWithOutputClause()
            {
                // Arrange
                using var ctx = GetDbContext();

                // Act
                var query = ctx.Users.Merged(
                    new[] { new { Id = 1001L, Args = "V1" }, new { Id = 1002L, Args = "V2" } }.AsQueryable(),
                    u => u.Id,
                    v => v.Id,
                    z => z.SetProperty(q => q.Name, (u, v) => "args").On((u, v) => true),
                    z => z.SetProperty(q => q.Name, u => (u.Args + "_")).On(v => v.Id == 1000L),
                    z => z.SetProperty(q => q.Name, v => (v.Name + "+").Substring(0, 10)).On(u => u.Id == 1000L),
                    u => u);

                // Assert
                Assert.AreEqual("""
                                MERGE INTO "User" AS u
                                USING ( 
                                    VALUES (1001, 'V1'), (1002, 'V2')) AS src_u ("Id", "Args")
                                ON u."Id" = src_u."Id"
                                
                                WHEN MATCHED AND 1 = 1 THEN 
                                UPDATE SET 
                                "Name" = 'args'
                                
                                WHEN NOT MATCHED BY TARGET AND src_u."Id" = 1000 THEN 
                                INSERT ("Name") VALUES ("Args" || '_') 
                                
                                WHEN NOT MATCHED BY SOURCE AND u."Id" = 1000 THEN 
                                UPDATE SET 
                                "Name" = substring(u."Name" || '+', 1, 10)
                                
                                RETURNING u."Id", u."Name"
                                """, query.ToQueryString());
            }

            [TestMethod]
            public void Merged_EnumerableAndConstantInsert_ReturnMergeWithOutputClause()
            {
                // Arrange
                using var ctx = GetDbContext();

                // Act
                var query = ctx.Users.Merged(
                    new[] { new { Id = 1001L, Args = "V1" }, new { Id = 1002L, Args = "V2" } }.AsQueryable(),
                    u => u.Id,
                    v => v.Id,
                    z => z.SetProperty(q => q.Name, (u, v) => (u.Args + v.Name).Substring(0, 10)).On((u, v) => u.Id == v.Id),
                    z => z.SetProperty(q => q.Name, u => "_").On(v => true),
                    z => z.SetProperty(q => q.Name, v => (v.Name + "+").Substring(0, 10)).On(u => u.Id == 1000L),
                    u => u);

                // Assert
                Assert.AreEqual("""
                                MERGE INTO "User" AS u
                                USING ( 
                                    VALUES (1001, 'V1'), (1002, 'V2')) AS src_u ("Id", "Args")
                                ON u."Id" = src_u."Id"
                                
                                WHEN MATCHED AND src_u."Id" = u."Id" THEN 
                                UPDATE SET 
                                "Name" = substring(src_u."Args" || u."Name", 1, 10)
                                
                                WHEN NOT MATCHED BY TARGET AND 1 = 1 THEN 
                                INSERT ("Name") VALUES ('_') 
                                
                                WHEN NOT MATCHED BY SOURCE AND u."Id" = 1000 THEN 
                                UPDATE SET 
                                "Name" = substring(u."Name" || '+', 1, 10)
                                
                                RETURNING u."Id", u."Name"
                                """, query.ToQueryString());
            }

            [TestMethod]
            public void Merged_EnumerableAndConstantDelete_ReturnMergeWithOutputClause()
            {
                // Arrange
                using var ctx = GetDbContext();

                // Act
                var query = ctx.Users.Merged(
                    new[] { new { Id = 1001L, Args = "V1" }, new { Id = 1002L, Args = "V2" } }.AsQueryable(),
                    u => u.Id,
                    v => v.Id,
                    z => z.SetProperty(q => q.Name, (u, v) => (u.Args + v.Name).Substring(0, 10)).On((u, v) => u.Id == v.Id),
                    z => z.SetProperty(q => q.Name, u => (u.Args + "_")).On(v => v.Id == 1000L),
                    z => z.SetProperty(q => q.Name, v => "+++++").On(u => true),
                    u => u);

                // Assert
                Assert.AreEqual("""
                                MERGE INTO "User" AS u
                                USING ( 
                                    VALUES (1001, 'V1'), (1002, 'V2')) AS src_u ("Id", "Args")
                                ON u."Id" = src_u."Id"
                                
                                WHEN MATCHED AND src_u."Id" = u."Id" THEN 
                                UPDATE SET 
                                "Name" = substring(src_u."Args" || u."Name", 1, 10)
                                
                                WHEN NOT MATCHED BY TARGET AND src_u."Id" = 1000 THEN 
                                INSERT ("Name") VALUES ("Args" || '_') 
                                
                                WHEN NOT MATCHED BY SOURCE AND 1 = 1 THEN 
                                UPDATE SET 
                                "Name" = '+++++'
                                
                                RETURNING u."Id", u."Name"
                                """, query.ToQueryString());
            }

            [TestMethod]
            public void Merged_CompiledEnumerableAndConstantDelete_ReturnMergeWithOutputClause()
            {
                // Arrange
                using var ctx = GetDbContext();

                // Act
                var query = ctx.Users.Merged(
                    new[] { new { Id = 1001L, Args = "V1" }, new { Id = 1002L, Args = "V2" } }.AsQueryable(),
                    u => u.Id,
                    v => v.Id,
                    z => z.SetProperty(q => q.Name, (u, v) => (u.Args + v.Name).Substring(0, 10)).On((u, v) => u.Id == v.Id),
                    z => z.SetProperty(q => q.Name, u => (u.Args + "_")).On(v => v.Id == 1000L),
                    z => z.SetProperty(q => q.Name, v => "+++++").On(u => true),
                    u => u);

                EF.CompileAsyncQuery<PgUsersDbContext, int, User>(
                    (x, i) => x.Users.Merged(
                        //new[] { new { Id = 1001L, Args = "V1" }, new { Id = 1002L, Args = "V2" } }.AsQueryable(),
                        x.Users.AsQueryable(),
                        u => u.Id,
                        v => v.Id,
                        z => z.SetProperty(q => q.Name, (u, v) => (u.Name + v.Name).Substring(0, 10)).On((u, v) => u.Id == v.Id),
                        z => z.SetProperty(q => q.Name, u => (u.Name + "_")).On(v => v.Id == 1002L),
                        z => z.SetProperty(q => q.Name, v => "+++++").On(u => true == true!),
                        u => u).AsQueryable()
                )(ctx, 1);

                // Assert
                Assert.AreEqual("""
                                MERGE INTO "User" AS u
                                USING ( 
                                    VALUES (1001, 'V1'), (1002, 'V2')) AS src_u ("Id", "Args")
                                ON u."Id" = src_u."Id"

                                WHEN MATCHED AND src_u."Id" = u."Id" THEN 
                                UPDATE SET 
                                "Name" = substring(src_u."Args" || u."Name", 1, 10)

                                WHEN NOT MATCHED BY TARGET AND src_u."Id" = 1000 THEN 
                                INSERT ("Name") VALUES ("Args" || '_') 

                                WHEN NOT MATCHED BY SOURCE AND 1 = 1 THEN 
                                UPDATE SET 
                                "Name" = '+++++'

                                RETURNING u."Id", u."Name"
                                """, query.ToQueryString());
            }

            [TestMethod]
            public void Merged_When2QueryableAndAction_ReturnMergeWithOutputClause()
            {
                // Arrange
                using var ctx = GetDbContext();

                // Act
                var query = ctx.Users.Merged(
                    ctx.Users.Where(x => x.Name.Length < 10000).Select(x => new { x.Id, Args = x.Name })
                        .OrderBy(x => x.Id).Take(2),
                    u => u.Id,
                    v => v.Id,
                    z => z.SetProperty(q => q.Name, (u, v) => (u.Args + v.Name).Substring(0, 10)).On((u, v) => u.Id == v.Id),
                    z => z.SetProperty(q => q.Name, u => (u.Args + "_")).On(v => v.Id == 1000L),
                    z => z.SetProperty(q => q.Name, v => (v.Name + "+").Substring(0, 10)).On(u => u.Id <= 10000L),
                    (u, v) => new
                    {
                        Action = CustomDbFunctions.MergeAction(),
                        u.Id, 
                        FArgs = v.Name,
                        Action3 = CustomDbFunctions.MergeAction().Substring(0, 1),
                        TArgs = u.Name, 
                        u.Name,
                        Action2 = CustomDbFunctions.MergeAction() + "1"
                    });

                // Assert
                Assert.AreEqual("""
                                -- @__p_0='2'
                                WITH OLD AS (
                                    SELECT "Id", "Name"
                                    FROM "User"
                                ),
                                u AS (
                                    MERGE INTO "User" AS u
                                    USING ( 
                                        SELECT u0."Id", u0."Name" AS "Args"
                                        FROM "User" AS u0
                                        WHERE length(u0."Name")::int < 10000
                                        ORDER BY u0."Id"
                                        LIMIT @__p_0) AS src_u 
                                    ON u."Id" = src_u."Id"
                                
                                    WHEN MATCHED AND src_u."Id" = u."Id" THEN 
                                    UPDATE SET 
                                    "Name" = substring(src_u."Args" || u."Name", 1, 10)
                                
                                    WHEN NOT MATCHED BY TARGET AND src_u."Id" = 1000 THEN 
                                    INSERT ("Name") VALUES ("Args" || '_') 
                                
                                    WHEN NOT MATCHED BY SOURCE AND u."Id" <= 10000 THEN 
                                    UPDATE SET 
                                    "Name" = substring(u."Name" || '+', 1, 10)
                                
                                    RETURNING u."Id", u."Name", merge_action() AS a0
                                )
                                SELECT u.a0 AS "Action", u."Id", OLD."Name" AS "FArgs", substring(u.a0, 1, 1) AS "Action3", u."Name" AS "TArgs", u."Name", u.a0 || '1' AS "Action2"
                                FROM u
                                LEFT JOIN OLD ON OLD."Id" = u."Id"
                                """, query.ToQueryString());
            }

        }
    }
}