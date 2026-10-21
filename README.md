![.NET 8.0](https://img.shields.io/badge/dotnet-8.0-blue)
![.NET 9.0](https://img.shields.io/badge/dotnet-9.0-darkgray)
![.NET 10.0](https://img.shields.io/badge/dotnet-10.0-purple)
![.NET 11.0](https://img.shields.io/badge/dotnet-11.0-lightslategray)

# EFCore Returning Extensions

An for Entity Framework Core that injects 
RETURNING\OUTPUT clause, enabling extension methods 
that return affected rows as enumerable queries.

### 🔬 Motivation

Standard EF Core's ExecuteUpdate and ExecuteDelete return only row counts, 
leaving developers to make additional round trips to retrieve affected data. 
This package investigates whether it's possible to:

- Inject RETURNING\OUTPUT clauses into generated SQL while preserving EF Core's semantics

## Features

- 🚀 **Single Round Trip** - Retrieve affected rows without additional SELECT queries
- 🎁 **Old Values** - Retrieve old values for UPDATE
- 🎁 **Old Values** - Retrieve old values for MERGE (SqlServer and PostgreSQL)
- 🎁 **Compiled Query** - Build compiled queries
- 🎁 **Include()** - Join related entities

## Limitations

- ⚠️ **Queryable Composition** - The returned IQueryable<T> should only be used for enumeration
- ⚠️ **RETURNING/OUTPUT Clause Restrictions** - Extension method just build sql query with RETURNING/OUTPUT clause with corresponding restrictions

## 🧪 Demo

### 💪 Traditional approach
```cs
// Update
using var transaction = dbContext.Database.CreateTransaction();

var updatedItems = dbContext.Items
    .Where(x => x.Name.Length < 100)
    .ToList();

updatedItems.ForEach(x => x.Name = x.Name + "_suffix");

dbContext.SaveChanges();
transaction.Commit();

// Delete
using var transaction = dbContext.Database.CreateTransaction();

var query = dbContext.Items
    .Where(x => x.Name.Length < 100);

var deletedItems = query
    .ToList();

query.ExecuteDelete();
transaction.Commit();
```

### ✅ Alternative
```cs
// Configure
...
optionsBuilder.UseSqlServer(connectionString, o => o.UseReturningExtensions());
optionsBuilder.UseNpgsql(connectionString, o => o.UseReturningExtensions());
optionsBuilder.UseSqlite(connectionString, o => o.UseReturningExtensions());
optionsBuilder.UseMySql(connectionString, MariaDbServerVersion.LatestSupportedServerVersion, o => o.UseReturningExtensions());
...

// And use
var updatedItems = dbContext.Items
    .AsNoTracking()
    .Where(x => x.Name.Length < 100)
    .Updated(s => s.SetProperty(p => p.Name, p => p.Name + "_suffix"), x => x)
    .ToList();

var deletedItems = dbContext.Items
    .AsNoTracking()
    .Where(x => x.Name.Length < 100)
    .Deleted(x => x)
    .ToList();
```

## 🎯 Supported .NET Versions

| Provider   | ![.NET 8.0](https://img.shields.io/badge/dotnet-8.0-blue)                                                                                                           | ![.NET 9.0](https://img.shields.io/badge/dotnet-9.0-darkgray)                                                                                                       | ![.NET 10.0](https://img.shields.io/badge/dotnet-10.0-purple)                                                                                                          | ![.NET 11.0](https://img.shields.io/badge/dotnet-11.0-lightslategray)                                                                                                  |
| -----------| ------------------------------------------------------------------------------------------------------------------------------------------------------------------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------| ---------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ---------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| SQL Server | [![NuGet 8.2.6](https://img.shields.io/badge/8.2.6-004880?style=flat-square&logo=nuget)](https://www.nuget.org/packages/EFCore.ReturningExtensions.SqlServer/8.2.6) | [![NuGet 9.2.6](https://img.shields.io/badge/9.2.6-004880?style=flat-square&logo=nuget)](https://www.nuget.org/packages/EFCore.ReturningExtensions.SqlServer/9.2.6) | [![NuGet 10.2.6](https://img.shields.io/badge/10.2.6-004880?style=flat-square&logo=nuget)](https://www.nuget.org/packages/EFCore.ReturningExtensions.SqlServer/10.2.6) | [![NuGet 11.0.2](https://img.shields.io/badge/11.0.2-004880?style=flat-square&logo=nuget)](https://www.nuget.org/packages/EFCore.ReturningExtensions.SqlServer/11.0.2) |
| PostgreSQL | [![NuGet 8.2.6](https://img.shields.io/badge/8.2.6-004880?style=flat-square&logo=nuget)](https://www.nuget.org/packages/EFCore.ReturningExtensions.Npgsql/8.2.6)    | [![NuGet 9.2.6](https://img.shields.io/badge/9.2.6-004880?style=flat-square&logo=nuget)](https://www.nuget.org/packages/EFCore.ReturningExtensions.Npgsql/9.2.6)    | [![NuGet 10.2.6](https://img.shields.io/badge/10.2.6-004880?style=flat-square&logo=nuget)](https://www.nuget.org/packages/EFCore.ReturningExtensions.Npgsql/10.2.6)    | [![NuGet 11.0.2](https://img.shields.io/badge/11.0.2-004880?style=flat-square&logo=nuget)](https://www.nuget.org/packages/EFCore.ReturningExtensions.Npgsql/11.0.2)    |
| SQLite     | [![NuGet 8.2.6](https://img.shields.io/badge/8.2.6-004880?style=flat-square&logo=nuget)](https://www.nuget.org/packages/EFCore.ReturningExtensions.Sqlite/8.2.6)    | [![NuGet 9.2.6](https://img.shields.io/badge/9.2.6-004880?style=flat-square&logo=nuget)](https://www.nuget.org/packages/EFCore.ReturningExtensions.Sqlite/9.2.6)    | [![NuGet 10.2.6](https://img.shields.io/badge/10.2.6-004880?style=flat-square&logo=nuget)](https://www.nuget.org/packages/EFCore.ReturningExtensions.Sqlite/10.2.6)    | [![NuGet 11.0.2](https://img.shields.io/badge/11.0.2-004880?style=flat-square&logo=nuget)](https://www.nuget.org/packages/EFCore.ReturningExtensions.Sqlite/11.0.2)    |
| MySql      | [![NuGet 8.2.6](https://img.shields.io/badge/8.2.6-004880?style=flat-square&logo=nuget)](https://www.nuget.org/packages/EFCore.ReturningExtensions.MySql/8.2.6)     | [![NuGet 9.2.6](https://img.shields.io/badge/9.2.6-004880?style=flat-square&logo=nuget)](https://www.nuget.org/packages/EFCore.ReturningExtensions.MySql/9.2.6)     | [![NuGet 10.2.6](https://img.shields.io/badge/10.2.6-004880?style=flat-square&logo=nuget)](https://www.nuget.org/packages/EFCore.ReturningExtensions.MySql/10.2.6)     | [![NuGet 11.0.2](https://img.shields.io/badge/11.0.2-004880?style=flat-square&logo=nuget)](https://www.nuget.org/packages/EFCore.ReturningExtensions.MySql/11.0.2)     |
