namespace MovieApi.Models;

/// <summary>Links one movie to one reusable genre in the catalog.</summary>
public class MovieGenre
{
    public int MovieId { get; set; }
    public int GenreId { get; set; }
}
