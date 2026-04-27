using System.Linq.Expressions;
using EFCore.ReturningExtensions.Extensions;
using EFCore.ReturningExtensions.Tests.Data;
using Microsoft.EntityFrameworkCore;

namespace EFCore.ReturningExtensions.Tests
{
    public sealed partial class MergeWithReturningTests
    {
        [TestClass]
        public sealed class SqlServer : MergeWithReturningTests<SqlUsersDbContext>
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
                                DECLARE @__p_0 int = 2;

                                MERGE INTO [User] AS [u]
                                USING ( 
                                    SELECT TOP(@__p_0) [u].[Id], [u].[Name] AS [Args]
                                    FROM [User] AS [u]
                                    WHERE CAST(LEN([u].[Name]) AS int) < 10000
                                    ORDER BY [u].[Id]) AS [src_u] 
                                ON [u].[Id] = [src_u].[Id]

                                WHEN MATCHED AND [src_u].[Id] = [u].[Id] THEN 
                                UPDATE SET 
                                [u].[Name] = SUBSTRING([src_u].[Args] + [u].[Name], 0 + 1, 10)

                                WHEN NOT MATCHED BY TARGET AND [src_u].[Id] = CAST(1000 AS bigint) THEN 
                                INSERT ([Name]) VALUES ([Args] + N'_') 

                                WHEN NOT MATCHED BY SOURCE AND [u].[Id] <= CAST(10000 AS bigint) THEN 
                                UPDATE SET 
                                [u].[Name] = SUBSTRING([u].[Name] + N'+', 0 + 1, 10)

                                OUTPUT [INSERTED].[Id], [DELETED].[Name] AS [FArgs], [INSERTED].[Name] AS [TArgs], [INSERTED].[Name];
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
                                DECLARE @__p_0 int = 2;

                                MERGE INTO [User] AS [u]
                                USING ( 
                                    SELECT TOP(@__p_0) [u].[Id], [u].[Name] AS [Args]
                                    FROM [User] AS [u]
                                    WHERE CAST(LEN([u].[Name]) AS int) < 10000
                                    ORDER BY [u].[Id]) AS [src_u] 
                                ON [u].[Id] = [src_u].[Id]

                                WHEN MATCHED AND [src_u].[Id] = [u].[Id] THEN 
                                UPDATE SET 
                                [u].[Name] = SUBSTRING([src_u].[Args] + [u].[Name], 0 + 1, 10)

                                WHEN NOT MATCHED BY TARGET AND [src_u].[Id] = CAST(1000 AS bigint) THEN 
                                INSERT ([Name]) VALUES ([Args] + N'_') 

                                WHEN NOT MATCHED BY SOURCE AND [u].[Id] = CAST(1000 AS bigint) THEN 
                                UPDATE SET 
                                [u].[Name] = SUBSTRING([u].[Name] + N'+', 0 + 1, 10)

                                OUTPUT [INSERTED].[Id], [INSERTED].[Name];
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
                                DECLARE @__p_0 int = 2;

                                MERGE INTO [User] AS [u]
                                USING ( 
                                    SELECT TOP(@__p_0) [u].[Id], [u].[Name] AS [Args]
                                    FROM [User] AS [u]
                                    WHERE CAST(LEN([u].[Name]) AS int) < 10000
                                    ORDER BY [u].[Id]) AS [src_u] 
                                ON [u].[Id] = [src_u].[Id]

                                WHEN MATCHED AND [src_u].[Id] = [u].[Id] THEN 
                                UPDATE SET 
                                [u].[Name] = SUBSTRING([src_u].[Args] + [u].[Name], 0 + 1, 10)

                                WHEN NOT MATCHED BY TARGET AND [src_u].[Id] = CAST(1000 AS bigint) THEN 
                                INSERT ([Name]) VALUES ([Args] + N'_') 

                                WHEN NOT MATCHED BY SOURCE AND [u].[Id] <= CAST(10000 AS bigint) THEN 
                                UPDATE SET 
                                [u].[Name] = SUBSTRING([u].[Name] + N'+', 0 + 1, 10)

                                OUTPUT [DELETED].[Id], [DELETED].[Name];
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
                    (u, v) => new { u.Id, FArgs = v.Name, TArgs = u.Name, u.Name });

                // Assert
                Assert.AreEqual("""
                                MERGE INTO [User] AS [u]
                                USING ( 
                                    VALUES (CAST(1001 AS bigint), N'V1'), (CAST(1002 AS bigint), N'V2')) AS [src_u] ([Id], [Args])
                                ON [u].[Id] = [src_u].[Id]

                                WHEN MATCHED AND [src_u].[Id] = [u].[Id] THEN 
                                UPDATE SET 
                                [u].[Name] = SUBSTRING([src_u].[Args] + [u].[Name], 0 + 1, 10)

                                WHEN NOT MATCHED BY TARGET AND [src_u].[Id] <= CAST(1000 AS bigint) THEN 
                                INSERT ([Name]) VALUES ([Args] + N'_') 

                                WHEN NOT MATCHED BY SOURCE AND [u].[Id] <= CAST(10000 AS bigint) THEN 
                                UPDATE SET 
                                [u].[Name] = SUBSTRING([u].[Name] + N'+', 0 + 1, 10)

                                OUTPUT [INSERTED].[Id], [DELETED].[Name] AS [FArgs], [INSERTED].[Name] AS [TArgs], [INSERTED].[Name];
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
                                MERGE INTO [User] AS [u]
                                USING ( 
                                    VALUES (CAST(1001 AS bigint), N'V1'), (CAST(1002 AS bigint), N'V2')) AS [src_u] ([Id], [Args])
                                ON [u].[Id] = [src_u].[Id]

                                WHEN MATCHED AND [src_u].[Id] = [u].[Id] THEN 
                                UPDATE SET 
                                [u].[Name] = SUBSTRING([src_u].[Args] + [u].[Name], 0 + 1, 10)

                                WHEN NOT MATCHED BY TARGET AND [src_u].[Id] = CAST(1000 AS bigint) THEN 
                                INSERT ([Name]) VALUES ([Args] + N'_') 

                                WHEN NOT MATCHED BY SOURCE AND [u].[Id] <= CAST(10000 AS bigint) THEN 
                                UPDATE SET 
                                [u].[Name] = SUBSTRING([u].[Name] + N'+', 0 + 1, 10)

                                OUTPUT [INSERTED].[Id], [INSERTED].[Name];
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
                                MERGE INTO [User] AS [u]
                                USING ( 
                                    VALUES (CAST(1001 AS bigint), N'V1'), (CAST(1002 AS bigint), N'V2')) AS [src_u] ([Id], [Args])
                                ON [u].[Id] = [src_u].[Id]

                                WHEN MATCHED AND [src_u].[Id] = [u].[Id] THEN 
                                UPDATE SET 
                                [u].[Name] = SUBSTRING([src_u].[Args] + [u].[Name], 0 + 1, 10)

                                WHEN NOT MATCHED BY TARGET AND [src_u].[Id] < CAST(100 AS bigint) THEN 
                                INSERT ([Name]) VALUES ([Args] + N'_') 

                                WHEN NOT MATCHED BY SOURCE AND [u].[Id] <= CAST(10000 AS bigint) THEN 
                                UPDATE SET 
                                [u].[Name] = SUBSTRING([u].[Name] + N'+', 0 + 1, 10)

                                OUTPUT [DELETED].[Id], [DELETED].[Name];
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
                                DECLARE @__p_0 int = 2;

                                MERGE INTO [User] AS [u]
                                USING ( 
                                    SELECT TOP(@__p_0) [u].[Id], [u].[Name] AS [Args]
                                    FROM [User] AS [u]
                                    WHERE CAST(LEN([u].[Name]) AS int) < 10000
                                    ORDER BY [u].[Id]) AS [src_u] 
                                ON [u].[Id] = [src_u].[Id]

                                WHEN MATCHED AND [src_u].[Id] = [u].[Id] THEN 
                                UPDATE SET 
                                [u].[Name] = SUBSTRING([src_u].[Args] + [u].[Name], 0 + 1, 10)

                                WHEN NOT MATCHED BY TARGET AND [src_u].[Id] = CAST(1000 AS bigint) THEN 
                                INSERT ([Name]) VALUES ([Args] + N'_') 

                                WHEN NOT MATCHED BY SOURCE AND [u].[Id] <= CAST(10000 AS bigint) THEN 
                                UPDATE SET 
                                [u].[Name] = SUBSTRING([u].[Name] + N'+', 0 + 1, 10)

                                OUTPUT [INSERTED].[Id], [INSERTED].[Name] AS [Args], [INSERTED].[Name];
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
                                DECLARE @__p_0 int = 2;

                                MERGE INTO [User] AS [u]
                                USING ( 
                                    SELECT TOP(@__p_0) [u].[Id], [u].[Name] AS [Args]
                                    FROM [User] AS [u]
                                    WHERE CAST(LEN([u].[Name]) AS int) < 10000
                                    ORDER BY [u].[Id]) AS [src_u] 
                                ON [u].[Id] = [src_u].[Id]

                                WHEN MATCHED AND [src_u].[Id] = [u].[Id] THEN 
                                UPDATE SET 
                                [u].[Name] = SUBSTRING([src_u].[Args] + [u].[Name], 0 + 1, 10)

                                WHEN NOT MATCHED BY TARGET AND [src_u].[Id] = CAST(1000 AS bigint) THEN 
                                INSERT ([Name]) VALUES ([Args] + N'_') 

                                WHEN NOT MATCHED BY SOURCE AND [u].[Id] = CAST(1000 AS bigint) THEN 
                                UPDATE SET 
                                [u].[Name] = SUBSTRING([u].[Name] + N'+', 0 + 1, 10)

                                OUTPUT [INSERTED].[Id], [INSERTED].[Name];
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
                                DECLARE @__p_0 int = 2;

                                MERGE INTO [User] AS [u]
                                USING ( 
                                    SELECT TOP(@__p_0) [u].[Id], [u].[Name] AS [Args]
                                    FROM [User] AS [u]
                                    WHERE CAST(LEN([u].[Name]) AS int) < 10000
                                    ORDER BY [u].[Id]) AS [src_u] 
                                ON [u].[Id] = [src_u].[Id]

                                WHEN MATCHED AND [src_u].[Id] = [u].[Id] THEN 
                                UPDATE SET 
                                [u].[Name] = SUBSTRING([src_u].[Args], 0 + 1, 10)

                                WHEN NOT MATCHED BY TARGET AND [src_u].[Id] = CAST(1000 AS bigint) THEN 
                                INSERT ([Name]) VALUES ([Args] + N'_') 

                                WHEN NOT MATCHED BY SOURCE AND [u].[Id] = CAST(1000 AS bigint) THEN 
                                UPDATE SET 
                                [u].[Name] = SUBSTRING([u].[Name] + N'+', 0 + 1, 10)

                                OUTPUT [INSERTED].[Id], [INSERTED].[Name];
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
                                DECLARE @__p_0 int = 2;
                                
                                MERGE INTO [User] AS [u]
                                USING ( 
                                    SELECT TOP(@__p_0) [u].[Id], [u].[Name] AS [Args]
                                    FROM [User] AS [u]
                                    WHERE CAST(LEN([u].[Name]) AS int) < 10000
                                    ORDER BY [u].[Id]) AS [src_u] 
                                ON [u].[Id] = [src_u].[Id]
                                
                                WHEN MATCHED AND [src_u].[Id] = [u].[Id] THEN 
                                UPDATE SET 
                                [u].[Name] = SUBSTRING([u].[Name], 0 + 1, 10)
                                
                                WHEN NOT MATCHED BY TARGET AND [src_u].[Id] = CAST(1000 AS bigint) THEN 
                                INSERT ([Name]) VALUES ([Args] + N'_') 
                                
                                WHEN NOT MATCHED BY SOURCE AND [u].[Id] = CAST(1000 AS bigint) THEN 
                                UPDATE SET 
                                [u].[Name] = SUBSTRING([u].[Name] + N'+', 0 + 1, 10)
                                
                                OUTPUT [INSERTED].[Id], [INSERTED].[Name];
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
                                DECLARE @__p_0 int = 2;
                                
                                MERGE INTO [User] AS [u]
                                USING ( 
                                    SELECT TOP(@__p_0) [u].[Id], [u].[Name] AS [Args]
                                    FROM [User] AS [u]
                                    WHERE CAST(LEN([u].[Name]) AS int) < 10000
                                    ORDER BY [u].[Id]) AS [src_u] 
                                ON [u].[Id] = [src_u].[Id]
                                
                                WHEN MATCHED AND 1 = 1 THEN 
                                UPDATE SET 
                                [u].[Name] = N'args'
                                
                                WHEN NOT MATCHED BY TARGET AND [src_u].[Id] = CAST(1000 AS bigint) THEN 
                                INSERT ([Name]) VALUES ([Args] + N'_') 
                                
                                WHEN NOT MATCHED BY SOURCE AND [u].[Id] = CAST(1000 AS bigint) THEN 
                                UPDATE SET 
                                [u].[Name] = SUBSTRING([u].[Name] + N'+', 0 + 1, 10)
                                
                                OUTPUT [INSERTED].[Id], [INSERTED].[Name];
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
                                DECLARE @__p_0 int = 2;
                                
                                MERGE INTO [User] AS [u]
                                USING ( 
                                    SELECT TOP(@__p_0) [u].[Id], [u].[Name] AS [Args]
                                    FROM [User] AS [u]
                                    WHERE CAST(LEN([u].[Name]) AS int) < 10000
                                    ORDER BY [u].[Id]) AS [src_u] 
                                ON [u].[Id] = [src_u].[Id]
                                
                                WHEN MATCHED AND [src_u].[Id] = [u].[Id] THEN 
                                UPDATE SET 
                                [u].[Name] = SUBSTRING([src_u].[Args] + [u].[Name], 0 + 1, 10)
                                
                                WHEN NOT MATCHED BY TARGET AND 1 = 1 THEN 
                                INSERT ([Name]) VALUES (N'_') 
                                
                                WHEN NOT MATCHED BY SOURCE AND [u].[Id] = CAST(1000 AS bigint) THEN 
                                UPDATE SET 
                                [u].[Name] = SUBSTRING([u].[Name] + N'+', 0 + 1, 10)
                                
                                OUTPUT [INSERTED].[Id], [INSERTED].[Name];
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
                                DECLARE @__p_0 int = 2;
                                
                                MERGE INTO [User] AS [u]
                                USING ( 
                                    SELECT TOP(@__p_0) [u].[Id], [u].[Name] AS [Args]
                                    FROM [User] AS [u]
                                    WHERE CAST(LEN([u].[Name]) AS int) < 10000
                                    ORDER BY [u].[Id]) AS [src_u] 
                                ON [u].[Id] = [src_u].[Id]
                                
                                WHEN MATCHED AND [src_u].[Id] = [u].[Id] THEN 
                                UPDATE SET 
                                [u].[Name] = SUBSTRING([src_u].[Args] + [u].[Name], 0 + 1, 10)
                                
                                WHEN NOT MATCHED BY TARGET AND [src_u].[Id] = CAST(1000 AS bigint) THEN 
                                INSERT ([Name]) VALUES ([Args] + N'_') 
                                
                                WHEN NOT MATCHED BY SOURCE AND 1 = 1 THEN 
                                UPDATE SET 
                                [u].[Name] = N'+++++'
                                
                                OUTPUT [INSERTED].[Id], [INSERTED].[Name];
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
                                MERGE INTO [User] AS [u]
                                USING ( 
                                    VALUES (CAST(1001 AS bigint), N'V1'), (CAST(1002 AS bigint), N'V2')) AS [src_u] ([Id], [Args])
                                ON [u].[Id] = [src_u].[Id]
                                
                                WHEN MATCHED AND [src_u].[Id] = [u].[Id] THEN 
                                UPDATE SET 
                                [u].[Name] = SUBSTRING([src_u].[Args] + [u].[Name], 0 + 1, 10)
                                
                                WHEN NOT MATCHED BY TARGET AND [src_u].[Id] <= CAST(1000 AS bigint) THEN 
                                INSERT ([Name]) VALUES ([Args] + N'_') 
                                
                                WHEN NOT MATCHED BY SOURCE AND [u].[Id] <= CAST(10000 AS bigint) THEN 
                                UPDATE SET 
                                [u].[Name] = SUBSTRING([u].[Name] + N'+', 0 + 1, 10)
                                
                                OUTPUT [INSERTED].[Id], [INSERTED].[Name] AS [TArgs], [INSERTED].[Name];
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
                                MERGE INTO [User] AS [u]
                                USING ( 
                                    VALUES (CAST(1001 AS bigint), N'V1'), (CAST(1002 AS bigint), N'V2')) AS [src_u] ([Id], [Args])
                                ON [u].[Id] = [src_u].[Id]

                                WHEN MATCHED AND [src_u].[Id] = [u].[Id] THEN 
                                UPDATE SET 
                                [u].[Name] = SUBSTRING([src_u].[Args] + [u].[Name], 0 + 1, 10)

                                WHEN NOT MATCHED BY TARGET AND [src_u].[Id] = CAST(1000 AS bigint) THEN 
                                INSERT ([Name]) VALUES ([Args] + N'_') 

                                WHEN NOT MATCHED BY SOURCE AND [u].[Id] <= CAST(10000 AS bigint) THEN 
                                UPDATE SET 
                                [u].[Name] = SUBSTRING([u].[Name] + N'+', 0 + 1, 10)

                                OUTPUT [INSERTED].[Id], [INSERTED].[Name];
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
                                MERGE INTO [User] AS [u]
                                USING ( 
                                    VALUES (CAST(1001 AS bigint), N'V1'), (CAST(1002 AS bigint), N'V2')) AS [src_u] ([Id], [Args])
                                ON [u].[Id] = [src_u].[Id]

                                WHEN MATCHED AND [src_u].[Id] = [u].[Id] THEN 
                                UPDATE SET 
                                [u].[Name] = SUBSTRING([src_u].[Args], 0 + 1, 10)

                                WHEN NOT MATCHED BY TARGET AND [src_u].[Id] = CAST(1000 AS bigint) THEN 
                                INSERT ([Name]) VALUES ([Args] + N'_') 

                                WHEN NOT MATCHED BY SOURCE AND [u].[Id] = CAST(1000 AS bigint) THEN 
                                UPDATE SET 
                                [u].[Name] = SUBSTRING([u].[Name] + N'+', 0 + 1, 10)

                                OUTPUT [INSERTED].[Id], [INSERTED].[Name];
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
                                MERGE INTO [User] AS [u]
                                USING ( 
                                    VALUES (CAST(1001 AS bigint), N'V1'), (CAST(1002 AS bigint), N'V2')) AS [src_u] ([Id], [Args])
                                ON [u].[Id] = [src_u].[Id]
                                
                                WHEN MATCHED AND [src_u].[Id] = [u].[Id] THEN 
                                UPDATE SET 
                                [u].[Name] = SUBSTRING([u].[Name], 0 + 1, 10)
                                
                                WHEN NOT MATCHED BY TARGET AND [src_u].[Id] = CAST(1000 AS bigint) THEN 
                                INSERT ([Name]) VALUES ([Args] + N'_') 
                                
                                WHEN NOT MATCHED BY SOURCE AND [u].[Id] = CAST(1000 AS bigint) THEN 
                                UPDATE SET 
                                [u].[Name] = SUBSTRING([u].[Name] + N'+', 0 + 1, 10)
                                
                                OUTPUT [INSERTED].[Id], [INSERTED].[Name];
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
                                MERGE INTO [User] AS [u]
                                USING ( 
                                    VALUES (CAST(1001 AS bigint), N'V1'), (CAST(1002 AS bigint), N'V2')) AS [src_u] ([Id], [Args])
                                ON [u].[Id] = [src_u].[Id]
                                
                                WHEN MATCHED AND 1 = 1 THEN 
                                UPDATE SET 
                                [u].[Name] = N'args'
                                
                                WHEN NOT MATCHED BY TARGET AND [src_u].[Id] = CAST(1000 AS bigint) THEN 
                                INSERT ([Name]) VALUES ([Args] + N'_') 
                                
                                WHEN NOT MATCHED BY SOURCE AND [u].[Id] = CAST(1000 AS bigint) THEN 
                                UPDATE SET 
                                [u].[Name] = SUBSTRING([u].[Name] + N'+', 0 + 1, 10)
                                
                                OUTPUT [INSERTED].[Id], [INSERTED].[Name];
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
                                MERGE INTO [User] AS [u]
                                USING ( 
                                    VALUES (CAST(1001 AS bigint), N'V1'), (CAST(1002 AS bigint), N'V2')) AS [src_u] ([Id], [Args])
                                ON [u].[Id] = [src_u].[Id]
                                
                                WHEN MATCHED AND [src_u].[Id] = [u].[Id] THEN 
                                UPDATE SET 
                                [u].[Name] = SUBSTRING([src_u].[Args] + [u].[Name], 0 + 1, 10)
                                
                                WHEN NOT MATCHED BY TARGET AND 1 = 1 THEN 
                                INSERT ([Name]) VALUES (N'_') 
                                
                                WHEN NOT MATCHED BY SOURCE AND [u].[Id] = CAST(1000 AS bigint) THEN 
                                UPDATE SET 
                                [u].[Name] = SUBSTRING([u].[Name] + N'+', 0 + 1, 10)
                                
                                OUTPUT [INSERTED].[Id], [INSERTED].[Name];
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
                                MERGE INTO [User] AS [u]
                                USING ( 
                                    VALUES (CAST(1001 AS bigint), N'V1'), (CAST(1002 AS bigint), N'V2')) AS [src_u] ([Id], [Args])
                                ON [u].[Id] = [src_u].[Id]
                                
                                WHEN MATCHED AND [src_u].[Id] = [u].[Id] THEN 
                                UPDATE SET 
                                [u].[Name] = SUBSTRING([src_u].[Args] + [u].[Name], 0 + 1, 10)
                                
                                WHEN NOT MATCHED BY TARGET AND [src_u].[Id] = CAST(1000 AS bigint) THEN 
                                INSERT ([Name]) VALUES ([Args] + N'_') 
                                
                                WHEN NOT MATCHED BY SOURCE AND 1 = 1 THEN 
                                UPDATE SET 
                                [u].[Name] = N'+++++'
                                
                                OUTPUT [INSERTED].[Id], [INSERTED].[Name];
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
                    z => z.SetProperty(q => q.Name, v => "+++++").On(u => true == true!),
                    u => u);

                EF.CompileAsyncQuery<SqlUsersDbContext, int, User>(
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
                                MERGE INTO [User] AS [u]
                                USING ( 
                                    VALUES (CAST(1001 AS bigint), N'V1'), (CAST(1002 AS bigint), N'V2')) AS [src_u] ([Id], [Args])
                                ON [u].[Id] = [src_u].[Id]

                                WHEN MATCHED AND [src_u].[Id] = [u].[Id] THEN 
                                UPDATE SET 
                                [u].[Name] = SUBSTRING([src_u].[Args] + [u].[Name], 0 + 1, 10)

                                WHEN NOT MATCHED BY TARGET AND [src_u].[Id] = CAST(1000 AS bigint) THEN 
                                INSERT ([Name]) VALUES ([Args] + N'_') 

                                WHEN NOT MATCHED BY SOURCE AND 1 = 1 THEN 
                                UPDATE SET 
                                [u].[Name] = N'+++++'

                                OUTPUT [INSERTED].[Id], [INSERTED].[Name];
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
                                DECLARE @__p_0 int = 2;

                                MERGE INTO [User] AS [u]
                                USING ( 
                                    SELECT TOP(@__p_0) [u].[Id], [u].[Name] AS [Args]
                                    FROM [User] AS [u]
                                    WHERE CAST(LEN([u].[Name]) AS int) < 10000
                                    ORDER BY [u].[Id]) AS [src_u] 
                                ON [u].[Id] = [src_u].[Id]

                                WHEN MATCHED AND [src_u].[Id] = [u].[Id] THEN 
                                UPDATE SET 
                                [u].[Name] = SUBSTRING([src_u].[Args] + [u].[Name], 0 + 1, 10)

                                WHEN NOT MATCHED BY TARGET AND [src_u].[Id] = CAST(1000 AS bigint) THEN 
                                INSERT ([Name]) VALUES ([Args] + N'_') 

                                WHEN NOT MATCHED BY SOURCE AND [u].[Id] <= CAST(10000 AS bigint) THEN 
                                UPDATE SET 
                                [u].[Name] = SUBSTRING([u].[Name] + N'+', 0 + 1, 10)

                                OUTPUT $action AS [Action], [INSERTED].[Id], [DELETED].[Name] AS [FArgs], SUBSTRING($action, 0 + 1, 1) AS [Action3], [INSERTED].[Name] AS [TArgs], [INSERTED].[Name], $action + N'1' AS [Action2];
                                """, query.ToQueryString());
            }
        }
    }
}