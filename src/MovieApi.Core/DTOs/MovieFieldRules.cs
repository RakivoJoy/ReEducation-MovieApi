using System;
using System.Collections.Generic;

namespace MovieApi.DTOs;

/// <summary>Defines shared movie field validation and display choices.</summary>
public static class MovieFieldRules
{
    internal const int MaximumTitleLength = 200;
    internal const int MaximumGenreLength = 100;
    internal const int EarliestReleaseYear = 1888;
    internal const int LatestReleaseYear = 2100;
    internal const int MinimumRuntimeMinutes = 1;
    internal const int MaximumRuntimeMinutes = 1440;

    internal const string GeneralAudiences = "G";
    internal const string ParentalGuidance = "PG";
    internal const string ParentsStronglyCautioned = "PG-13";
    internal const string Restricted = "R";
    internal const string AdultsOnly = "NC-17";

    internal const string ContentRatingError =
        $"Choose {GeneralAudiences}, {ParentalGuidance}, {ParentsStronglyCautioned}, {Restricted}, {AdultsOnly}, or leave the movie unrated.";

    /// <summary>The supported film content ratings in display order.</summary>
    public static IReadOnlyList<string> ContentRatings { get; } =
        Array.AsReadOnly([GeneralAudiences, ParentalGuidance, ParentsStronglyCautioned, Restricted, AdultsOnly]);
}
