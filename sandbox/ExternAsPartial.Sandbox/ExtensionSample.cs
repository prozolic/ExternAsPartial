using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Text;

namespace ExternAsPartial.Sandbox;

public static partial class ExtensionSample
{
    extension(ILogger logger)
    {
        [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = "{message}")]
        public extern void Message(string message);

        [LoggerMessage(EventId = 2, Level = LogLevel.Warning, Message = "Failed to process {Name} ({Count} items)")]
        public extern void ProcessFailed(string name, int count, Exception exception);

        [LoggerMessage(Level = LogLevel.Debug, Message = "Elapsed {Elapsed:0.00} ms")]
        public extern void Elapsed(double elapsed);

        [LoggerMessage(EventId = 3, Message = "Dynamic level {Value}")]
        public extern void Dynamic(LogLevel level, int value);

        [LoggerMessage(EventId = 4, Level = LogLevel.Information, Message = "{A}-{B}-{C}-{D}-{E}-{F}-{G}")]
        public extern void Seven(int a, int b, int c, int d, int e, int f, int g);
    }
}