using Microsoft.Extensions.Logging;

namespace ExternAsPartial.Sandbox;

public static partial class LoggerMessageSample
{
    [LoggerMessage(EventId = 100, Level = LogLevel.Information, Message = "Started")]
    public static partial void DefineNoParameters(ILogger logger);

    [LoggerMessage(EventId = 101, Level = LogLevel.Warning, Message = "Failed to process {Name}")]
    public static partial void DefineWithException(ILogger logger, string name, Exception exception);

    [LoggerMessage(EventId = 102, Level = LogLevel.Information, Message = "{A}-{B}-{C}-{D}-{E}-{F}")]
    public static partial void DefineSixParameters(ILogger logger, int a, int b, int c, int d, int e, int f);

    [LoggerMessage(EventId = 200, Message = "Dynamic level {Value}")]
    public static partial void StructDynamicLevel(ILogger logger, LogLevel level, int value);

    [LoggerMessage(EventId = 201, Level = LogLevel.Information, Message = "{A}-{B}-{C}-{D}-{E}-{F}-{G}")]
    public static partial void StructSevenParameters(ILogger logger, int a, int b, int c, int d, int e, int f, int g);

    [LoggerMessage(EventId = 202, Level = LogLevel.Information, Message = "{B} comes before {A}")]
    public static partial void StructOrderMismatch(ILogger logger, int a, int b);

    public static void Run(ILogger logger)
    {
        DefineNoParameters(logger);
        DefineWithException(logger, "sample", new InvalidOperationException("boom"));
        DefineSixParameters(logger, 1, 2, 3, 4, 5, 6);

        StructDynamicLevel(logger, LogLevel.Error, 42);
        StructSevenParameters(logger, 1, 2, 3, 4, 5, 6, 7);
        StructOrderMismatch(logger, 1, 2);
    }
}
