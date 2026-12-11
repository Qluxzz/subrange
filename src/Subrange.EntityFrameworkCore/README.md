# Subrange.EntityFrameworkCore

[![NuGet](https://img.shields.io/nuget/v/Subrange.EntityFrameworkCore.svg)](https://www.nuget.org/packages/Subrange.EntityFrameworkCore)

Stores [Subrange](https://www.nuget.org/packages/Subrange) types in Entity Framework Core as the numbers they hold, with any database provider.

```bash
dotnet add package Subrange.EntityFrameworkCore
```

```csharp
protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
    configurationBuilder.AddSubranges();
```

A property of a type like `[Subrange<byte>(1, 7)] Key` is then a column of the provider's type for `byte`, and can be used in queries like any other value. Subrange types are found in the assembly that calls `AddSubranges` and in every assembly it references, directly or indirectly, so there's nothing to register per type. A type in an assembly your code never references at compile time isn't found; pass its assembly instead, as in `AddSubranges(typeof(PageSize).Assembly)`. A conversion you configure yourself, after `AddSubranges` or with `HasConversion` on a property, takes precedence.

Reading a stored value outside the bounds throws, rather than giving you a value nobody checked. Use a database check constraint if you want such values rejected when they are written by something other than your application.
