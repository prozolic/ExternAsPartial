namespace ExternAsPartial.Generator.Models;

internal sealed record LoggerMessageInfo(
    string AttributeFullName,
    int? EventId,
    string? EventName,
    string? Level,
    string? Message);
