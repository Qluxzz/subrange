using System.Reflection;
using System.Runtime.CompilerServices;
using Subranges;
using Subranges.EntityFrameworkCore;

// In the namespace of ModelConfigurationBuilder, so the method needs no using.
namespace Microsoft.EntityFrameworkCore;

public static class SubrangeModelConfigurationBuilderExtensions
{
    /// <summary>
    /// Stores every <see cref="SubrangeAttribute{TValue}"/> type that the calling assembly can
    /// reach as the number it holds, with any database provider. Reading a stored value outside
    /// the bounds throws.
    /// </summary>
    /// <remarks>
    /// Call it from <c>ConfigureConventions</c>. Subrange types are found in the calling assembly
    /// and every assembly it references, directly or indirectly, that references Subrange. A type
    /// in an assembly the code never references at compile time isn't found; pass its assembly to
    /// <see cref="AddSubranges(ModelConfigurationBuilder, IEnumerable{Assembly})"/> instead.
    /// Conventions configured after it, and <c>HasConversion</c> on a single property, take
    /// precedence.
    /// </remarks>
    // Not inlined, so GetCallingAssembly sees the application's method rather than this one.
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static ModelConfigurationBuilder AddSubranges(this ModelConfigurationBuilder builder) =>
        builder.AddSubranges(AssembliesReferencingSubrange(Assembly.GetCallingAssembly()));

    /// <summary>
    /// Stores every <see cref="SubrangeAttribute{TValue}"/> type declared in
    /// <paramref name="assemblies"/> as the number it holds, with any database provider. Reading a
    /// stored value outside the bounds throws.
    /// </summary>
    /// <remarks>
    /// Call it from <c>ConfigureConventions</c>. Conventions configured after it, and
    /// <c>HasConversion</c> on a single property, take precedence.
    /// </remarks>
    public static ModelConfigurationBuilder AddSubranges(
        this ModelConfigurationBuilder builder,
        params IEnumerable<Assembly> assemblies
    )
    {
        foreach (var type in assemblies.SelectMany(a => a.GetTypes()))
        {
            var attribute = type.GetCustomAttributes(inherit: false)
                .FirstOrDefault(a =>
                    a.GetType().IsGenericType
                    && a.GetType().GetGenericTypeDefinition() == typeof(SubrangeAttribute<>)
                );
            if (attribute is null)
                continue;

            var valueType = attribute.GetType().GetGenericArguments()[0];
            builder
                .Properties(type)
                .HaveConversion(typeof(SubrangeValueConverter<,>).MakeGenericType(type, valueType));
        }
        return builder;
    }

    private static List<Assembly> AssembliesReferencingSubrange(Assembly root)
    {
        var subrange = typeof(SubrangeAttribute<>).Assembly.GetName().Name;
        var found = new List<Assembly>();
        var visited = new HashSet<string>();
        var pending = new Stack<Assembly>([root]);
        while (pending.TryPop(out var assembly))
        {
            var references = assembly.GetReferencedAssemblies();
            if (references.Any(r => r.Name == subrange))
                found.Add(assembly);

            foreach (var reference in references)
            {
                // The framework never references Subrange, and walking it would load every
                // framework assembly the application doesn't otherwise use.
                if (
                    reference.Name is not { } name
                    || name is "System" or "mscorlib" or "netstandard"
                    || name.StartsWith("System.", StringComparison.Ordinal)
                    || name.StartsWith("Microsoft.", StringComparison.Ordinal)
                    || !visited.Add(name)
                )
                    continue;

                pending.Push(Assembly.Load(reference));
            }
        }
        return found;
    }
}
