using Microsoft.CodeAnalysis;
using System.Collections.Immutable;
using System.Linq;

namespace ExternAsPartial.Generator.Models;

internal sealed record DiagnosticInfo(
    DiagnosticDescriptor Descriptor,
    LocationInfo? Location,
    EquatableArray<string> MessageArgs)
{
    public Diagnostic ToDiagnostic()
    {
        return Diagnostic.Create(Descriptor, Location?.ToLocation(), MessageArgs.Select(static a => (object)a).ToArray());
    }

    public static DiagnosticInfo Create(DiagnosticDescriptor descriptor, Location? location, params string[] messageArgs)
    {
        return new(descriptor, LocationInfo.From(location), new EquatableArray<string>(ImmutableArray.Create(messageArgs)));
    }
}
