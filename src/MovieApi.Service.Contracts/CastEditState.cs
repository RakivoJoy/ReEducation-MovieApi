using System;

namespace MovieApi.Service.Contracts;

/// <summary>The current cast and version shown to a movie editor.</summary>
public sealed record CastEditState(string Title, Guid Version, CastEntry[] Entries);
