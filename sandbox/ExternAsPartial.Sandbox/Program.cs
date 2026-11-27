using ExternAsPartial.Sandbox;
using Microsoft.Extensions.Logging;

using var loggerFactory = LoggerFactory.Create(builder =>
{
    builder.SetMinimumLevel(LogLevel.Trace);
    builder.AddSimpleConsole(options => options.SingleLine = true);
});

var logger = loggerFactory.CreateLogger("Sandbox");

logger.Message("なんとかできました！");
logger.ProcessFailed("sample", 3, new InvalidOperationException("boom"));
logger.Elapsed(12.345);
logger.Dynamic(LogLevel.Critical, 7);
logger.Seven(1, 2, 3, 4, 5, 6, 7);
ExtensionSample.Message(logger, "static form call");

LoggerMessageSample.Run(logger);
