using Microsoft.CodeAnalysis;

namespace ExternAsPartial.Generator;

internal static class DiagnosticDescriptors
{
    private const string Category = "ExternAsPartial";

    public static readonly DiagnosticDescriptor ReceiverMustBeILogger = new(
        "LMEX001",
        "[LoggerMessage] は ILogger の extension ブロックでのみ使えます",
        "'{0}' は ILogger を受け取る extension ブロック（extension(ILogger logger) など）に置いてください",
        Category, DiagnosticSeverity.Error, isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor MustBeInstanceMember = new(
        "LMEX002",
        "static な extension メンバーは未対応です",
        "'{0}' は static メンバーのため実装を生成できません。extension(ILogger logger) のようにレシーバー名を付けたブロックのインスタンスメンバーにしてください",
        Category, DiagnosticSeverity.Error, isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor MustBeExtern = new(
        "LMEX017",
        "ログメソッドは extern で宣言してください",
        "'{0}' に extern を付けて本体を削除してください。呼び出しは生成した実装に置き換わるため、書いた本体は実行されません",
        Category, DiagnosticSeverity.Error, isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor GenericNotSupported = new(
        "LMEX004",
        "ジェネリックなログメソッドは未対応です",
        "'{0}' またはその extension ブロックがジェネリックのため、実装を生成できません",
        Category, DiagnosticSeverity.Error, isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor NotAccessible = new(
        "LMEX006",
        "生成コードから参照できないログメソッドです",
        "'{0}' は生成コードから参照できないため、呼び出しを差し替えられません。internal 以上のアクセス修飾子にしてください",
        Category, DiagnosticSeverity.Error, isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor MethodGroupNotIntercepted = new(
        "LMEX013",
        "メソッドグループとしての参照は差し替えられません",
        "'{0}' をメソッドグループとして参照すると生成した実装に差し替わらず、元の本体が実行されます（extern の場合は実行時に例外になります）",
        Category, DiagnosticSeverity.Warning, isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor InterceptorsNotEnabled = new(
        "LMEX014",
        "interceptors が有効になっていません",
        "interceptors が有効になっていないため、ログメソッドの呼び出しを差し替えられません。プロジェクトに <InterceptorsNamespaces>$(InterceptorsNamespaces);" + LogMessageGenerator.GeneratedNamespace + "</InterceptorsNamespaces> を追加してください",
        Category, DiagnosticSeverity.Error, isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor MicrosoftGeneratorNotFound = new(
        "LMEX015",
        "標準の LoggerMessage ジェネレーターが見つかりません",
        "'{0}' などの実装に使う標準の LoggerMessage ジェネレーター（Microsoft.Extensions.Logging.Abstractions に同梱）が見つかりません: {1}",
        Category, DiagnosticSeverity.Error, isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor MicrosoftGeneratorFailed = new(
        "LMEX016",
        "標準の LoggerMessage ジェネレーターの実行に失敗しました",
        "標準の LoggerMessage ジェネレーターの実行中に例外が発生しました: {0}",
        Category, DiagnosticSeverity.Error, isEnabledByDefault: true);
}
