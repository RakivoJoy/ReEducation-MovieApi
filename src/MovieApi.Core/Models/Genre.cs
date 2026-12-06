namespace MovieApi.Models;

/// <summary>A reusable catalog genre that movies can reference by name.</summary>
public class Genre
{
    public const int MaximumNameLength = 100;

    public int Id { get; set; }
    public required string Name { get; set; }
}
