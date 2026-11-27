namespace ExternAsPartial.Generator.Models;

internal sealed record InterceptedCall(
    LoggerDeclaration Declaration,
    string InterceptsLocationAttribute,
    LocationInfo? Location);
