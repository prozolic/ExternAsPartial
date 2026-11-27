using ExternAsPartial.Generator.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System;
using System.Buffers;
using System.Collections.Immutable;
using System.Linq;

namespace ExternAsPartial.Generator;

internal static class LoggerDeclarationAnalyzer
{
    private const string HolderSuffix = "__LoggerMessages";

    private static readonly SymbolDisplayFormat TypeFormat = SymbolDisplayFormat.FullyQualifiedFormat.AddMiscellaneousOptions(SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

    public static LoggerDeclarationAnalysis? Analyze(IMethodSymbol method, Compilation compilation)
    {
        if (method.ContainingType is not { IsExtension: true } extension)
        {
            return null;
        }
        if (LoggerMessageSymbols.FindLoggerMessageAttribute(method) is not { } attribute)
        {
            return null;
        }

        var diagnostics = ImmutableArray.CreateBuilder<DiagnosticInfo>();
        var methodLocation = method.Locations.FirstOrDefault();

        var receiver = extension.ExtensionParameter;
        if (receiver is null || !LoggerMessageSymbols.IsILogger(receiver.Type, compilation))
        {
            diagnostics.Add(DiagnosticInfo.Create(DiagnosticDescriptors.ReceiverMustBeILogger, methodLocation, method.Name));
            return Failed(diagnostics);
        }
        if (method.IsStatic)
        {
            diagnostics.Add(DiagnosticInfo.Create(DiagnosticDescriptors.MustBeInstanceMember, methodLocation, method.Name));
            return Failed(diagnostics);
        }

        if (!method.IsExtern && methodLocation is { IsInSource: true })
        {
            diagnostics.Add(DiagnosticInfo.Create(DiagnosticDescriptors.MustBeExtern, methodLocation, method.Name));
            return Failed(diagnostics);
        }

        if (method.IsGenericMethod || extension.TypeParameters.Length > 0)
        {
            diagnostics.Add(DiagnosticInfo.Create(DiagnosticDescriptors.GenericNotSupported, methodLocation, method.Name));
        }
        if (!compilation.IsSymbolAccessibleWithin(method, compilation.Assembly))
        {
            diagnostics.Add(DiagnosticInfo.Create(DiagnosticDescriptors.NotAccessible, methodLocation, method.Name));
        }
        if (diagnostics.Count > 0)
        {
            return Failed(diagnostics);
        }

        var receiverType = receiver.Type.ToDisplayString(TypeFormat);
        var loggerParameters = method.Parameters
            .Select(static p => new LoggerParameter(
                p.Type.ToDisplayString(TypeFormat),
                p.Name,
                RefKindText(p.RefKind),
                LocationInfo.From(p.Locations.FirstOrDefault())))
            .ToImmutableArray();

        var containingType = extension.ContainingType;
        var key = $"{containingType.ToDisplayString(TypeFormat)}.{method.Name}({receiverType}{string.Concat(loggerParameters.Select(static p => $", {p.RefKind}{p.Type}"))})";

        var declaration = new LoggerDeclaration(
            key,
            HolderNameOf(containingType),
            method.Name,
            method.ReturnsVoid ? "void" : method.ReturnType.ToDisplayString(TypeFormat),
            receiverType,
            receiver.Name,
            new EquatableArray<LoggerParameter>(loggerParameters),
            BuildAttributeText(attribute),
            LocationInfo.From(methodLocation));

        return new LoggerDeclarationAnalysis(declaration, default);
    }

    private static LoggerDeclarationAnalysis Failed(ImmutableArray<DiagnosticInfo>.Builder diagnostics)
    {
        return new(null, new EquatableArray<DiagnosticInfo>(diagnostics.ToImmutable()));
    }

    private static string BuildAttributeText(AttributeData attribute)
    {
        var arguments = attribute.ConstructorArguments
            .Select(static a => a.ToCSharpString())
            .Concat(attribute.NamedArguments.Select(static n => $"{n.Key} = {n.Value.ToCSharpString()}"));
        return $"[global::{LoggerMessageSymbols.LoggerMessageFullName}({string.Join(", ", arguments)})]";
    }

    private static string HolderNameOf(INamedTypeSymbol containingType)
    {
        const string hex = "0123456789ABCDEF";
        var name = containingType.ToDisplayString();

        var length = HolderSuffix.Length;
        foreach (var c in name)
        {
            length += char.IsLetterOrDigit(c) ? 1 : c is '.' or '_' ? 2 : 6;
        }

        char[]? chars = null;
        var charsSpan = length > 256 ? (chars = ArrayPool<char>.Shared.Rent(length)) : stackalloc char[length];

        try
        {
            var position = 0;
            foreach (var c in name)
            {
                if (char.IsLetterOrDigit(c))
                {
                    charsSpan[position++] = c;
                    continue;
                }

                charsSpan[position++] = '_';
                if (c is '.' or '_')
                {
                    charsSpan[position++] = c == '.' ? 'd' : 'u';
                    continue;
                }

                charsSpan[position++] = 'x';
                charsSpan[position++] = hex[(c >> 12) & 0xF];
                charsSpan[position++] = hex[(c >> 8) & 0xF];
                charsSpan[position++] = hex[(c >> 4) & 0xF];
                charsSpan[position++] = hex[c & 0xF];
            }
            HolderSuffix.AsSpan().CopyTo(charsSpan.Slice(position));

            return charsSpan.Slice(0, length).ToString();
        }
        finally
        {
            if (chars is not null)
            {
                ArrayPool<char>.Shared.Return(chars);
            }
        }
    }

    private static string RefKindText(RefKind refKind)
    {
        return refKind switch
        {
            RefKind.Ref => "ref ",
            RefKind.Out => "out ",
            RefKind.In => "in ",
            RefKind.RefReadOnlyParameter => "ref readonly ",
            _ => "",
        };
    }
}
