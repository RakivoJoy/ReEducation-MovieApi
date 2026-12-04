using MovieApi.Service.Contracts;

namespace MovieApi.Services;

/// <inheritdoc />
public sealed class ServiceManager(IMovieService movies, IActorService actors, IReviewService reviews) : IServiceManager
{
    public IMovieService Movies => movies;
    public IActorService Actors => actors;
    public IReviewService Reviews => reviews;
}
