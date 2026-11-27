namespace ExternAsPartial.Generator.Models;

internal sealed record ExtensionBlockInfo(
    string ContainingType,
    string ReceiverType,
    string? ReceiverName,
    EquatableArray<ExtensionMemberInfo> Members,
    string FilePath,
    int Line);
