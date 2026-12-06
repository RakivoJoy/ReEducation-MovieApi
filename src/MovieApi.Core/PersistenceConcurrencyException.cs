using System;

namespace MovieApi.Repositories;

/// <summary>Indicates that a staged write conflicted with a concurrent database change.</summary>
public sealed class PersistenceConcurrencyException : Exception
{
    public PersistenceConcurrencyException() { }
    public PersistenceConcurrencyException(string message) : base(message) { }
    public PersistenceConcurrencyException(string message, Exception innerException) : base(message, innerException) { }
}
