using Subranges;

namespace Subrange.EntityFrameworkCore.ReferencedTypes;

[Subrange<short>(-5, 100)]
public sealed partial record Floor;
