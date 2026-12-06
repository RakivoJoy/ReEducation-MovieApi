using System;

namespace MovieApi.Repositories;

/// <summary>
/// Indicates that the stored catalog already has a movie with the requested title.
/// </summary>
public sealed class DuplicateMovieTitleException : Exception
{
    public DuplicateMovieTitleException() { }
    public DuplicateMovieTitleException(string message) : base(message) { }
    public DuplicateMovieTitleException(string message, Exception innerException) : base(message, innerException) { }
}
