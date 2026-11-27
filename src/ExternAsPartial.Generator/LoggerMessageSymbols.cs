using Microsoft.CodeAnalysis;

namespace ExternAsPartial.Generator;

internal static class LoggerMessageSymbols
{
    public const string LoggerMessageShortName = "LoggerMessage";
    public const string LoggerMessageFullName = "Microsoft.Extensions.Logging.LoggerMessageAttribute";
    public const string ILoggerMetadataName = "Microsoft.Extensions.Logging.ILogger";

    public static bool IsILogger(ITypeSymbol type, Compilation compilation)
    {
        var iLoggerTypeSymbol = compilation.GetTypeByMetadataName(ILoggerMetadataName);
        if (iLoggerTypeSymbol is null)
        {
            return false;
        }

        if (SymbolEqualityComparer.Default.Equals(type, iLoggerTypeSymbol))
        {
            return true;
        }

        foreach (var implemented in type.AllInterfaces)
        {
            if (SymbolEqualityComparer.Default.Equals(implemented, iLoggerTypeSymbol))
            {
                return true;
            }
        }
        return false;
    }

    public static AttributeData? FindLoggerMessageAttribute(ISymbol symbol)
    {
        foreach (var attribute in symbol.GetAttributes())
        {
            if (attribute.AttributeClass?.ToDisplayString() == LoggerMessageFullName)
            {
                return attribute;
            }
        }
        return null;
    }
}
