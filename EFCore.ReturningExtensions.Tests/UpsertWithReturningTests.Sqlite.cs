using EFCore.ReturningExtensions.Extensions;
using EFCore.ReturningExtensions.Tests.Data;
using Microsoft.EntityFrameworkCore;

namespace EFCore.ReturningExtensions.Tests;

public sealed partial class UpsertWithReturningTests
{
    [TestClass]
    public sealed class Sqlite : UpdateWithReturningTests<SqliteUsersDbContext>
    {
        [TestMethod]
        public void Updated_WhenAndMixed_ReturnUpdateWithReturningClause()
        {
            using var ctx = GetDbContext();

            var query = ctx.Users
                .AsNoTracking()
                .Where(p => p.Name.Length < 100)
                .Join(ctx.Users.Where(p => p.Name.Length < 100 * 100), x => x.Id, x => x.Id, (x, y) => x)
                .Updated(s =>
                        s.SetProperty(p => p.Name, p => (p.Name + "_").Substring(0, 1)),
                    (x, y) => new { y.Id, Name2 = x.Name + "<|" + y.Name });

            // Cannot be rewritten to SQLite (requires OLD."Id", OLD."Name")
            Assert.AreEqual("""
                            UPDATE "User" AS u
                            SET "Name" = substring(u."Name" || '_', 1, 1)
                            FROM (
                                SELECT u0."Id", u0."Name"
                                FROM "User" AS u0
                                WHERE length(u0."Name")::int < 10000
                            ) AS u1
                            WHERE u."Id" = u1."Id" AND length(u."Name")::int < 100
                            RETURNING OLD."Id", u."Name" || '<|' || OLD."Name" AS "Name2"
                            """, query.ToQueryString());
        }

        [TestMethod]
        public void Updated_WhenAndDeletedOnly_ReturnUpdateWithReturningClause()
        {
            using var ctx = GetDbContext();

            var query = ctx.Users
                .AsNoTracking()
                .Where(p => p.Name.Length < 100)
                .Join(ctx.Users.Where(p => p.Name.Length < 100 * 100), x => x.Id, x => x.Id, (x, y) => x)
                .Updated(s =>
                        s.SetProperty(p => p.Name, p => (p.Name + "_").Substring(0, 1)),
                    (x, y) => y);

            // Cannot be rewritten to SQLite (requires OLD."Id", OLD."Name")
            Assert.AreEqual("""
                            UPDATE "User" AS u
                            SET "Name" = substring(u."Name" || '_', 1, 1)
                            FROM (
                                SELECT u0."Id", u0."Name"
                                FROM "User" AS u0
                                WHERE length(u0."Name")::int < 10000
                            ) AS u1
                            WHERE u."Id" = u1."Id" AND length(u."Name")::int < 100
                            RETURNING OLD."Id", OLD."Name"
                            """, query.ToQueryString());
        }

        [TestMethod]
        public void Updated_WhenFallback_ReturnUpdateWithReturningClause()
        {
            using var ctx = GetDbContext();

            var query = ctx.Users
                .AsNoTracking()
                .Where(p => p.Name.Length < 100)
                .Join(ctx.Users.Where(p => p.Name.Length < 100 * 100), x => x.Id, x => x.Id, (x, y) => x)
                .Updated(s =>
                        s.SetProperty(p => p.Name, p => (p.Name + "_").Substring(0, 1)),
                    (x, y) => x);

            // SQLite rewrite (does not involve OLD)
            Assert.AreEqual("""
                            UPDATE "User" AS "u"
                            SET "Name" = substring("u"."Name" || '_', 1, 1)
                            FROM (
                                SELECT "u0"."Id", "u0"."Name"
                                FROM "User" AS "u0"
                                WHERE length("u0"."Name") < 10000
                            ) AS "u1"
                            WHERE "u"."Id" = "u1"."Id" AND length("u"."Name") < 100
                            RETURNING "u"."Id", "u"."Name"
                            """, query.ToQueryString());
        }

        [TestMethod]
        public void Updated_WhenAndParameter_ReturnUpdateWithReturningClause()
        {
            using var ctx = GetDbContext();

            var hundred = 10 * 10;

            var query = ctx.Users
                .AsNoTracking()
                .Where(p => p.Name.Length < hundred)
                .Join(ctx.Users.Where(p => p.Name.Length < 100 * hundred), x => x.Id, x => x.Id, (x, y) => x)
                .Updated(s =>
                        s.SetProperty(p => p.Name, p => (p.Name + "_").Substring(0, 1)),
                    x => x);

            // SQLite rewrite (does not involve OLD)
            Assert.AreEqual("""
                            -- @p='10000'
                            -- @hundred='100'
                            UPDATE "User" AS "u"
                            SET "Name" = substring("u"."Name" || '_', 1, 1)
                            FROM (
                                SELECT "u0"."Id", "u0"."Name"
                                FROM "User" AS "u0"
                                WHERE length("u0"."Name") < @p
                            ) AS "u1"
                            WHERE "u"."Id" = "u1"."Id" AND length("u"."Name") < @hundred
                            RETURNING "u"."Id", "u"."Name"
                            """, query.ToQueryString());
        }

        [TestMethod]
        public void Updated_When_ReturnUpdateWithReturningClause()
        {
            using var ctx = GetDbContext();

            var query = ctx.Users
                .AsNoTracking()
                .Where(p => p.Name.Length < 100)
                .Join(ctx.Users.Where(p => p.Name.Length < 100 * 100), x => x.Id, x => x.Id, (x, y) => x)
                .Updated(s =>
                        s.SetProperty(p => p.Name, p => (p.Name + "_").Substring(0, 1)),
                    x => x);

            // SQLite rewrite (does not involve OLD)
            Assert.AreEqual("""
                            UPDATE "User" AS "u"
                            SET "Name" = substring("u"."Name" || '_', 1, 1)
                            FROM (
                                SELECT "u0"."Id", "u0"."Name"
                                FROM "User" AS "u0"
                                WHERE length("u0"."Name") < 10000
                            ) AS "u1"
                            WHERE "u"."Id" = "u1"."Id" AND length("u"."Name") < 100
                            RETURNING "u"."Id", "u"."Name"
                            """, query.ToQueryString());
        }

        [TestMethod]
        public void Updated_WhenInclude_ReturnUpdateWithOutputClause()
        {
            using var ctx = GetDbContext();

            var query = ctx.Accounts
                .AsNoTracking()
                .Include(x => x.Type)
                .ThenInclude(x => x.SubType)
                .Where(p => p.Name.Length < 100 && p.Type.TypeName.Length < 1000 && p.Type.SubType.StName.Length < 10000)
                .Updated(s =>
                        s.SetProperty(p => p.Name, p => (p.Name + "_").Substring(0, 1)),
                    x => new { x.Id, Name = x.Name + "_" });

            // SQLite rewrite (does not involve OLD; JOIN syntax adapted to SQLite)
            Assert.AreEqual("""
                            UPDATE "Account" AS "a"
                            SET "Name" = substring("a"."Name" || '_', 1, 1)
                            FROM "AccountType" AS "a0"
                            INNER JOIN "AccountSubType" AS "a1" ON "a0"."SubTypeId" = "a1"."Id"
                            WHERE "a"."TypeId" = "a0"."Id" AND length("a"."Name") < 100 AND length("a0"."TypeName") < 1000 AND length("a1"."StName") < 10000
                            RETURNING "a"."Id", "a"."Name", "a"."TypeId", "a0"."Id", "a0"."SubTypeId", "a0"."TypeName", "a1"."Id", "a1"."StName"
                            """, query.ToQueryString());
        }

        [TestMethod]
        public void Updated_WhenRepeatedValues_ReturnUpdateWithOutputClause()
        {
            using var ctx = GetDbContext();

            var query = ctx.Users
                .AsNoTracking()
                .Where(p => p.Name.Length < 100)
                .Join(ctx.Users.Where(p => p.Name.Length < 100 * 100), x => x.Id, x => x.Id, (x, y) => x)
                .Updated(s =>
                        s.SetProperty(p => p.Name, p => (p.Name + "_").Substring(0, 1)),
                    (x, y) => new
                    {
                        x.Id,
                        Name = x.Name + "_" + y.Name,
                        Name2 = y.Name + "_" + x.Name,
                        Name3 = x.Name + "_" + y.Name,
                        Name4 = y.Name + "_" + x.Name,
                    });

            // Cannot be rewritten to SQLite (requires OLD."Name")
            Assert.AreEqual("""
                            UPDATE "User" AS u
                            SET "Name" = substring(u."Name" || '_', 1, 1)
                            FROM (
                                SELECT u0."Id", u0."Name"
                                FROM "User" AS u0
                                WHERE length(u0."Name")::int < 10000
                            ) AS u1
                            WHERE u."Id" = u1."Id" AND length(u."Name")::int < 100
                            RETURNING u."Id", u."Name" || '_' || OLD."Name" AS "Name", OLD."Name" || '_' || u."Name" AS "Name2", u."Name" || '_' || OLD."Name" AS "Name3", OLD."Name" || '_' || u."Name" AS "Name4"
                            """, query.ToQueryString());
        }
    }
}