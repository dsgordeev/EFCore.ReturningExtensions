using EFCore.ReturningExtensions.Extensions;
using EFCore.ReturningExtensions.Tests.Data;
using Microsoft.EntityFrameworkCore;

namespace EFCore.ReturningExtensions.Tests;

public sealed partial class UpsertWithReturningTests
{
    [TestClass]
    public sealed class Sql : UpdateWithReturningTests<SqlUsersDbContext>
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

            Assert.AreEqual("""
                            UPDATE [u]
                            SET [u].[Name] = SUBSTRING([u].[Name] + N'_', 1, 1)
                            FROM [User] AS [u]
                            INNER JOIN (
                                SELECT [u0].[Id], [u0].[Name]
                                FROM [User] AS [u0]
                                WHERE LEN([u0].[Name]) < 10000
                            ) AS [u1] ON [u].[Id] = [u1].[Id]
                            WHERE LEN([u].[Name]) < 100
                            OUTPUT DELETED.[Id], INSERTED.[Name] + N'<|' + DELETED.[Name] AS [Name2]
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

            Assert.AreEqual("""
                            UPDATE [u]
                            SET [u].[Name] = SUBSTRING([u].[Name] + N'_', 1, 1)
                            FROM [User] AS [u]
                            INNER JOIN (
                                SELECT [u0].[Id], [u0].[Name]
                                FROM [User] AS [u0]
                                WHERE LEN([u0].[Name]) < 10000
                            ) AS [u1] ON [u].[Id] = [u1].[Id]
                            WHERE LEN([u].[Name]) < 100
                            OUTPUT DELETED.[Id], DELETED.[Name]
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

            Assert.AreEqual("""
                            UPDATE [u]
                            SET [u].[Name] = SUBSTRING([u].[Name] + N'_', 1, 1)
                            FROM [User] AS [u]
                            INNER JOIN (
                                SELECT [u0].[Id], [u0].[Name]
                                FROM [User] AS [u0]
                                WHERE LEN([u0].[Name]) < 10000
                            ) AS [u1] ON [u].[Id] = [u1].[Id]
                            WHERE LEN([u].[Name]) < 100
                            OUTPUT INSERTED.[Id], INSERTED.[Name]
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

            Assert.AreEqual("""
                            -- @p='10000'
                            -- @hundred='100'
                            UPDATE [u]
                            SET [u].[Name] = SUBSTRING([u].[Name] + N'_', 1, 1)
                            FROM [User] AS [u]
                            INNER JOIN (
                                SELECT [u0].[Id], [u0].[Name]
                                FROM [User] AS [u0]
                                WHERE LEN([u0].[Name]) < @p
                            ) AS [u1] ON [u].[Id] = [u1].[Id]
                            WHERE LEN([u].[Name]) < @hundred
                            OUTPUT INSERTED.[Id], INSERTED.[Name]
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

            Assert.AreEqual("""
                            UPDATE [u]
                            SET [u].[Name] = SUBSTRING([u].[Name] + N'_', 1, 1)
                            FROM [User] AS [u]
                            INNER JOIN (
                                SELECT [u0].[Id], [u0].[Name]
                                FROM [User] AS [u0]
                                WHERE LEN([u0].[Name]) < 10000
                            ) AS [u1] ON [u].[Id] = [u1].[Id]
                            WHERE LEN([u].[Name]) < 100
                            OUTPUT INSERTED.[Id], INSERTED.[Name]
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

            Assert.AreEqual("""
                            UPDATE [a]
                            SET [a].[Name] = SUBSTRING([a].[Name] + N'_', 1, 1)
                            FROM [Account] AS [a]
                            INNER JOIN [AccountType] AS [a0] ON [a].[TypeId] = [a0].[Id]
                            INNER JOIN [AccountSubType] AS [a1] ON [a0].[SubTypeId] = [a1].[Id]
                            WHERE LEN([a].[Name]) < 100 AND LEN([a0].[TypeName]) < 1000 AND LEN([a1].[StName]) < 10000
                            OUTPUT INSERTED.[Id], INSERTED.[Name], INSERTED.[TypeId], INSERTED.[Id], INSERTED.[SubTypeId], INSERTED.[TypeName], INSERTED.[Id], INSERTED.[StName]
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

            Assert.AreEqual("""
                            UPDATE [u]
                            SET [u].[Name] = SUBSTRING([u].[Name] + N'_', 1, 1)
                            FROM [User] AS [u]
                            INNER JOIN (
                                SELECT [u0].[Id], [u0].[Name]
                                FROM [User] AS [u0]
                                WHERE LEN([u0].[Name]) < 10000
                            ) AS [u1] ON [u].[Id] = [u1].[Id]
                            WHERE LEN([u].[Name]) < 100
                            OUTPUT INSERTED.[Id], INSERTED.[Name] + N'_' + DELETED.[Name] AS [Name], DELETED.[Name] + N'_' + INSERTED.[Name] AS [Name2], INSERTED.[Name] + N'_' + DELETED.[Name] AS [Name3], DELETED.[Name] + N'_' + INSERTED.[Name] AS [Name4]
                            """, query.ToQueryString());
        }
    }
}