using EFCore.ReturningExtensions.Extensions;
using EFCore.ReturningExtensions.Tests.Data;
using Microsoft.EntityFrameworkCore;

namespace EFCore.ReturningExtensions.Tests
{
    public sealed partial class UpsertWithReturningTests
    {
        [TestClass]
        public sealed class Postgres : UpsertWithReturningTests<PgUsersDbContext>
        {
            [TestMethod]
            public void Upserted_When2QueryableAndMixed_ReturnUpsertWithOutputClause()
            {
                // Arrange
                using var ctx = GetDbContext();

                // Act
                var query = ctx.Users.Upserted(
                    ctx.Users.Where(x => x.Name.Length < 10000).Select(x => new { x.Id, Name = x.Name })
                        .OrderBy(x => x.Id).Take(2),
                    u => u.Id,
                    v => v.Id,
                    z => z.SetProperty(q => q.Name, (u, v) => (u.Name + v.Name).Substring(0, 10)).On((u, v) => u.Id == v.Id),
                    z => z.SetProperty(q => q.Name, u => (u.Name + "_")).On(v => v.Id == 1000L),
                    z => z.SetProperty(q => q.Name, v => (v.Name + "+").Substring(0, 10)).On(u => u.Id <= 10000L),
                    (u, v) => new { u.Id, FName = v.Name, TName = u.Name, Name = u.Name });

                // Assert
                Assert.AreEqual("""
                                -- @p='2'
                                WITH OLD AS (
                                    SELECT "Id", "Name"
                                    FROM "User"
                                    FOR UPDATE
                                ),
                                u AS (
                                    INSERT INTO "User" AS u ("Id", "Name")
                                    SELECT u0."Id", u0."Name"
                                    FROM "User" AS u0
                                    WHERE length(u0."Name")::int < 10000
                                    ORDER BY u0."Id"
                                    LIMIT @p
                                    ON CONFLICT ("Id") DO UPDATE SET
                                        "Name" = substring(EXCLUDED."Name" || u."Name", 1, 10)
                                    WHERE EXCLUDED."Id" = u."Id"
                                    RETURNING u."Id", u."Name"
                                )
                                SELECT u."Id", OLD."Name" AS "FName", u."Name" AS "TName", u."Name"
                                FROM u
                                LEFT JOIN OLD ON OLD."Id" = u."Id"
                                """, query.ToQueryString());
            }

            [TestMethod]
            public void Upserted_When2QueryableAndInserted_ReturnUpsertWithOutputClause()
            {
                // Arrange
                using var ctx = GetDbContext();

                // Act
                var query = ctx.Users.Upserted(
                    ctx.Users.Where(x => x.Name.Length < 10000).Select(x => new { x.Id, Name = x.Name })
                        .OrderBy(x => x.Id).Take(2),
                    u => u.Id,
                    v => v.Id,
                    z => z.SetProperty(q => q.Name, (u, v) => (u.Name + v.Name).Substring(0, 10)).On((u, v) => u.Id == v.Id),
                    z => z.SetProperty(q => q.Name, u => (u.Name + "_")).On(v => v.Id == 1000L),
                    z => z.SetProperty(q => q.Name, v => (v.Name + "+").Substring(0, 10)).On(u => u.Id == 1000L),
                    (u, v) => u);

                // Assert
                Assert.AreEqual("""
                                -- @p='2'
                                INSERT INTO "User" AS u ("Id", "Name")
                                SELECT u0."Id", u0."Name"
                                FROM "User" AS u0
                                WHERE length(u0."Name")::int < 10000
                                ORDER BY u0."Id"
                                LIMIT @p
                                ON CONFLICT ("Id") DO UPDATE SET
                                    "Name" = substring(EXCLUDED."Name" || u."Name", 1, 10)
                                WHERE EXCLUDED."Id" = u."Id"
                                RETURNING u."Id", u."Name"
                                """, query.ToQueryString());
            }

            [TestMethod]
            public void Upserted_When2QueryableAndDeleted_ReturnUpsertWithOutputClause()
            {
                // Arrange
                using var ctx = GetDbContext();

                // Act
                var query = ctx.Users.Upserted(
                    ctx.Accounts.Where(x => x.Name.Length < 10000)
                        .Select(x => new User { Id = x.Id, Name = x.Name })
                        .OrderBy(x => x.Id).Take(2),
                    u => u.Id,
                    v => v.Id,
                    z => z.SetProperty(q => q.Name, (u, v) => (u.Name + v.Name).Substring(0, 10)).On((u, v) => u.Id == v.Id),
                    z => z.SetProperty(q => q.Name, u => (u.Name + "_")).On(v => v.Id == 1000L),
                    z => z.SetProperty(q => q.Name, v => (v.Name + "+").Substring(0, 10)).On(u => u.Id <= 10000L),
                    (u, v) => v);

                // Assert
                Assert.AreEqual("""
                                -- @p='2'
                                WITH OLD AS (
                                    SELECT "Id", "Name"
                                    FROM "User"
                                    FOR UPDATE
                                ),
                                u AS (
                                    INSERT INTO "User" AS u ("Id", "Name")
                                    SELECT a."Id", a."Name"
                                    FROM "Account" AS a
                                    WHERE length(a."Name")::int < 10000
                                    ORDER BY a."Id"
                                    LIMIT @p
                                    ON CONFLICT ("Id") DO UPDATE SET
                                        "Name" = substring(EXCLUDED."Name" || u."Name", 1, 10)
                                    WHERE EXCLUDED."Id" = u."Id"
                                    RETURNING u."Id", u."Name"
                                )
                                SELECT OLD."Id", OLD."Name"
                                FROM u
                                LEFT JOIN OLD ON OLD."Id" = u."Id"
                                """, query.ToQueryString());
            }

            [TestMethod]
            public void Upserted_When2EnumerableAndMixed_ReturnUpsertWithOutputClause()
            {
                // Arrange
                using var ctx = GetDbContext();

                // Act
                var query = ctx.Users.Upserted(
                    new[] { new User { Id = 1001L, Name = "V1" }, new User { Id = 1002L, Name = "V2" } }.AsQueryable(),
                    u => u.Id,
                    v => v.Id,
                    z => z.SetProperty(q => q.Name, (u, v) => (u.Name + v.Name).Substring(0, 10)).On((u, v) => u.Id == v.Id),
                    z => z.SetProperty(q => q.Name, u => (u.Name + "_")).On(v => v.Id <= 1000L),
                    z => z.SetProperty(q => q.Name, v => (v.Name + "+").Substring(0, 10)).On(u => u.Id <= 10000L),
                    (u, v) => new { u.Id, FName = v.Name + u.Name, TName = u.Name, Name = u.Name });

                // Assert
                Assert.AreEqual("""
                                WITH OLD AS (
                                    SELECT "Id", "Name"
                                    FROM "User"
                                    FOR UPDATE
                                ),
                                u AS (
                                    INSERT INTO "User" AS u ("Id", "Name")
                                    VALUES (1001, 'V1'), (1002, 'V2')
                                    ON CONFLICT ("Id") DO UPDATE SET
                                        "Name" = substring(EXCLUDED."Name" || u."Name", 1, 10)
                                    WHERE EXCLUDED."Id" = u."Id"
                                    RETURNING u."Id", u."Name"
                                )
                                SELECT u."Id", OLD."Name" || u."Name" AS "FName", u."Name" AS "TName", u."Name"
                                FROM u
                                LEFT JOIN OLD ON OLD."Id" = u."Id"
                                """, query.ToQueryString());
            }

            [TestMethod]
            public void Upserted_When2EnumerableAndInserted_ReturnUpsertWithOutputClause()
            {
                // Arrange
                using var ctx = GetDbContext();

                // Act
                var query = ctx.Users.Upserted(
                    new[] { new User { Id = 1001L, Name = "V1" }, new User { Id = 1002L, Name = "V2" } }.AsQueryable(),
                    u => u.Id,
                    v => v.Id,
                    z => z.SetProperty(q => q.Name, (u, v) => (u.Name + v.Name).Substring(0, 10)).On((u, v) => u.Id == v.Id),
                    z => z.SetProperty(q => q.Name, u => (u.Name + "_")).On(v => v.Id == 1000L),
                    z => z.SetProperty(q => q.Name, v => (v.Name + "+").Substring(0, 10)).On(u => u.Id <= 10000L),
                    (u, v) => u);

                // Assert
                Assert.AreEqual("""
                                INSERT INTO "User" AS u ("Id", "Name")
                                VALUES (1001, 'V1'), (1002, 'V2')
                                ON CONFLICT ("Id") DO UPDATE SET
                                    "Name" = substring(EXCLUDED."Name" || u."Name", 1, 10)
                                WHERE EXCLUDED."Id" = u."Id"
                                RETURNING u."Id", u."Name"
                                """, query.ToQueryString());
            }

            [TestMethod]
            public void Upserted_When2EnumerableAndDeleted_ReturnUpsertWithOutputClause()
            {
                // Arrange
                using var ctx = GetDbContext();

                // Act
                var query = ctx.Users.Upserted(
                    new[] { new User { Id = 1001L, Name = "V1" }, new User { Id = 1002L, Name = "V2" } }.AsQueryable(),
                    u => u.Id,
                    v => v.Id,
                    z => z.SetProperty(q => q.Name, (u, v) => (u.Name + v.Name).Substring(0, 10)).On((u, v) => u.Id == v.Id),
                    z => z.SetProperty(q => q.Name, u => (u.Name + "_")).On(v => v.Id < 100L),
                    z => z.SetProperty(q => q.Name, v => (v.Name + "+").Substring(0, 10)).On(u => u.Id <= 10000L),
                    (u, v) => v);

                // Assert
                Assert.AreEqual("""
                                WITH OLD AS (
                                    SELECT "Id", "Name"
                                    FROM "User"
                                    FOR UPDATE
                                ),
                                u AS (
                                    INSERT INTO "User" AS u ("Id", "Name")
                                    VALUES (1001, 'V1'), (1002, 'V2')
                                    ON CONFLICT ("Id") DO UPDATE SET
                                        "Name" = substring(EXCLUDED."Name" || u."Name", 1, 10)
                                    WHERE EXCLUDED."Id" = u."Id"
                                    RETURNING u."Id", u."Name"
                                )
                                SELECT OLD."Id", OLD."Name"
                                FROM u
                                LEFT JOIN OLD ON OLD."Id" = u."Id"
                                """, query.ToQueryString());
            }

            [TestMethod]
            public void Upserted_WhenQueryableAndMixed_ReturnUpsertWithOutputClause()
            {
                // Arrange
                using var ctx = GetDbContext();

                // Act
                var query = ctx.Users.Upserted(
                    ctx.Users.Where(x => x.Name.Length < 10000).Select(x => new { x.Id, Name = x.Name })
                        .OrderBy(x => x.Id).Take(2),
                    u => u.Id,
                    v => v.Id,
                    z => z.SetProperty(q => q.Name, (u, v) => (u.Name + v.Name).Substring(0, 10)).On((u, v) => u.Id == v.Id),
                    z => z.SetProperty(q => q.Name, u => (u.Name + "_")).On(v => v.Id == 1000L),
                    z => z.SetProperty(q => q.Name, v => (v.Name + "+").Substring(0, 10)).On(u => u.Id <= 10000L),
                    u => new { u.Id, Name = u.Name });

                // Assert
                Assert.AreEqual("""
                                -- @p='2'
                                INSERT INTO "User" AS u ("Id", "Name")
                                SELECT u0."Id", u0."Name"
                                FROM "User" AS u0
                                WHERE length(u0."Name")::int < 10000
                                ORDER BY u0."Id"
                                LIMIT @p
                                ON CONFLICT ("Id") DO UPDATE SET
                                    "Name" = substring(EXCLUDED."Name" || u."Name", 1, 10)
                                WHERE EXCLUDED."Id" = u."Id"
                                RETURNING u."Id", u."Name"
                                """, query.ToQueryString());
            }

            [TestMethod]
            public void Upserted_WhenQueryableAndInserted_ReturnUpsertWithOutputClause()
            {
                // Arrange
                using var ctx = GetDbContext();

                // Act
                var query = ctx.Users.Upserted(
                    ctx.Users.Where(x => x.Name.Length < 10000).Select(x => new { x.Id, Name = x.Name })
                        .OrderBy(x => x.Id).Take(2),
                    u => u.Id,
                    v => v.Id,
                    z => z.SetProperty(q => q.Name, (u, v) => (u.Name + v.Name).Substring(0, 10)).On((u, v) => u.Id == v.Id),
                    z => z.SetProperty(q => q.Name, u => (u.Name + "_")).On(v => v.Id == 1000L),
                    z => z.SetProperty(q => q.Name, v => (v.Name + "+").Substring(0, 10)).On(u => u.Id == 1000L),
                    u => u);

                // Assert
                Assert.AreEqual("""
                                -- @p='2'
                                INSERT INTO "User" AS u ("Id", "Name")
                                SELECT u0."Id", u0."Name"
                                FROM "User" AS u0
                                WHERE length(u0."Name")::int < 10000
                                ORDER BY u0."Id"
                                LIMIT @p
                                ON CONFLICT ("Id") DO UPDATE SET
                                    "Name" = substring(EXCLUDED."Name" || u."Name", 1, 10)
                                WHERE EXCLUDED."Id" = u."Id"
                                RETURNING u."Id", u."Name"
                                """, query.ToQueryString());
            }

            [TestMethod]
            public void Upserted_WhenQueryableAndSourceOnlyUpdate_ReturnUpsertWithOutputClause()
            {
                // Arrange
                using var ctx = GetDbContext();

                // Act
                var query = ctx.Users.Upserted(
                    ctx.Users.Where(x => x.Name.Length < 10000).Select(x => new { x.Id, Name = x.Name })
                        .OrderBy(x => x.Id).Take(2),
                    u => u.Id,
                    v => v.Id,
                    z => z.SetProperty(q => q.Name, (u, v) => u.Name.Substring(0, 10)).On((u, v) => u.Id == v.Id),
                    z => z.SetProperty(q => q.Name, u => (u.Name + "_")).On(v => v.Id == 1000L),
                    z => z.SetProperty(q => q.Name, v => (v.Name + "+").Substring(0, 10)).On(u => u.Id == 1000L),
                    u => u);

                // Assert
                Assert.AreEqual("""
                                -- @p='2'
                                INSERT INTO "User" AS u ("Id", "Name")
                                SELECT u0."Id", u0."Name"
                                FROM "User" AS u0
                                WHERE length(u0."Name")::int < 10000
                                ORDER BY u0."Id"
                                LIMIT @p
                                ON CONFLICT ("Id") DO UPDATE SET
                                    "Name" = substring(EXCLUDED."Name", 1, 10)
                                WHERE EXCLUDED."Id" = u."Id"
                                RETURNING u."Id", u."Name"
                                """, query.ToQueryString());
            }

            [TestMethod]
            public void Upserted_WhenQueryableAndTargetOnlyUpdate_ReturnUpsertWithOutputClause()
            {
                // Arrange
                using var ctx = GetDbContext();

                // Act
                var query = ctx.Users.Upserted(
                    ctx.Users.Where(x => x.Name.Length < 10000).Select(x => new { x.Id, Name = x.Name })
                        .OrderBy(x => x.Id).Take(2),
                    u => u.Id,
                    v => v.Id,
                    z => z.SetProperty(q => q.Name, (u, v) => v.Name.Substring(0, 10)).On((u, v) => u.Id == v.Id),
                    z => z.SetProperty(q => q.Name, u => (u.Name + "_")).On(v => v.Id == 1000L),
                    z => z.SetProperty(q => q.Name, v => (v.Name + "+").Substring(0, 10)).On(u => u.Id == 1000L),
                    u => u);

                // Assert
                Assert.AreEqual("""
                                -- @p='2'
                                INSERT INTO "User" AS u ("Id", "Name")
                                SELECT u0."Id", u0."Name"
                                FROM "User" AS u0
                                WHERE length(u0."Name")::int < 10000
                                ORDER BY u0."Id"
                                LIMIT @p
                                ON CONFLICT ("Id") DO UPDATE SET
                                    "Name" = substring(u."Name", 1, 10)
                                WHERE EXCLUDED."Id" = u."Id"
                                RETURNING u."Id", u."Name"
                                """, query.ToQueryString());
            }

            [TestMethod]
            public void Upserted_WhenQueryableAndConstantUpdate_ReturnUpsertWithOutputClause()
            {
                // Arrange
                using var ctx = GetDbContext();

                // Act
                var query = ctx.Users.Upserted(
                    ctx.Users.Where(x => x.Name.Length < 10000).Select(x => new { x.Id, Name = x.Name })
                        .OrderBy(x => x.Id).Take(2),
                    u => u.Id,
                    v => v.Id,
                    z => z.SetProperty(q => q.Name, (u, v) => "Name").On((u, v) => true),
                    z => z.SetProperty(q => q.Name, u => (u.Name + "_")).On(v => v.Id == 1000L),
                    z => z.SetProperty(q => q.Name, v => (v.Name + "+").Substring(0, 10)).On(u => u.Id == 1000L),
                    u => u);

                // Assert
                Assert.AreEqual("""
                                -- @p='2'
                                INSERT INTO "User" AS u ("Id", "Name")
                                SELECT u0."Id", u0."Name"
                                FROM "User" AS u0
                                WHERE length(u0."Name")::int < 10000
                                ORDER BY u0."Id"
                                LIMIT @p
                                ON CONFLICT ("Id") DO UPDATE SET
                                    "Name" = 'Name'
                                WHERE 1 = 1
                                RETURNING u."Id", u."Name"
                                """, query.ToQueryString());
            }

            [TestMethod]
            public void Upserted_WhenQueryableAndConstantInsert_ReturnUpsertWithOutputClause()
            {
                // Arrange
                using var ctx = GetDbContext();

                // Act
                var query = ctx.Users.Upserted(
                    ctx.Users.Where(x => x.Name.Length < 10000).Select(x => new { x.Id, Name = x.Name })
                        .OrderBy(x => x.Id).Take(2),
                    u => u.Id,
                    v => v.Id,
                    z => z.SetProperty(q => q.Name, (u, v) => (u.Name + v.Name).Substring(0, 10)).On((u, v) => u.Id == v.Id),
                    z => z.SetProperty(q => q.Name, u => "_").On(v => true),
                    z => z.SetProperty(q => q.Name, v => (v.Name + "+").Substring(0, 10)).On(u => u.Id == 1000L),
                    u => u);

                // Assert
                Assert.AreEqual("""
                                -- @p='2'
                                INSERT INTO "User" AS u ("Id", "Name")
                                SELECT u0."Id", u0."Name"
                                FROM "User" AS u0
                                WHERE length(u0."Name")::int < 10000
                                ORDER BY u0."Id"
                                LIMIT @p
                                ON CONFLICT ("Id") DO UPDATE SET
                                    "Name" = substring(EXCLUDED."Name" || u."Name", 1, 10)
                                WHERE EXCLUDED."Id" = u."Id"
                                RETURNING u."Id", u."Name"
                                """, query.ToQueryString());
            }

            [TestMethod]
            public void Upserted_WhenQueryableAndConstantDelete_ReturnUpsertWithOutputClause()
            {
                // Arrange
                using var ctx = GetDbContext();

                // Act
                var query = ctx.Users.Upserted(
                    ctx.Users.Where(x => x.Name.Length < 10000).Select(x => new { x.Id, Name = x.Name })
                        .OrderBy(x => x.Id).Take(2),
                    u => u.Id,
                    v => v.Id,
                    z => z.SetProperty(q => q.Name, (u, v) => (u.Name + v.Name).Substring(0, 10)).On((u, v) => u.Id == v.Id),
                    z => z.SetProperty(q => q.Name, u => (u.Name + "_")).On(v => v.Id == 1000L),
                    z => z.SetProperty(q => q.Name, v => "+++++").On(u => true),
                    u => u);

                // Assert
                Assert.AreEqual("""
                                -- @p='2'
                                INSERT INTO "User" AS u ("Id", "Name")
                                SELECT u0."Id", u0."Name"
                                FROM "User" AS u0
                                WHERE length(u0."Name")::int < 10000
                                ORDER BY u0."Id"
                                LIMIT @p
                                ON CONFLICT ("Id") DO UPDATE SET
                                    "Name" = substring(EXCLUDED."Name" || u."Name", 1, 10)
                                WHERE EXCLUDED."Id" = u."Id"
                                RETURNING u."Id", u."Name"
                                """, query.ToQueryString());
            }

            [TestMethod]
            public void Upserted_WhenEnumerableAndMixed_ReturnUpsertWithOutputClause()
            {
                // Arrange
                using var ctx = GetDbContext();

                // Act
                var query = ctx.Users.Upserted(
                    new[] { new User { Id = 1001L, Name = "V1" }, new User { Id = 1002L, Name = "V2" } }.AsQueryable(),
                    u => u.Id,
                    v => v.Id,
                    z => z.SetProperty(q => q.Name, (u, v) => (u.Name + v.Name).Substring(0, 10)).On((u, v) => u.Id == v.Id),
                    z => z.SetProperty(q => q.Name, u => (u.Name + "_")).On(v => v.Id <= 1000L),
                    z => z.SetProperty(q => q.Name, v => (v.Name + "+").Substring(0, 10)).On(u => u.Id <= 10000L),
                    u => new { u.Id, TName = u.Name, Name = u.Name });

                // Assert
                Assert.AreEqual("""
                                INSERT INTO "User" AS u ("Id", "Name")
                                VALUES (1001, 'V1'), (1002, 'V2')
                                ON CONFLICT ("Id") DO UPDATE SET
                                    "Name" = substring(EXCLUDED."Name" || u."Name", 1, 10)
                                WHERE EXCLUDED."Id" = u."Id"
                                RETURNING u."Id", u."Name" AS "TName", u."Name"
                                """, query.ToQueryString());
            }

            [TestMethod]
            public void Upserted_WhenEnumerableAndInserted_ReturnUpsertWithOutputClause()
            {
                // Arrange
                using var ctx = GetDbContext();

                // Act
                var query = ctx.Users.Upserted(
                    new[] { new User { Id = 1001L, Name = "V1" }, new User { Id = 1002L, Name = "V2" } }.AsQueryable(),
                    u => u.Id,
                    v => v.Id,
                    z => z.SetProperty(q => q.Name, (u, v) => (u.Name + v.Name).Substring(0, 10)).On((u, v) => u.Id == v.Id),
                    z => z.SetProperty(q => q.Name, u => (u.Name + "_")).On(v => v.Id == 1000L),
                    z => z.SetProperty(q => q.Name, v => (v.Name + "+").Substring(0, 10)).On(u => u.Id <= 10000L),
                    u => u);

                // Assert
                Assert.AreEqual("""
                                INSERT INTO "User" AS u ("Id", "Name")
                                VALUES (1001, 'V1'), (1002, 'V2')
                                ON CONFLICT ("Id") DO UPDATE SET
                                    "Name" = substring(EXCLUDED."Name" || u."Name", 1, 10)
                                WHERE EXCLUDED."Id" = u."Id"
                                RETURNING u."Id", u."Name"
                                """, query.ToQueryString());
            }

            [TestMethod]
            public void Upserted_EnumerableAndSourceOnlyUpdate_ReturnUpsertWithOutputClause()
            {
                // Arrange
                using var ctx = GetDbContext();

                // Act
                var query = ctx.Users.Upserted(
                    new[] { new User { Id = 1001L, Name = "V1" }, new User { Id = 1002L, Name = "V2" } }.AsQueryable(),
                    u => u.Id,
                    v => v.Id,
                    z => z.SetProperty(q => q.Name, (u, v) => u.Name.Substring(0, 10)).On((u, v) => u.Id == v.Id),
                    z => z.SetProperty(q => q.Name, u => (u.Name + "_")).On(v => v.Id == 1000L),
                    z => z.SetProperty(q => q.Name, v => (v.Name + "+").Substring(0, 10)).On(u => u.Id == 1000L),
                    u => u);

                // Assert
                Assert.AreEqual("""
                                INSERT INTO "User" AS u ("Id", "Name")
                                VALUES (1001, 'V1'), (1002, 'V2')
                                ON CONFLICT ("Id") DO UPDATE SET
                                    "Name" = substring(EXCLUDED."Name", 1, 10)
                                WHERE EXCLUDED."Id" = u."Id"
                                RETURNING u."Id", u."Name"
                                """, query.ToQueryString());
            }

            [TestMethod]
            public void Upserted_EnumerableAndTargetOnlyUpdate_ReturnUpsertWithOutputClause()
            {
                // Arrange
                using var ctx = GetDbContext();

                // Act
                var query = ctx.Users.Upserted(
                    new[] { new User { Id = 1001L, Name = "V1" }, new User { Id = 1002L, Name = "V2" } }.AsQueryable(),
                    u => u.Id,
                    v => v.Id,
                    z => z.SetProperty(q => q.Name, (u, v) => v.Name.Substring(0, 10)).On((u, v) => u.Id == v.Id),
                    z => z.SetProperty(q => q.Name, u => (u.Name + "_")).On(v => v.Id == 1000L),
                    z => z.SetProperty(q => q.Name, v => (v.Name + "+").Substring(0, 10)).On(u => u.Id == 1000L),
                    u => u);

                // Assert
                Assert.AreEqual("""
                                INSERT INTO "User" AS u ("Id", "Name")
                                VALUES (1001, 'V1'), (1002, 'V2')
                                ON CONFLICT ("Id") DO UPDATE SET
                                    "Name" = substring(u."Name", 1, 10)
                                WHERE EXCLUDED."Id" = u."Id"
                                RETURNING u."Id", u."Name"
                                """, query.ToQueryString());
            }

            [TestMethod]
            public void Upserted_EnumerableAndConstantUpdate_ReturnUpsertWithOutputClause()
            {
                // Arrange
                using var ctx = GetDbContext();

                // Act
                var query = ctx.Users.Upserted(
                    new[] { new User { Id = 1001L, Name = "V1" }, new User { Id = 1002L, Name = "V2" } }.AsQueryable(),
                    u => u.Id,
                    v => v.Id,
                    z => z.SetProperty(q => q.Name, (u, v) => "Name").On((u, v) => true),
                    z => z.SetProperty(q => q.Name, u => (u.Name + "_")).On(v => v.Id == 1000L),
                    z => z.SetProperty(q => q.Name, v => (v.Name + "+").Substring(0, 10)).On(u => u.Id == 1000L),
                    u => u);

                // Assert
                Assert.AreEqual("""
                                INSERT INTO "User" AS u ("Id", "Name")
                                VALUES (1001, 'V1'), (1002, 'V2')
                                ON CONFLICT ("Id") DO UPDATE SET
                                    "Name" = 'Name'
                                WHERE 1 = 1
                                RETURNING u."Id", u."Name"
                                """, query.ToQueryString());
            }

            [TestMethod]
            public void Upserted_EnumerableAndConstantInsert_ReturnUpsertWithOutputClause()
            {
                // Arrange
                using var ctx = GetDbContext();

                // Act
                var query = ctx.Users.Upserted(
                    new[] { new User { Id = 1001L, Name = "V1" }, new User { Id = 1002L, Name = "V2" } }.AsQueryable(),
                    u => u.Id,
                    v => v.Id,
                    z => z.SetProperty(q => q.Name, (u, v) => (u.Name + v.Name).Substring(0, 10)).On((u, v) => u.Id == v.Id),
                    z => z.SetProperty(q => q.Name, u => "_").On(v => true),
                    z => z.SetProperty(q => q.Name, v => (v.Name + "+").Substring(0, 10)).On(u => u.Id == 1000L),
                    u => u);

                // Assert
                Assert.AreEqual("""
                                INSERT INTO "User" AS u ("Id", "Name")
                                VALUES (1001, 'V1'), (1002, 'V2')
                                ON CONFLICT ("Id") DO UPDATE SET
                                    "Name" = substring(EXCLUDED."Name" || u."Name", 1, 10)
                                WHERE EXCLUDED."Id" = u."Id"
                                RETURNING u."Id", u."Name"
                                """, query.ToQueryString());
            }

            [TestMethod]
            public void Upserted_EnumerableAndConstantDelete_ReturnUpsertWithOutputClause()
            {
                // Arrange
                using var ctx = GetDbContext();

                // Act
                var query = ctx.Users.Upserted(
                    new[] { new User { Id = 1001L, Name = "V1" }, new User { Id = 1002L, Name = "V2" } }.AsQueryable(),
                    u => u.Id,
                    v => v.Id,
                    z => z.SetProperty(q => q.Name, (u, v) => (u.Name + v.Name).Substring(0, 10)).On((u, v) => u.Id == v.Id),
                    z => z.SetProperty(q => q.Name, u => (u.Name + "_")).On(v => v.Id == 1000L),
                    z => z.SetProperty(q => q.Name, v => "+++++").On(u => true),
                    u => u);

                // Assert
                Assert.AreEqual("""
                                INSERT INTO "User" AS u ("Id", "Name")
                                VALUES (1001, 'V1'), (1002, 'V2')
                                ON CONFLICT ("Id") DO UPDATE SET
                                    "Name" = substring(EXCLUDED."Name" || u."Name", 1, 10)
                                WHERE EXCLUDED."Id" = u."Id"
                                RETURNING u."Id", u."Name"
                                """, query.ToQueryString());
            }

            [TestMethod]
            public void Upserted_CompiledEnumerableAndConstantDelete_ReturnUpsertWithOutputClause()
            {
                // Arrange
                using var ctx = GetDbContext();

                // Act
                var query = ctx.Users.Upserted(
                    new[] { new User { Id = 1001L, Name = "V1" }, new User { Id = 1002L, Name = "V2" } }.AsQueryable(),
                    u => u.Id,
                    v => v.Id,
                    z => z.SetProperty(q => q.Name, (u, v) => (u.Name + v.Name).Substring(0, 10)).On((u, v) => u.Id == v.Id),
                    z => z.SetProperty(q => q.Name, u => (u.Name + "_")).On(v => v.Id == 1000L),
                    z => z.SetProperty(q => q.Name, v => "+++++").On(u => true),
                    u => u);

                EF.CompileAsyncQuery<PgUsersDbContext, int, User>(
                    (x, i) => x.Users.Upserted(
                        //new[] { new User { Id = 1001L, Name = "V1" }, new User { Id = 1002L, Name = "V2" } }.AsQueryable(),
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
                                INSERT INTO "User" AS u ("Id", "Name")
                                VALUES (1001, 'V1'), (1002, 'V2')
                                ON CONFLICT ("Id") DO UPDATE SET
                                    "Name" = substring(EXCLUDED."Name" || u."Name", 1, 10)
                                WHERE EXCLUDED."Id" = u."Id"
                                RETURNING u."Id", u."Name"
                                """, query.ToQueryString());
            }
        }
    }
}