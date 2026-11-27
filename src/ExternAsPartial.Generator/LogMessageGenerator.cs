using ExternAsPartial.Generator.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace ExternAsPartial.Generator;

[Generator(LanguageNames.CSharp)]
public sealed class LogMessageGenerator : IIncrementalGenerator
{
    internal const string GeneratedNamespace = "ExternAsPartial.Generated";

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var analyses = context.SyntaxProvider
            .ForAttributeWithMetadataName(
                LoggerMessageSymbols.LoggerMessageFullName,
                predicate: static (node, _) => node is MethodDeclarationSyntax { Parent: ExtensionBlockDeclarationSyntax },
                transform: static (ctx, _) => ctx.TargetSymbol is IMethodSymbol method
                    ? LoggerDeclarationAnalyzer.Analyze(method, ctx.SemanticModel.Compilation)
                    : null)
            .Where(static analysis => analysis is not null)
            .Select(static (analysis, _) => analysis!);

        context.RegisterSourceOutput(analyses, static (spc, analysis) =>
        {
            foreach (var diagnostic in analysis.Diagnostics)
            {
                spc.ReportDiagnostic(diagnostic.ToDiagnostic());
            }
        });

        var declarations = analyses
            .Where(static analysis => analysis.Declaration is not null)
            .Select(static (analysis, _) => analysis.Declaration!)
            .Collect();

        var calls = context.SyntaxProvider
            .CreateSyntaxProvider(
                predicate: static (node, _) => node is InvocationExpressionSyntax
                {
                    Expression: MemberAccessExpressionSyntax or MemberBindingExpressionSyntax,
                },
                transform: static (ctx, ct) => TransformInvocation(ctx, ct))
            .Where(static call => call is not null)
            .Select(static (call, _) => call!)
            .Collect();

        var methodGroupReferences = context.SyntaxProvider
            .CreateSyntaxProvider(
                predicate: static (node, _) => IsPossibleMethodGroup(node),
                transform: static (ctx, ct) => TransformMethodGroup(ctx, ct))
            .Where(static diagnostic => diagnostic is not null)
            .Select(static (diagnostic, _) => diagnostic!);

        context.RegisterSourceOutput(methodGroupReferences, static (spc, diagnostic) => spc.ReportDiagnostic(diagnostic.ToDiagnostic()));

        var interceptorsEnabled = context.ParseOptionsProvider
            .Select(static (options, _) => options is CSharpParseOptions csharp && IsInterceptorsEnabled(csharp.Features));

        var source = declarations
            .Combine(calls)
            .Combine(interceptorsEnabled)
            .Combine(context.CompilationProvider);

        context.RegisterSourceOutput(source, static (spc, s) =>
            LoggerMessageEmitter.Emit(spc, s.Left.Left.Left, s.Left.Left.Right, s.Left.Right, s.Right));
    }

    private static InterceptedCall? TransformInvocation(GeneratorSyntaxContext context, CancellationToken cancellationToken)
    {
        var invocation = (InvocationExpressionSyntax)context.Node;
        if (context.SemanticModel.GetSymbolInfo(invocation, cancellationToken).Symbol is not IMethodSymbol method)
        {
            return null;
        }

        var member = ResolveExtensionMember(method);
        if (member is null)
        {
            return null;
        }

        if (LoggerDeclarationAnalyzer.Analyze(member, context.SemanticModel.Compilation)?.Declaration is not { } declaration)
        {
            return null;
        }

        if (context.SemanticModel.GetInterceptableLocation(invocation, cancellationToken) is not { } location)
        {
            return null;
        }

        return new InterceptedCall(
            declaration,
            location.GetInterceptsLocationAttributeSyntax(),
            LocationInfo.From(invocation.GetLocation()));
    }

    private static bool IsPossibleMethodGroup(SyntaxNode node)
    {
        return node is MemberAccessExpressionSyntax
        {
            Parent: ArgumentSyntax
                or EqualsValueClauseSyntax
                or AssignmentExpressionSyntax
                or ReturnStatementSyntax
                or ArrowExpressionClauseSyntax
                or CastExpressionSyntax
                or YieldStatementSyntax,
        };
    }

    private static DiagnosticInfo? TransformMethodGroup(GeneratorSyntaxContext context, CancellationToken cancellationToken)
    {
        var memberAccess = (MemberAccessExpressionSyntax)context.Node;

        if (memberAccess.Parent is ArgumentSyntax
            {
                Parent: ArgumentListSyntax
                {
                    Parent: InvocationExpressionSyntax { Expression: IdentifierNameSyntax { Identifier.ValueText: "nameof" } },
                },
            })
        {
            return null;
        }

        var symbolInfo = context.SemanticModel.GetSymbolInfo(memberAccess, cancellationToken);
        var method = symbolInfo.Symbol as IMethodSymbol ?? symbolInfo.CandidateSymbols.OfType<IMethodSymbol>().FirstOrDefault();
        if (method is null || ResolveExtensionMember(method) is not { } member)
        {
            return null;
        }

        return DiagnosticInfo.Create(DiagnosticDescriptors.MethodGroupNotIntercepted, memberAccess.GetLocation(), member.Name);
    }

    private static IMethodSymbol? ResolveExtensionMember(IMethodSymbol method)
    {
        if (method.ContainingType is { IsExtension: true })
        {
            return LoggerMessageSymbols.FindLoggerMessageAttribute(method) is null ? null : method;
        }

        if (!method.IsStatic ||
            method.ContainingType is not { IsStatic: true } container ||
            LoggerMessageSymbols.FindLoggerMessageAttribute(method) is null)
        {
            return null;
        }

        foreach (var type in container.GetTypeMembers())
        {
            if (!type.IsExtension)
            {
                continue;
            }

            foreach (var member in type.GetMembers())
            {
                if (member is IMethodSymbol extensionMember
                    && SymbolEqualityComparer.Default.Equals(extensionMember.AssociatedExtensionImplementation?.OriginalDefinition, method.OriginalDefinition))
                {
                    return extensionMember;
                }
            }
        }
        return null;
    }

    private static bool IsInterceptorsEnabled(IReadOnlyDictionary<string, string> features)
    {
        if (features.ContainsKey("InterceptorsPreview"))
        {
            return true;
        }

        return ContainsNamespace(features, "InterceptorsNamespaces") || ContainsNamespace(features, "InterceptorsPreviewNamespaces");

        static bool ContainsNamespace(IReadOnlyDictionary<string, string> features, string key)
        {
            return features.TryGetValue(key, out var value) &&
                   value.Split(';').Any(static ns => ns.AsSpan().Trim().Equals(GeneratedNamespace, StringComparison.Ordinal));
        }
    }
}
