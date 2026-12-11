# Subrange

[![NuGet](https://img.shields.io/nuget/v/Subrange.svg)](https://www.nuget.org/packages/Subrange)

A number type that only holds values within its bounds. A value outside them is rejected, never clamped. Check a number once where it enters your application, and no code after that has to remember its bounds.

```bash
dotnet add package Subrange
```

```csharp
using Subranges;

[Subrange(1, 100)]
public sealed partial record PageSize;

var pageSize = PageSize.Parse(50);           // pageSize.Value is 50
var valid = PageSize.TryParse(500, out _);   // false
PageSize.Parse(500);                         // throws ArgumentOutOfRangeException
```

`Parse` and `TryParse` also take any other number type, and accept it only if it is exactly a value within the bounds. A wider number is never wrapped or clamped, and a fraction is never rounded:

```csharp
PageSize.TryParse(50L, out var size);         // true, from a long
PageSize.TryParse(4_294_967_346L, out _);     // false, not wrapped to 50
PageSize.TryParse(50.5, out _);               // false, not rounded
```

Bounds are inclusive. `[Subrange(min, max)]` holds an `int`; for any other built-in number type, name it: `[Subrange<long>(0, 10_000_000_000)]`, `[Subrange<decimal>(0.01, 1000)]`, or `ushort`, `float`, `double` and so on. The type is never inferred from the bounds, so changing the bounds never changes the type of `Value`. The generated constructor is private, so parsing is the only way to get a value. Each type gets `Value`, `Min`, `Max`, `Parse` and `TryParse` for numbers and text, and a JSON converter that reads and writes a plain number.

There is no implicit conversion to the underlying number; you read it through `Value`. Leaving the safety of a bounded type should be visible where it happens. With an implicit conversion, a call like `Fetch(pageSize)` would look the same whether `Fetch` takes a `PageSize` or a plain `int`, so you couldn't tell from the call whether the bounds still travel with the value without looking up the method being called:

```csharp
Fetch(pageSize);          // the bounds go with the value
FetchRaw(pageSize.Value); // a plain int from here on
```

## ASP.NET Core

Route, query and JSON body values bind without any registration, and a value outside the bounds is a 400 before the handler runs:

```csharp
app.MapGet("/items", (PageSize pageSize) => pageSize.Value); // ?pageSize=500 is a 400
```

## Configuration

Options classes bind subrange values from configuration without any registration. A value outside the bounds fails to bind, with an `InvalidOperationException` naming the configuration key:

```csharp
public sealed class PagingOptions
{
    public PageSize? DefaultPageSize { get; set; } // "Paging:DefaultPageSize": "500" fails to bind
}

builder.Services.Configure<PagingOptions>(builder.Configuration.GetSection("Paging"));
```

In a list or dictionary, an out-of-range value is left out rather than failing. This is how the configuration binder treats every element it can't convert, whatever its type: `"abc"` in a `List<int>` is skipped the same way.

## OpenAPI

[Subrange.Swashbuckle](https://www.nuget.org/packages/Subrange.Swashbuckle) documents every subrange type in Swashbuckle's OpenAPI schemas, with its bounds.

## Entity Framework Core

[Subrange.EntityFrameworkCore](https://www.nuget.org/packages/Subrange.EntityFrameworkCore) stores every subrange type as the number it holds, and rejects stored values outside the bounds when reading.
