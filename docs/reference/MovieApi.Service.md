# MovieApi.Service

Controllers use interfaces in <xref:MovieApi.Service.Contracts>. The host registers the matching implementations from <xref:MovieApi.Services> for each request.

| Contract | Implementation |
| --- | --- |
| <xref:MovieApi.Service.Contracts.IMovieService> | <xref:MovieApi.Services.MovieCatalog> |
| <xref:MovieApi.Service.Contracts.IActorService> | <xref:MovieApi.Services.ActorService> |
| <xref:MovieApi.Service.Contracts.IReviewService> | <xref:MovieApi.Services.ReviewService> |
| <xref:MovieApi.Service.Contracts.IServiceManager> | <xref:MovieApi.Services.ServiceManager> |

[Follow a cast assignment](../architecture/cast-assignment-sequence.md) to see how the movie service supplies a rule to the repository.
