using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;
using MovieApi.DTOs;
using MovieApi.Presentation;
using MovieApi.Service.Contracts;

namespace MovieApi.Controllers;

/// <summary>Exposes the v2 movie catalog contracts.</summary>
[ApiController]
[ApiVersion(2.0)]
[Route("api/v{version:apiVersion}/movies")]
public class MoviesV2Controller(IServiceManager services) : ControllerBase
{
    /// <summary>Lists matching movies with pagination metadata in the response body.</summary>
    [HttpGet]
    [ProducesResponseType(200)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    public async Task<ActionResult<MoviePageResponse>> GetMovies(
        [FromQuery] string? genre, [FromQuery] int? year, [FromQuery] string? actor,
        [FromQuery] PaginationQuery pagination, CancellationToken cancellationToken)
    {
        var result = await services.Movies.ListAsync(genre, year, actor, pagination.ToPageRequest(), cancellationToken);
        return new MoviePageResponse(result.Items, PaginationMetadata.From(result));
    }

    /// <summary>Contains the movie summaries and paging metadata returned by the v2 list.</summary>
    public sealed record MoviePageResponse(IReadOnlyList<MovieDto> Items, PaginationMetadata Pagination);
}
