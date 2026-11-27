using ExternAsPartial.Generator.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;

namespace ExternAsPartial.Generator;

internal static class LoggerMessageEmitter
{
    private const string DeclarationsHintName = "LoggerMessageDeclarations.g.cs";

    public static void Emit(
        SourceProductionContext context,
        ImmutableArray<LoggerDeclaration> sourceDeclarations,
        ImmutableArray<InterceptedCall> calls,
        bool interceptorsEnabled,
        Compilation compilation)
    {
        var declarations = Distinct(sourceDeclarations.Concat(calls.Select(static c => c.Declaration)));
        if (declarations.IsEmpty)
        {
            return;
        }

        var generator = MicrosoftLoggerMessageGeneratorFinder.Find(compilation, out var failureReason);
        if (generator is null)
        {
            context.ReportDiagnostic(Diagnostic.Create(
                DiagnosticDescriptors.MicrosoftGeneratorNotFound, FirstLocation(declarations), declarations[0].MethodName, failureReason));
            return;
        }

        if (!interceptorsEnabled && !calls.IsDefaultOrEmpty)
        {
            context.ReportDiagnostic(Diagnostic.Create(DiagnosticDescriptors.InterceptorsNotEnabled, calls[0].Location?.ToLocation()));
        }
        var interceptedCalls = interceptorsEnabled && !calls.IsDefault ? calls : [];

        var parseOptions = compilation.SyntaxTrees.FirstOrDefault()?.Options as CSharpParseOptions ?? CSharpParseOptions.Default;
        var declarationSource = LoggerMessageDeclarationsSource.Build(declarations, interceptedCalls);
        var declarationTree = CSharpSyntaxTree.ParseText(declarationSource.Text, parseOptions, path: DeclarationsHintName, cancellationToken: context.CancellationToken);

        GeneratorRunResult result;
        Compilation generatedCompilation;
        try
        {
            var driver = CSharpGeneratorDriver.Create([generator.AsSourceGenerator()], parseOptions: parseOptions);
            result = driver.RunGeneratorsAndUpdateCompilation(
                    compilation.AddSyntaxTrees(declarationTree), out generatedCompilation, out _, context.CancellationToken)
                .GetRunResult()
                .Results[0];
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            context.ReportDiagnostic(Diagnostic.Create(DiagnosticDescriptors.MicrosoftGeneratorFailed, FirstLocation(declarations), ex.Message));
            return;
        }

        if (result.Exception is { } exception)
        {
            context.ReportDiagnostic(Diagnostic.Create(DiagnosticDescriptors.MicrosoftGeneratorFailed, FirstLocation(declarations), exception.Message));
            return;
        }

        foreach (var diagnostic in result.Diagnostics)
        {
            if (diagnostic.Location.SourceTree == declarationTree
                && declarationSource.FindOriginalLocation(diagnostic.Location.SourceSpan) is { } location)
            {
                context.ReportDiagnostic(Relocate(diagnostic, location.ToLocation()));
            }
        }

        var extracted = new List<(string HintName, string Text)>();
        foreach (var generated in result.GeneratedSources)
        {
            if (ExtractGeneratedNamespace(generated, context) is { } text)
            {
                extracted.Add(($"Default.{generated.HintName}", text));
            }
        }

        var implemented = declarationSource.FindImplementedKeys(generatedCompilation, declarationTree, context.CancellationToken);
        var validDeclarations = declarations.Where(d => implemented.Contains(d.Key)).ToImmutableArray();
        if (validDeclarations.IsEmpty)
        {
            return;
        }

        var declarationsText = validDeclarations.Length == declarations.Length
            ? declarationSource.Text
            : LoggerMessageDeclarationsSource.Build(
                validDeclarations,
                interceptedCalls.Where(c => implemented.Contains(c.Declaration.Key))).Text;

        context.AddSource(DeclarationsHintName, SourceText.From(declarationsText, Encoding.UTF8));
        foreach (var (hintName, text) in extracted)
        {
            context.AddSource(hintName, SourceText.From(text, Encoding.UTF8));
        }
    }

    private static string? ExtractGeneratedNamespace(GeneratedSourceResult generated, SourceProductionContext context)
    {
        var root = (CompilationUnitSyntax)generated.SyntaxTree.GetRoot(context.CancellationToken);
        var members = root.Members
            .OfType<BaseNamespaceDeclarationSyntax>()
            .Where(static n => n.Name.ToString() == LogMessageGenerator.GeneratedNamespace)
            .ToArray();
        if (members.Length == 0)
        {
            return null;
        }

        var sb = new StringBuilder();
        foreach (var member in members)
        {
            sb.Append(member.ToFullString());
        }
        return sb.ToString();
    }

    private static ImmutableArray<LoggerDeclaration> Distinct(IEnumerable<LoggerDeclaration> declarations)
    {
        return [.. declarations
            .GroupBy(static d => d.Key, StringComparer.Ordinal)
            .Select(static g => g.First())
            .OrderBy(static d => d.Key, StringComparer.Ordinal)];
    }

    private static Location? FirstLocation(ImmutableArray<LoggerDeclaration> declarations)
    {
        return declarations.Select(static d => d.Location).FirstOrDefault(static l => l is not null)?.ToLocation();
    }

    private static Diagnostic Relocate(Diagnostic diagnostic, Location location)
    {
        return Diagnostic.Create(
            diagnostic.Id,
            diagnostic.Descriptor.Category,
            diagnostic.GetMessage(),
            diagnostic.Severity,
            diagnostic.DefaultSeverity,
            diagnostic.Descriptor.IsEnabledByDefault,
            diagnostic.WarningLevel,
            diagnostic.Descriptor.Title,
            diagnostic.Descriptor.Description,
            diagnostic.Descriptor.HelpLinkUri,
            location,
            customTags: diagnostic.Descriptor.CustomTags);
    }
}
