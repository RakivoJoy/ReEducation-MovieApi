namespace MovieApi.Service.Contracts;

/// <summary>Provides the catalog services for the current scope.</summary>
public interface IServiceManager
{
    IMovieService Movies { get; }
    IActorService Actors { get; }
    IReviewService Reviews { get; }
}
