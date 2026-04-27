# EF Core Returning Extensions

## Features

- 🚀 **Single Round Trip** - Retrieve affected rows without additional SELECT queries
- 🎁 **Old Values** - Retrieve old values for UPDATE and MERGE
- 🎁 **Compiled Query** - Build compiled queries
- 🎁 **Include()** - Join related entities

## Installation

### .NET CLI
```bash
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
or to get previous values
```csharp
var previousItems = dbContext.Items
    .AsNoTracking()
    .Where(x => x.Name.Length < 100)
    .Updated(s => s.SetProperty(p => p.Name, p => p.Name + "_suffix"), (x, y) => y)
    .ToList();
```
or to get mixed values
```csharp
var itemChanges = dbContext.Items
    .AsNoTracking()
    .Where(x => x.Name.Length < 100)
    .Updated(s => s.SetProperty(p => p.Name, p => p.Name + "_suffix"), (x, y) => new { Change = y.Name + "|>" + x.Name  })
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

### Merge
```csharp
var mergedItems = dbContext.Items
    .AsNoTracking()
    .Where(x => x.Name.Length < 100)
    .Merged(//*
            ctx.Tasks.Where(x => x.Args.Length < 10000).Select(x => new { x.Id, Name = x.Args }).OrderBy(x => x.Id).Take(2).AsEnumerable().AsQueryable(),
            /*/
            new[] { new { Id = 1001L, Name = "V1" }, new { Id = 1002L, Name = "V2" } }.AsQueryable(),
            //*/
            x => x.Id,
            source => source.Id,
            x => x.SetProperty(y => y.Args, (source, v) => source.Name + v.Args),
            (source, v) => source.Id == v.Id,
            x => x.SetProperty(y => y.Args, source => source.Name + "_"),
            x => true,
            x => x.SetProperty(y => y.Args, v => v.Args + "+"),
            source => true,
            (x, y) => new
            {
                x.Id,
                FromArgs = y.Args + "",
                ToArgs = x.Args,
                x.Results
            }
     )   
    .ToList();
```
