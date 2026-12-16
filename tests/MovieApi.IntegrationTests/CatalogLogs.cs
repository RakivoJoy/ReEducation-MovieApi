using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Logging;

namespace MovieApi.IntegrationTests;

/// <summary>
/// Captures catalog events and host failures through one test host's normal logging pipeline.
/// </summary>
internal sealed class CatalogLogs : ILoggerProvider
{
    private readonly ConcurrentQueue<Entry> entries = new();

    internal WebApplicationFactory<Program> Attach(WebApplicationFactory<Program> factory, LogLevel minimum) =>
        factory.WithWebHostBuilder(builder => builder.ConfigureLogging(logging =>
            logging.AddProvider(this).AddFilter<CatalogLogs>("MovieApi", minimum)));

    internal IEnumerable<Entry> At(LogLevel level) => entries.Where(entry => entry.Level == level);

    internal IEnumerable<Entry> For<T>(LogLevel level) =>
        At(level).Where(entry => entry.Category == typeof(T).FullName);

    public ILogger CreateLogger(string categoryName) => new Recorder(categoryName, entries);

    public void Dispose() { }

    internal sealed record Entry(string Category, LogLevel Level, string Message,
        IReadOnlyDictionary<string, object?> Properties, Exception? Exception);

    /// <summary>
    /// Copies template properties while the event state is available.
    /// </summary>
    private sealed class Recorder(string category, ConcurrentQueue<Entry> events) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) =>
            logLevel >= LogLevel.Error || category.StartsWith("MovieApi.", StringComparison.Ordinal);

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (IsEnabled(logLevel))
            {
                var fields = state is IEnumerable<KeyValuePair<string, object?>> properties
                    ? properties.ToDictionary(pair => pair.Key, pair => pair.Value)
                    : new Dictionary<string, object?>();
                events.Enqueue(new Entry(category, logLevel, formatter(state, exception), fields, exception));
            }
        }
    }
}
