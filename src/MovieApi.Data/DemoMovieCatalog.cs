using System.Collections.Generic;
using MovieApi.Models;

namespace MovieApi.Data;

/// <summary>Defines the reference genres and sample movies used by development startup.</summary>
internal static class DemoMovieCatalog
{
    internal static IReadOnlyList<string> GenreNames { get; } = ["Documentary", "Drama", "Fantasy", "Mystery", "Science fiction"];

    public static Movie[] Create(IReadOnlyDictionary<string, Genre> genres)
    {
        var amyAdams = new Actor { Name = "Amy Adams", BirthYear = 1974 };
        var arrival = new Movie
        {
            Title = "Arrival",
            Year = 2016,
            Genres = { genres["Science fiction"] },
            Duration = 116,
            Details = new MovieDetails
            {
                Synopsis = "A linguist tries to communicate with visitors who have arrived on Earth.",
                Language = "English",
                Budget = 47_000_000m
            },
            Reviews =
            {
                new Review { ReviewerName = "Alex Morgan", Comment = "A thoughtful story about language and time.", Rating = 5 },
                new Review { ReviewerName = "Sam Rivera", Comment = "The slow build makes the ending land.", Rating = 4 }
            },
            Actors = { amyAdams, new Actor { Name = "Jeremy Renner", BirthYear = 1971 } }
        };
        var enchanted = new Movie
        {
            Title = "Enchanted",
            Year = 2007,
            Genres = { genres["Fantasy"] },
            Duration = 107,
            Details = new MovieDetails
            {
                Synopsis = "A fairy-tale heroine is transported from her animated kingdom to New York City.",
                Language = "English",
                Budget = 85_000_000m
            },
            Reviews =
            {
                new Review { ReviewerName = "Jordan Lee", Comment = "The musical numbers are the highlight.", Rating = 4 }
            },
            Actors = { amyAdams, new Actor { Name = "Patrick Dempsey", BirthYear = 1966 } }
        };

        return
        [
            arrival,
            enchanted,
            new Movie
            {
                Title = "Songs of the Salt Marsh", Year = 2023, Genres = { genres["Documentary"] }, Duration = 82,
                ContentRating = "G",
                Details = new MovieDetails
                {
                    Synopsis = "A field recording team follows migrating birds along the coast.",
                    Language = "English", Budget = 320_000m
                },
                Actors = { new Actor { Name = "Lea Voss", BirthYear = 1985 } },
                Reviews = { new Review { ReviewerName = "Alex Morgan", Comment = "The field recordings stood out.", Rating = 4 } }
            },
            new Movie
            {
                Title = "The Night Tram", Year = 1999, Genres = { genres["Mystery"] }, Duration = 103,
                ContentRating = "PG-13",
                Details = new MovieDetails
                {
                    Synopsis = "A conductor finds a notebook on the last tram of the night.",
                    Language = "Swedish", Budget = 1_800_000m
                },
                Actors = { new Actor { Name = "Mika Sund", BirthYear = 1972 } },
                Reviews = { new Review { ReviewerName = "Sam Rivera", Comment = "A careful build to the last stop.", Rating = 5 } }
            },
            new Movie
            {
                Title = "A Seat at the Table", Year = 2018, Genres = { genres["Drama"] }, Duration = 96,
                ContentRating = "PG",
                Details = new MovieDetails
                {
                    Synopsis = "Two siblings try to keep their neighborhood café open.",
                    Language = "English", Budget = 750_000m
                },
                Actors = { new Actor { Name = "Noor Lind", BirthYear = 1990 } },
                Reviews = { new Review { ReviewerName = "Jordan Lee", Comment = "The family scenes felt honest.", Rating = 4 } }
            }
        ];
    }
}
