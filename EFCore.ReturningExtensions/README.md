# EF Core Returning Extensions

## Features

- �� **Single Round Trip** - Retrieve affected rows without additional SELECT queries
- �� **Old Values** - Retrieve old values for UPDATE
- �� **Old Values** - Retrieve old values for MERGE (SqlServer and PostgreSQL)
- �� **Compiled Query** - Build compiled queries
- �� **Include()** - Join related entities

## Installation

### .NET CLI
```bash
dotnet add package EFCore.ReturningExtensions
dotnet add package EFCore.ReturningExtensions.SqlServer
```

## Usage

### Configure
```csharp
public class ItemsDbContext(DbContextOptions<ItemsDbContext> options) : DbContext(options)
{
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.UseSqlServer(connectionString, o =>
        {
            o.UseReturningExtensions();
        });
    }
}
```

### Update
To get updated
```csharp
var updatedItems = dbContext.Items
    .AsNoTracking()
    .Where(x => x.Name.Length < 100)
    .Updated(s => s.SetProperty(p => p.Name, p => p.Name + "_suffix"), x => x)
    .ToList();
```

### Delete
```csharp
var deletedItems = dbContext.Items
    .AsNoTracking()
    .Where(x => x.Name.Length < 100)
    .Deleted(x => x)
    .ToList();
```
