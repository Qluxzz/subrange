using System.Linq.Expressions;
using System.Reflection;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Subranges.EntityFrameworkCore;

// Writes a subrange as its `Value` and reads it through `Parse`, so a stored value
// outside the bounds throws rather than becoming an instance nobody checked.
internal sealed class SubrangeValueConverter<TSubrange, TValue>()
    : ValueConverter<TSubrange, TValue>(ToProvider(), FromProvider())
{
    private static Expression<Func<TSubrange, TValue>> ToProvider()
    {
        var subrange = Expression.Parameter(typeof(TSubrange), "subrange");
        return Expression.Lambda<Func<TSubrange, TValue>>(
            Expression.Property(subrange, "Value"),
            subrange
        );
    }

    // Parse(TValue) isn't on any interface, so it is found by its signature.
    private static Expression<Func<TValue, TSubrange>> FromProvider()
    {
        var parse =
            typeof(TSubrange).GetMethod(
                "Parse",
                BindingFlags.Public | BindingFlags.Static,
                [typeof(TValue)]
            )
            ?? throw new InvalidOperationException(
                $"The subrange type {typeof(TSubrange)} has no generated Parse({typeof(TValue)})."
            );
        var value = Expression.Parameter(typeof(TValue), "value");
        return Expression.Lambda<Func<TValue, TSubrange>>(Expression.Call(parse, value), value);
    }
}
