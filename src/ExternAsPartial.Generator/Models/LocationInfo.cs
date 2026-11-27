using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace ExternAsPartial.Generator.Models;

internal sealed record LocationInfo(string FilePath, TextSpan TextSpan, LinePositionSpan LineSpan)
{
    public Location ToLocation()
    {
        return Location.Create(FilePath, TextSpan, LineSpan);
    }

    public static LocationInfo? From(Location? location)
    {
        if (location is not { IsInSource: true, SourceTree: { } tree })
        {
            return null;
        }
        return new LocationInfo(tree.FilePath, location.SourceSpan, location.GetLineSpan().Span);
    }
}
