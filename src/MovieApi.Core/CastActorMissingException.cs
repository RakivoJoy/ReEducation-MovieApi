using System;

namespace MovieApi.Repositories;

/// <summary>Indicates that a cast actor disappeared before the staged write completed.</summary>
public sealed class CastActorMissingException(string message, Exception innerException)
    : Exception(message, innerException);
