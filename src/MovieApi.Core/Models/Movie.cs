using System;
using System.Collections.Generic;

namespace MovieApi.Models;

/// <summary>A catalog entry with genre assignments, optional details, reviews, and cast links.</summary>
public class Movie
{
    public const int MaximumTitleLength = 200;

    public int Id { get; set; }
    public required string Title { get; set; }
    public int Year { get; set; }
    public int Duration { get; set; }
    public Guid CatalogVersion { get; set; } = Guid.NewGuid();
    /// <summary>The optional film content classification.</summary>
    public string? ContentRating { get; set; }

    public ICollection<Genre> Genres { get; } = new List<Genre>();
    public MovieDetails? Details { get; set; }
    public ICollection<Review> Reviews { get; } = new List<Review>();
    public ICollection<Actor> Actors { get; } = new List<Actor>();
    public ICollection<MovieActor> Cast { get; } = new List<MovieActor>();
}
