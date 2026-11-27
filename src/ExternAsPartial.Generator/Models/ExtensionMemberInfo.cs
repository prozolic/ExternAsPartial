namespace ExternAsPartial.Generator.Models;

internal sealed record ExtensionMemberInfo(string Signature, LoggerMessageInfo? LoggerMessage)
{
    public bool HasLoggerMessage => LoggerMessage is not null;
}
