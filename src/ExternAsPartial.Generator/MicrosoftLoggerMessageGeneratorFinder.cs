using Microsoft.CodeAnalysis;
using System;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace ExternAsPartial.Generator;

internal static class MicrosoftLoggerMessageGeneratorFinder
{
    private const string GeneratorAssemblyName = "Microsoft.Extensions.Logging.Generators";
    private const string GeneratorTypeName = "Microsoft.Extensions.Logging.Generators.LoggerMessageGenerator";
    private const string AbstractionsAssemblyName = "Microsoft.Extensions.Logging.Abstractions";

    private static readonly ConditionalWeakTable<Assembly, IIncrementalGenerator?> RefInstances = new();

    public static IIncrementalGenerator? Find(Compilation compilation, out string failureReason)
    {
        var expectedVersion = GetInformationalVersion(compilation);
        var candidates = GetLoadedGeneratorAssemblies();

        var chosen = candidates.FirstOrDefault(a => expectedVersion is not null && GetInformationalVersion(a) == expectedVersion)
            ?? (candidates.Length == 1 ? candidates[0] : null);

        if (chosen is null)
        {
            failureReason = candidates.Length == 0
                ? $"{GeneratorAssemblyName} が読み込まれていません"
                : $"参照中の {AbstractionsAssemblyName}（{expectedVersion ?? "バージョン不明"}）に対応するものを、読み込み済みの {candidates.Length} 件から特定できません";
            return null;
        }

        var generator = RefInstances.GetValue(chosen, static assembly =>
            assembly.GetType(GeneratorTypeName) is { } type ? Activator.CreateInstance(type) as IIncrementalGenerator : null);

        failureReason = generator is null ? $"{GeneratorTypeName} を {chosen.FullName} から作成できません" : "";
        return generator;
    }

    private static Assembly[] GetLoadedGeneratorAssemblies()
    {
        return [.. AppDomain.CurrentDomain.GetAssemblies()
            .Where(static a => string.Equals(a.GetName().Name, GeneratorAssemblyName, StringComparison.Ordinal))];
    }

    private static string? GetInformationalVersion(Compilation compilation)
    {
        foreach (var assembly in compilation.SourceModule.ReferencedAssemblySymbols)
        {
            if (assembly.Name != AbstractionsAssemblyName)
            {
                continue;
            }

            foreach (var attribute in assembly.GetAttributes())
            {
                if (attribute.AttributeClass?.ToDisplayString() == "System.Reflection.AssemblyInformationalVersionAttribute"
                    && attribute.ConstructorArguments.Length == 1)
                {
                    return attribute.ConstructorArguments[0].Value as string;
                }
            }
        }
        return null;
    }

    private static string? GetInformationalVersion(Assembly assembly)
    {
        foreach (var attribute in assembly.GetCustomAttributesData())
        {
            if (attribute.AttributeType.FullName == "System.Reflection.AssemblyInformationalVersionAttribute"
                && attribute.ConstructorArguments.Count == 1)
            {
                return attribute.ConstructorArguments[0].Value as string;
            }
        }
        return null;
    }
}
