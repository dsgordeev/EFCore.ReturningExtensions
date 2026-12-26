using EFCore.ReturningExtensions.Extensions;
using EFCore.ReturningExtensions.Tests.Data;
using Microsoft.EntityFrameworkCore;

namespace EFCore.ReturningExtensions.Tests
{
    public sealed partial class UpsertWithReturningTests
    {
        [TestClass]
        public sealed class MySql : UpsertWithReturningTests<MySqlUsersDbContext>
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
                    z => z.SetProperty(q => q.Name, (u, v) => (u.Name + v.Name).Substring(0, 10))
                        .On((u, v) => u.Id == v.Id),
                    z => z.SetProperty(q => q.Name, u => (u.Name + "_")).On(v => v.Id == 1000L),
                    z => z.SetProperty(q => q.Name, v => (v.Name + "+").Substring(0, 10)).On(u => u.Id <= 10000L),
                    (u, v) => new { u.Id, FName = v.Name, TName = u.Name, Name = u.Name });

                // Assert
                Assert.AreEqual("""
                                
                                INSERT INTO `User` (`Id`, `Name`)
                                SELECT `u0`.`Id`, `u0`.`Name`
                                FROM `User` AS `u0`
                                WHERE CHAR_LENGTH(`u0`.`Name`) < 10000
                                ORDER BY `u0`.`Id`
                                LIMIT 2
                                ON DUPLICATE KEY UPDATE
                                    `Name` = IF(`Id``v`.`Id`, `Name``v`.`Name`, `Name`)
                                RETURNING `Id`, `Name`, `Name`, `Name`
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
                    z => z.SetProperty(q => q.Name, (u, v) => (u.Name + v.Name).Substring(0, 10))
                        .On((u, v) => u.Id == v.Id),
                    z => z.SetProperty(q => q.Name, u => (u.Name + "_")).On(v => v.Id == 1000L),
                    z => z.SetProperty(q => q.Name, v => (v.Name + "+").Substring(0, 10)).On(u => u.Id == 1000L),
                    (u, v) => u);

                // Assert
                Assert.AreEqual("""
                                
                                INSERT INTO `User` (`Id`, `Name`)
                                SELECT `u0`.`Id`, `u0`.`Name`
                                FROM `User` AS `u0`
                                WHERE CHAR_LENGTH(`u0`.`Name`) < 10000
                                ORDER BY `u0`.`Id`
                                LIMIT 2
                                ON DUPLICATE KEY UPDATE
                                    `Name` = IF(`Id``v`.`Id`, `Name``v`.`Name`, `Name`)
                                RETURNING `Id`, `Name`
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
                    z => z.SetProperty(q => q.Name, (u, v) => (u.Name + v.Name).Substring(0, 10))
                        .On((u, v) => u.Id == v.Id),
                    z => z.SetProperty(q => q.Name, u => (u.Name + "_")).On(v => v.Id == 1000L),
                    z => z.SetProperty(q => q.Name, v => (v.Name + "+").Substring(0, 10)).On(u => u.Id <= 10000L),
                    (u, v) => v);

                // Assert
                Assert.AreEqual("""
                                
                                INSERT INTO `User` (`Id`, `Name`)
                                SELECT `a`.`Id`, `a`.`Name`
                                FROM `Account` AS `a`
                                WHERE CHAR_LENGTH(`a`.`Name`) < 10000
                                ORDER BY `a`.`Id`
                                LIMIT 2
                                ON DUPLICATE KEY UPDATE
                                    `Name` = IF(`Id``v`.`Id`, `Name``v`.`Name`, `Name`)
                                RETURNING `Id`, `Name`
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
                    z => z.SetProperty(q => q.Name, (u, v) => (u.Name + v.Name).Substring(0, 10))
                        .On((u, v) => u.Id == v.Id),
                    z => z.SetProperty(q => q.Name, u => (u.Name + "_")).On(v => v.Id <= 1000L),
                    z => z.SetProperty(q => q.Name, v => (v.Name + "+").Substring(0, 10)).On(u => u.Id <= 10000L),
                    (u, v) => new { u.Id, FName = v.Name + u.Name, TName = u.Name, Name = u.Name });

                // Assert
                Assert.AreEqual("""
                                INSERT INTO `User` (`Id`, `Name`)
                                SELECT 1001 AS `Id`, 'V1' AS `Name` UNION ALL VALUES (1002, 'V2')
                                ON DUPLICATE KEY UPDATE
                                    `Name` = IF(`Id``v`.`Id`, `Name``v`.`Name`, `Name`)
                                RETURNING `Id`, `Name``Name`, `Name`, `Name`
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
                    z => z.SetProperty(q => q.Name, (u, v) => (u.Name + v.Name).Substring(0, 10))
                        .On((u, v) => u.Id == v.Id),
                    z => z.SetProperty(q => q.Name, u => (u.Name + "_")).On(v => v.Id == 1000L),
                    z => z.SetProperty(q => q.Name, v => (v.Name + "+").Substring(0, 10)).On(u => u.Id <= 10000L),
                    (u, v) => u);

                // Assert
                Assert.AreEqual("""
                                INSERT INTO `User` (`Id`, `Name`)
                                SELECT 1001 AS `Id`, 'V1' AS `Name` UNION ALL VALUES (1002, 'V2')
                                ON DUPLICATE KEY UPDATE
                                    `Name` = IF(`Id``v`.`Id`, `Name``v`.`Name`, `Name`)
                                RETURNING `Id`, `Name`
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
                    z => z.SetProperty(q => q.Name, (u, v) => (u.Name + v.Name).Substring(0, 10))
                        .On((u, v) => u.Id == v.Id),
                    z => z.SetProperty(q => q.Name, u => (u.Name + "_")).On(v => v.Id < 100L),
                    z => z.SetProperty(q => q.Name, v => (v.Name + "+").Substring(0, 10)).On(u => u.Id <= 10000L),
                    (u, v) => v);

                // Assert
                Assert.AreEqual("""
                                INSERT INTO `User` (`Id`, `Name`)
                                SELECT 1001 AS `Id`, 'V1' AS `Name` UNION ALL VALUES (1002, 'V2')
                                ON DUPLICATE KEY UPDATE
                                    `Name` = IF(`Id``v`.`Id`, `Name``v`.`Name`, `Name`)
                                RETURNING `Id`, `Name`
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
                    z => z.SetProperty(q => q.Name, (u, v) => (u.Name + v.Name).Substring(0, 10))
                        .On((u, v) => u.Id == v.Id),
                    z => z.SetProperty(q => q.Name, u => (u.Name + "_")).On(v => v.Id == 1000L),
                    z => z.SetProperty(q => q.Name, v => (v.Name + "+").Substring(0, 10)).On(u => u.Id <= 10000L),
                    u => new { u.Id, Name = u.Name });

                // Assert
                Assert.AreEqual("""
                                
                                INSERT INTO `User` (`Id`, `Name`)
                                SELECT `u0`.`Id`, `u0`.`Name`
                                FROM `User` AS `u0`
                                WHERE CHAR_LENGTH(`u0`.`Name`) < 10000
                                ORDER BY `u0`.`Id`
                                LIMIT 2
                                ON DUPLICATE KEY UPDATE
                                    `Name` = IF(`Id``v`.`Id`, `Name``v`.`Name`, `Name`)
                                RETURNING `Id`, `Name`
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
                    z => z.SetProperty(q => q.Name, (u, v) => (u.Name + v.Name).Substring(0, 10))
                        .On((u, v) => u.Id == v.Id),
                    z => z.SetProperty(q => q.Name, u => (u.Name + "_")).On(v => v.Id == 1000L),
                    z => z.SetProperty(q => q.Name, v => (v.Name + "+").Substring(0, 10)).On(u => u.Id == 1000L),
                    u => u);

                // Assert
                Assert.AreEqual("""
                                
                                INSERT INTO `User` (`Id`, `Name`)
                                SELECT `u0`.`Id`, `u0`.`Name`
                                FROM `User` AS `u0`
                                WHERE CHAR_LENGTH(`u0`.`Name`) < 10000
                                ORDER BY `u0`.`Id`
                                LIMIT 2
                                ON DUPLICATE KEY UPDATE
                                    `Name` = IF(`Id``v`.`Id`, `Name``v`.`Name`, `Name`)
                                RETURNING `Id`, `Name`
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
                                
                                INSERT INTO `User` (`Id`, `Name`)
                                SELECT `u0`.`Id`, `u0`.`Name`
                                FROM `User` AS `u0`
                                WHERE CHAR_LENGTH(`u0`.`Name`) < 10000
                                ORDER BY `u0`.`Id`
                                LIMIT 2
                                ON DUPLICATE KEY UPDATE
                                    `Name` = IF(`Id``v`.`Id`, `Name`, `Name`)
                                RETURNING `Id`, `Name`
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
                                
                                INSERT INTO `User` (`Id`, `Name`)
                                SELECT `u0`.`Id`, `u0`.`Name`
                                FROM `User` AS `u0`
                                WHERE CHAR_LENGTH(`u0`.`Name`) < 10000
                                ORDER BY `u0`.`Id`
                                LIMIT 2
                                ON DUPLICATE KEY UPDATE
                                    `Name` = IF(`Id``v`.`Id`, `v`.`Name`, `Name`)
                                RETURNING `Id`, `Name`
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
                                
                                INSERT INTO `User` (`Id`, `Name`)
                                SELECT `u0`.`Id`, `u0`.`Name`
                                FROM `User` AS `u0`
                                WHERE CHAR_LENGTH(`u0`.`Name`) < 10000
                                ORDER BY `u0`.`Id`
                                LIMIT 2
                                ON DUPLICATE KEY UPDATE
                                    `Name` = IF(, , `Name`)
                                RETURNING `Id`, `Name`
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
                    z => z.SetProperty(q => q.Name, (u, v) => (u.Name + v.Name).Substring(0, 10))
                        .On((u, v) => u.Id == v.Id),
                    z => z.SetProperty(q => q.Name, u => "_").On(v => true),
                    z => z.SetProperty(q => q.Name, v => (v.Name + "+").Substring(0, 10)).On(u => u.Id == 1000L),
                    u => u);

                // Assert
                Assert.AreEqual("""
                                
                                INSERT INTO `User` (`Id`, `Name`)
                                SELECT `u0`.`Id`, `u0`.`Name`
                                FROM `User` AS `u0`
                                WHERE CHAR_LENGTH(`u0`.`Name`) < 10000
                                ORDER BY `u0`.`Id`
                                LIMIT 2
                                ON DUPLICATE KEY UPDATE
                                    `Name` = IF(`Id``v`.`Id`, `Name``v`.`Name`, `Name`)
                                RETURNING `Id`, `Name`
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
                    z => z.SetProperty(q => q.Name, (u, v) => (u.Name + v.Name).Substring(0, 10))
                        .On((u, v) => u.Id == v.Id),
                    z => z.SetProperty(q => q.Name, u => (u.Name + "_")).On(v => v.Id == 1000L),
                    z => z.SetProperty(q => q.Name, v => "+++++").On(u => true),
                    u => u);

                // Assert
                Assert.AreEqual("""
                                
                                INSERT INTO `User` (`Id`, `Name`)
                                SELECT `u0`.`Id`, `u0`.`Name`
                                FROM `User` AS `u0`
                                WHERE CHAR_LENGTH(`u0`.`Name`) < 10000
                                ORDER BY `u0`.`Id`
                                LIMIT 2
                                ON DUPLICATE KEY UPDATE
                                    `Name` = IF(`Id``v`.`Id`, `Name``v`.`Name`, `Name`)
                                RETURNING `Id`, `Name`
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
                    z => z.SetProperty(q => q.Name, (u, v) => (u.Name + v.Name).Substring(0, 10))
                        .On((u, v) => u.Id == v.Id),
                    z => z.SetProperty(q => q.Name, u => (u.Name + "_")).On(v => v.Id <= 1000L),
                    z => z.SetProperty(q => q.Name, v => (v.Name + "+").Substring(0, 10)).On(u => u.Id <= 10000L),
                    u => new { u.Id, TName = u.Name, Name = u.Name });

                // Assert
                Assert.AreEqual("""
                                INSERT INTO `User` (`Id`, `Name`)
                                SELECT 1001 AS `Id`, 'V1' AS `Name` UNION ALL VALUES (1002, 'V2')
                                ON DUPLICATE KEY UPDATE
                                    `Name` = IF(`Id``v`.`Id`, `Name``v`.`Name`, `Name`)
                                RETURNING `Id`, `Name`, `Name`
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
                    z => z.SetProperty(q => q.Name, (u, v) => (u.Name + v.Name).Substring(0, 10))
                        .On((u, v) => u.Id == v.Id),
                    z => z.SetProperty(q => q.Name, u => (u.Name + "_")).On(v => v.Id == 1000L),
                    z => z.SetProperty(q => q.Name, v => (v.Name + "+").Substring(0, 10)).On(u => u.Id <= 10000L),
                    u => u);

                // Assert
                Assert.AreEqual("""
                                INSERT INTO `User` (`Id`, `Name`)
                                SELECT 1001 AS `Id`, 'V1' AS `Name` UNION ALL VALUES (1002, 'V2')
                                ON DUPLICATE KEY UPDATE
                                    `Name` = IF(`Id``v`.`Id`, `Name``v`.`Name`, `Name`)
                                RETURNING `Id`, `Name`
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
                                INSERT INTO `User` (`Id`, `Name`)
                                SELECT 1001 AS `Id`, 'V1' AS `Name` UNION ALL VALUES (1002, 'V2')
                                ON DUPLICATE KEY UPDATE
                                    `Name` = IF(`Id``v`.`Id`, `Name`, `Name`)
                                RETURNING `Id`, `Name`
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
                                INSERT INTO `User` (`Id`, `Name`)
                                SELECT 1001 AS `Id`, 'V1' AS `Name` UNION ALL VALUES (1002, 'V2')
                                ON DUPLICATE KEY UPDATE
                                    `Name` = IF(`Id``v`.`Id`, `v`.`Name`, `Name`)
                                RETURNING `Id`, `Name`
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
                                INSERT INTO `User` (`Id`, `Name`)
                                SELECT 1001 AS `Id`, 'V1' AS `Name` UNION ALL VALUES (1002, 'V2')
                                ON DUPLICATE KEY UPDATE
                                    `Name` = IF(, , `Name`)
                                RETURNING `Id`, `Name`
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
                    z => z.SetProperty(q => q.Name, (u, v) => (u.Name + v.Name).Substring(0, 10))
                        .On((u, v) => u.Id == v.Id),
                    z => z.SetProperty(q => q.Name, u => "_").On(v => true),
                    z => z.SetProperty(q => q.Name, v => (v.Name + "+").Substring(0, 10)).On(u => u.Id == 1000L),
                    u => u);

                // Assert
                Assert.AreEqual("""
                                INSERT INTO `User` (`Id`, `Name`)
                                SELECT 1001 AS `Id`, 'V1' AS `Name` UNION ALL VALUES (1002, 'V2')
                                ON DUPLICATE KEY UPDATE
                                    `Name` = IF(`Id``v`.`Id`, `Name``v`.`Name`, `Name`)
                                RETURNING `Id`, `Name`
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
                    z => z.SetProperty(q => q.Name, (u, v) => (u.Name + v.Name).Substring(0, 10))
                        .On((u, v) => u.Id == v.Id),
                    z => z.SetProperty(q => q.Name, u => (u.Name + "_")).On(v => v.Id == 1000L),
                    z => z.SetProperty(q => q.Name, v => "+++++").On(u => true),
                    u => u);

                // Assert
                Assert.AreEqual("""
                                INSERT INTO `User` (`Id`, `Name`)
                                SELECT 1001 AS `Id`, 'V1' AS `Name` UNION ALL VALUES (1002, 'V2')
                                ON DUPLICATE KEY UPDATE
                                    `Name` = IF(`Id``v`.`Id`, `Name``v`.`Name`, `Name`)
                                RETURNING `Id`, `Name`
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
                    z => z.SetProperty(q => q.Name, (u, v) => (u.Name + v.Name).Substring(0, 10))
                        .On((u, v) => u.Id == v.Id),
                    z => z.SetProperty(q => q.Name, u => (u.Name + "_")).On(v => v.Id == 1000L),
                    z => z.SetProperty(q => q.Name, v => "+++++").On(u => true),
                    u => u);

                EF.CompileAsyncQuery<MySqlUsersDbContext, int, User>((x, i) => x.Users.Upserted(
                        //new[] { new User { Id = 1001L, Name = "V1" }, new User { Id = 1002L, Name = "V2" } }.AsQueryable(),
                        x.Users.AsQueryable(),
                        u => u.Id,
                        v => v.Id,
                        z => z.SetProperty(q => q.Name, (u, v) => (u.Name + v.Name).Substring(0, 10))
                            .On((u, v) => u.Id == v.Id),
                        z => z.SetProperty(q => q.Name, u => (u.Name + "_")).On(v => v.Id == 1002L),
                        z => z.SetProperty(q => q.Name, v => "+++++").On(u => true == true!),
                        u => u).AsQueryable()
                )(ctx, 1);

                // Assert
                Assert.AreEqual("""
                                INSERT INTO `User` (`Id`, `Name`)
                                SELECT 1001 AS `Id`, 'V1' AS `Name` UNION ALL VALUES (1002, 'V2')
                                ON DUPLICATE KEY UPDATE
                                    `Name` = IF(`Id``v`.`Id`, `Name``v`.`Name`, `Name`)
                                RETURNING `Id`, `Name`
                                """, query.ToQueryString());
            }
        }
    }
}