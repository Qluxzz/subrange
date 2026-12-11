using System.Numerics;

namespace Subranges;

/// <summary>
/// Turns a <c>sealed partial record</c> into a subrange of <see cref="int"/>: a whole number that
/// is always within <paramref name="min"/> and <paramref name="max"/> (inclusive). The only way to
/// create one is parsing, and a value outside the bounds is rejected, never clamped. Use
/// <see cref="SubrangeAttribute{TValue}"/> for any other number type.
/// </summary>
/// <remarks>
/// Bounds that aren't whole numbers within <see cref="int"/> are a build error.
/// </remarks>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public class SubrangeAttribute(double min, double max) : Attribute
{
    public double Min { get; } = min;

    public double Max { get; } = max;

    /// <summary>The number type the subrange holds.</summary>
    public virtual Type ValueType => typeof(int);
}

/// <summary>
/// Turns a <c>sealed partial record</c> into a subrange of <typeparamref name="TValue"/>: a number
/// that is always within <paramref name="min"/> and <paramref name="max"/> (inclusive). The only
/// way to create one is parsing, and a value outside the bounds is rejected, never clamped.
/// <typeparamref name="TValue"/> can be any built-in number type except <c>char</c>,
/// <c>Int128</c>, <c>Half</c> and <c>nint</c>.
/// </summary>
/// <remarks>
/// Bounds that <typeparamref name="TValue"/> can't hold exactly are a build error, as are integer
/// bounds larger than 2^53 in magnitude.
/// </remarks>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class SubrangeAttribute<TValue>(double min, double max) : SubrangeAttribute(min, max)
    where TValue : struct, INumber<TValue>
{
    public override Type ValueType => typeof(TValue);
}
