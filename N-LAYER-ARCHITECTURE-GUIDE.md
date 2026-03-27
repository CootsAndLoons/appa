# N-Layer Architecture Setup Guide for ASP.NET Core Razor Pages

This guide walks you through setting up a proper n-layer architecture with Entity Framework Core and scaffolding CRUD operations.

## Table of Contents

1. [Project Structure](#project-structure)
2. [Understanding N-Layer Architecture](#understanding-n-layer-architecture)
3. [Setting Up the Layers](#setting-up-the-layers)
4. [Creating Your DbContext](#creating-your-dbcontext)
5. [Configuring the Application](#configuring-the-application)
6. [Scaffolding CRUD Operations](#scaffolding-crud-operations)
7. [Common Issues and Solutions](#common-issues-and-solutions)

---

## Project Structure

A typical n-layer architecture consists of 4 layers:

```
YourProject/
├── YourProject.Domain/          # Domain/Entity Layer
│   └── YourEntity.cs
├── YourProject.DAL/             # Data Access Layer
│   └── YourDbContext.cs
├── YourProject.BLL/             # Business Logic Layer
│   └── YourService.cs
└── YourProject/                 # Presentation Layer (Razor Pages)
    ├── Pages/
    ├── Program.cs
    └── appsettings.json
```

---

## Understanding N-Layer Architecture

### Layer Responsibilities

1. **Domain Layer** (`YourProject.Domain`)
   - Contains entity/model classes
   - Pure POCOs (Plain Old CLR Objects)
   - No dependencies on other layers
   - Example: `Student`, `Course`, `Example`

2. **Data Access Layer** (`YourProject.DAL`)
   - Contains DbContext
   - Handles database operations
   - References: Domain layer only

3. **Business Logic Layer** (`YourProject.BLL`)
   - Contains business rules and services
   - References: DAL and Domain layers

4. **Presentation Layer** (`YourProject`)
   - Razor Pages, Controllers, Views
   - References: BLL layer (and DAL for DI registration)

### Correct Dependency Flow

```
Presentation → BLL → DAL → Domain
```

**IMPORTANT:** Dependencies should only flow in one direction (top to bottom). The Domain layer should have NO references to other projects.

---

## Setting Up the Layers

### Step 1: Create the Project Structure

```bash
# Create solution
dotnet new sln -n YourProject

# Create Domain layer (Class Library)
dotnet new classlib -n YourProject.Domain
dotnet sln add YourProject.Domain/YourProject.Domain.csproj

# Create Data Access Layer (Class Library)
dotnet new classlib -n YourProject.DAL
dotnet sln add YourProject.DAL/YourProject.DAL.csproj

# Create Business Logic Layer (Class Library)
dotnet new classlib -n YourProject.BLL
dotnet sln add YourProject.BLL/YourProject.BLL.csproj

# Create Presentation Layer (Razor Pages)
dotnet new webapp -n YourProject
dotnet sln add YourProject/YourProject.csproj
```

### Step 2: Set Up Project References

```bash
# DAL references Domain
dotnet add YourProject.DAL/YourProject.DAL.csproj reference YourProject.Domain/YourProject.Domain.csproj

# BLL references DAL and Domain
dotnet add YourProject.BLL/YourProject.BLL.csproj reference YourProject.DAL/YourProject.DAL.csproj
dotnet add YourProject.BLL/YourProject.BLL.csproj reference YourProject.Domain/YourProject.Domain.csproj

# Presentation references BLL and DAL (DAL only for DI registration)
dotnet add YourProject/YourProject.csproj reference YourProject.BLL/YourProject.BLL.csproj
dotnet add YourProject/YourProject.csproj reference YourProject.DAL/YourProject.DAL.csproj
```

### Step 3: Install Required NuGet Packages

#### For DAL Layer:
```bash
cd YourProject.DAL
dotnet add package Microsoft.EntityFrameworkCore
dotnet add package Npgsql.EntityFrameworkCore.PostgreSQL  # For PostgreSQL
# OR
dotnet add package Microsoft.EntityFrameworkCore.SqlServer  # For SQL Server
```

#### For Presentation Layer:
```bash
cd YourProject
dotnet add package Microsoft.EntityFrameworkCore.Tools
dotnet add package Npgsql.EntityFrameworkCore.PostgreSQL  # For PostgreSQL
dotnet add package Microsoft.VisualStudio.Web.CodeGeneration.Design  # For scaffolding
dotnet add package Microsoft.EntityFrameworkCore.SqlServer  # Required by scaffolding tool
```

#### Install Scaffolding Tool Globally:
```bash
dotnet tool install -g dotnet-aspnet-codegenerator
```

---

## Creating Your DbContext

### Step 1: Create Entity Classes in Domain Layer

**File:** `YourProject.Domain/Example.cs`

```csharp
using System;
using System.Collections.Generic;

namespace YourProject.Domain;

public class Example
{
    public int Id { get; set; }
    public string Title { get; set; } = null!;
    public string Description { get; set; } = null!;
}
```

### Step 2: Create DbContext in DAL Layer

**File:** `YourProject.DAL/YourDbContext.cs`

```csharp
using System;
using Microsoft.EntityFrameworkCore;
using YourProject.Domain;

namespace YourProject.DAL;

public class YourDbContext : DbContext
{
    public YourDbContext(DbContextOptions<YourDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Example> Examples { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Example>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Title).HasMaxLength(100).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(255).IsRequired();
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
```

**IMPORTANT NOTES:**

1. ✅ **Correct constructor parameter:** `DbContextOptions<YourDbContext>`
2. ❌ **WRONG:** `DbContext<YourDbContext>` (this will cause errors!)
3. ✅ **Add `using YourProject.Domain;`** to reference your entities
4. ❌ **Don't hardcode connection strings** in `OnConfiguring` method
5. ✅ **Use dependency injection** to pass connection string from `appsettings.json`

---

## Configuring the Application

### Step 1: Add Connection String to appsettings.json

**File:** `YourProject/appsettings.json`

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*",
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=YourDatabase;Username=youruser;Password=yourpassword"
  }
}
```

**Database-Specific Connection Strings:**

#### PostgreSQL:
```json
"DefaultConnection": "Host=localhost;Port=5432;Database=YourDatabase;Username=youruser;Password=yourpassword"
```

#### SQL Server:
```json
"DefaultConnection": "Server=localhost;Database=YourDatabase;User Id=youruser;Password=yourpassword;TrustServerCertificate=True"
```

#### SQLite:
```json
"DefaultConnection": "Data Source=yourdatabase.db"
```

### Step 2: Register DbContext in Program.cs

**File:** `YourProject/Program.cs`

```csharp
using YourProject.DAL;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Register DbContext with Dependency Injection
builder.Services.AddDbContext<YourDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));
    // For SQL Server: options.UseSqlServer(...)
    // For SQLite: options.UseSqlite(...)

// Add services to the container
builder.Services.AddRazorPages();

var app = builder.Build();

// Configure the HTTP request pipeline
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthorization();
app.MapStaticAssets();
app.MapRazorPages().WithStaticAssets();

app.Run();
```

### Step 3: Create and Apply Migrations

```bash
# Navigate to the presentation layer
cd YourProject

# Create initial migration
dotnet ef migrations add InitialCreate --project ../YourProject.DAL

# Apply migration to database
dotnet ef database update
```

---

## Scaffolding CRUD Operations

### Basic Scaffolding Command

```bash
cd YourProject

dotnet aspnet-codegenerator razorpage \
    -m YourEntityName \
    -dc YourDbContext \
    -udl \
    -outDir Pages/YourEntityName \
    --referenceScriptLibraries
```

### Command Parameters Explained

- `-m YourEntityName` - The model/entity class to scaffold
- `-dc YourDbContext` - Your DbContext class name
- `-udl` - Use the default layout page
- `-outDir Pages/FolderName` - Output directory for generated pages
- `--referenceScriptLibraries` - Include jQuery validation scripts

### Example

```bash
dotnet aspnet-codegenerator razorpage \
    -m Example \
    -dc YourDbContext \
    -udl \
    -outDir Pages/Examples \
    --referenceScriptLibraries
```

### What Gets Generated

The scaffolding creates 5 pages with their corresponding PageModels:

1. **Index.cshtml** - List all records
2. **Create.cshtml** - Create new record
3. **Edit.cshtml** - Edit existing record
4. **Details.cshtml** - View record details
5. **Delete.cshtml** - Delete record confirmation

### Accessing Your Scaffolded Pages

After scaffolding, navigate to:
```
https://localhost:5001/Examples
```

---

## Common Issues and Solutions

### Issue 1: "Could not load file or assembly 'Microsoft.DotNet.Scaffolding.Shared'"

**Solution:** Install the code generation package:
```bash
dotnet add YourProject/YourProject.csproj package Microsoft.VisualStudio.Web.CodeGeneration.Design
```

### Issue 2: "To scaffold, install the following Entity Framework core packages: Microsoft.EntityFrameworkCore.SqlServer"

**Solution:** The scaffolding tool requires the SQL Server package even if you're using PostgreSQL:
```bash
dotnet add YourProject/YourProject.csproj package Microsoft.EntityFrameworkCore.SqlServer
```

### Issue 3: DbContext Constructor Error

**Wrong:**
```csharp
public YourDbContext(DbContext<YourDbContext> options) : base(options)
```

**Correct:**
```csharp
public YourDbContext(DbContextOptions<YourDbContext> options) : base(options)
```

### Issue 4: "The type or namespace name 'YourEntity' could not be found"

**Solution:** Make sure:
1. DAL project references Domain project
2. You have `using YourProject.Domain;` at the top of your DbContext file
3. Run `dotnet build` to ensure all projects compile

### Issue 5: Connection String Not Found

**Wrong key in appsettings.json:**
```json
"ConnectionString": {  // Missing 's'
```

**Correct:**
```json
"ConnectionStrings": {  // Plural!
```

### Issue 6: DbContext Not in DAL Layer

**Wrong Location:**
```
YourProject.Domain/
    └── YourDbContext.cs  ❌ DbContext should NOT be in Domain!
```

**Correct Location:**
```
YourProject.DAL/
    └── YourDbContext.cs  ✅ DbContext belongs in DAL!
```

**Why?** The Domain layer should contain only pure entity classes with no dependencies. DbContext is a data access concern and depends on Entity Framework, so it belongs in the DAL layer.

---

## Best Practices

### 1. Keep Domain Layer Pure
- No dependencies on other projects
- No Entity Framework attributes
- Just plain C# classes (POCOs)

### 2. Use Configuration in DAL
Instead of attributes in Domain entities, use Fluent API in DbContext:

```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    modelBuilder.Entity<Example>(entity =>
    {
        entity.HasKey(e => e.Id);
        entity.Property(e => e.Title).HasMaxLength(100);
        // More configuration...
    });
}
```

### 3. Never Hardcode Connection Strings
Always use `appsettings.json` and dependency injection.

### 4. Use Repository Pattern (Optional but Recommended)
Create repositories in BLL to abstract data access:

```csharp
// YourProject.BLL/IExampleRepository.cs
public interface IExampleRepository
{
    Task<List<Example>> GetAllAsync();
    Task<Example?> GetByIdAsync(int id);
    Task CreateAsync(Example example);
    Task UpdateAsync(Example example);
    Task DeleteAsync(int id);
}
```

### 5. Add Services to BLL
Keep business logic out of Razor Pages:

```csharp
// YourProject.BLL/ExampleService.cs
public class ExampleService : IExampleService
{
    private readonly YourDbContext _context;
    
    public ExampleService(YourDbContext context)
    {
        _context = context;
    }
    
    public async Task<bool> ValidateAndCreateAsync(Example example)
    {
        // Business logic here
        if (string.IsNullOrWhiteSpace(example.Title))
            return false;
            
        _context.Examples.Add(example);
        await _context.SaveChangesAsync();
        return true;
    }
}
```

---

## Quick Reference Commands

```bash
# Create new migration
dotnet ef migrations add MigrationName --project YourProject.DAL

# Update database
dotnet ef database update

# Remove last migration (if not applied)
dotnet ef migrations remove --project YourProject.DAL

# Scaffold CRUD pages
dotnet aspnet-codegenerator razorpage -m EntityName -dc DbContextName -udl -outDir Pages/EntityName --referenceScriptLibraries

# Remove project reference
dotnet remove YourProject.DAL/YourProject.DAL.csproj reference YourProject.BLL/YourProject.BLL.csproj

# Add project reference
dotnet add YourProject.DAL/YourProject.DAL.csproj reference YourProject.Domain/YourProject.Domain.csproj

# Check PostgreSQL password (macOS/Linux)
echo $PGPASSWORD
cat ~/.pgpass

# Build entire solution
dotnet build

# Run application
dotnet run --project YourProject
```

---

## Summary Checklist

Before scaffolding CRUD operations, ensure:

- [ ] All 4 layers created (Domain, DAL, BLL, Presentation)
- [ ] Project references set up correctly (Domain ← DAL ← BLL ← Presentation)
- [ ] Entity classes in Domain layer with correct namespace
- [ ] DbContext in DAL layer with correct constructor
- [ ] DAL references Domain
- [ ] EF Core packages installed in DAL and Presentation
- [ ] Connection string in `appsettings.json` (plural: ConnectionStrings)
- [ ] DbContext registered in `Program.cs`
- [ ] `Microsoft.VisualStudio.Web.CodeGeneration.Design` package installed
- [ ] `Microsoft.EntityFrameworkCore.SqlServer` package installed (for scaffolding)
- [ ] `dotnet-aspnet-codegenerator` tool installed globally

---

## Additional Resources

- [Official ASP.NET Core Documentation](https://docs.microsoft.com/aspnet/core)
- [Entity Framework Core Documentation](https://docs.microsoft.com/ef/core)
- [Scaffolding in ASP.NET Core](https://docs.microsoft.com/aspnet/core/fundamentals/tools/dotnet-aspnet-codegenerator)
- [N-Layer Architecture Pattern](https://docs.microsoft.com/dotnet/architecture/modern-web-apps-azure/common-web-application-architectures)

---

**Created:** March 27, 2026  
**Last Updated:** March 27, 2026
