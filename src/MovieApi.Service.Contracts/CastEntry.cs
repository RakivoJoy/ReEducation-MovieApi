namespace MovieApi.Service.Contracts;

/// <summary>An actor and role submitted by a catalog editor.</summary>
public sealed class CastEntry
{
    public int ActorId { get; set; }
    public string? Role { get; set; }
}
