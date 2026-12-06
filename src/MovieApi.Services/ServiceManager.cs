using MovieApi.Service.Contracts;

namespace MovieApi.Services;

/// <summary>Groups the movie, actor, and review services for the current dependency injection scope.</summary>
public sealed class ServiceManager(IMovieService movies, IActorService actors, IReviewService reviews) : IServiceManager
{
    public IMovieService Movies => movies;
    public IActorService Actors => actors;
    public IReviewService Reviews => reviews;
}
