namespace ExternAsPartial.Generator.Models;

internal sealed record LoggerDeclaration(
    string Key,
    string HolderName,
    string MethodName,
    string ReturnType,
    string ReceiverType,
    string ReceiverName,
    EquatableArray<LoggerParameter> Parameters,
    string AttributeText,
    LocationInfo? Location);

internal sealed record LoggerParameter(string Type, string Name, string RefKind, LocationInfo? Location);

internal sealed record LoggerDeclarationAnalysis(
    LoggerDeclaration? Declaration,
    EquatableArray<DiagnosticInfo> Diagnostics);
