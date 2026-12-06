using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MovieApi.DTOs;
using MovieApi.Repositories;
using MovieApi.Security;
using MovieApi.Service.Contracts;

namespace MovieApi.Controllers;

// ASP.NET Core replaces [controller] with the class name minus the Controller suffix.
// ApiController enables automatic request binding and returns HTTP 400 for invalid model state.
// Dependency injection supplies the scoped service manager through the primary constructor.
/// <summary>Exposes movie catalog and cast assignment endpoints.</summary>
[Route("api/[controller]")]
[ApiController]
public class MoviesController(IServiceManager services) : ControllerBase
{
    /// <summary>Lists movie summaries matching all supplied filters.</summary>
    /// <param name="genre">The optional genre.</param>
    /// <param name="year">The optional release year.</param>
    /// <param name="actor">The optional cast actor name.</param>
    /// <param name="cancellationToken">Cancels work for the request.</param>
    /// <returns>The matching summaries, or an empty list.</returns>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<MovieDto>>> GetMovies(
        [FromQuery] string? genre, [FromQuery] int? year, [FromQuery] string? actor,
        CancellationToken cancellationToken) =>
        Ok(await services.Movies.ListAsync(genre, year, actor, cancellationToken));

    /// <summary>Reads a movie's detailed representation through the details route.</summary>
    /// <param name="id">The movie identifier.</param>
    /// <param name="cancellationToken">Cancels work for the request.</param>
    /// <returns>The same representation as GetMovie, or HTTP 404.</returns>
    [HttpGet("{id:int}/details")]
    public Task<ActionResult<MovieDetailDto>> GetMovieDetails(int id, CancellationToken cancellationToken) =>
        FindMovieDetailAsync(id, cancellationToken);

    /// <summary>Reads a movie with optional details, reviews, and cast.</summary>
    /// <param name="id">The movie identifier.</param>
    /// <param name="cancellationToken">Cancels work for the request.</param>
    /// <returns>The detailed representation, or HTTP 404.</returns>
    [HttpGet("{id:int}")]
    public Task<ActionResult<MovieDetailDto>> GetMovie(int id, CancellationToken cancellationToken) =>
        FindMovieDetailAsync(id, cancellationToken);

    private async Task<ActionResult<MovieDetailDto>> FindMovieDetailAsync(int id, CancellationToken cancellationToken)
    {
        var movieDetail = await services.Movies.FindDetailAsync(id, cancellationToken);
        return movieDetail is null ? NotFound() : movieDetail;
    }

    /// <summary>Delegates cast assignment and maps the service outcome to HTTP.</summary>
    /// <param name="movieId">The movie identifier.</param>
    /// <param name="actorId">The actor identifier.</param>
    /// <param name="request">The role to assign.</param>
    /// <param name="cancellationToken">Cancels work for the request.</param>
    /// <returns>HTTP 201 for a new link, 204 for filling a role, 404 for a missing resource, or 409 for an assigned role.</returns>
    [HttpPost("{movieId:int}/actors/{actorId:int}")]
    [Authorize(Policy = CatalogAuthorization.ApiEditorPolicy)]
    public async Task<IActionResult> PostMovieActor(
        int movieId, int actorId, MovieActorCreateDto request, CancellationToken cancellationToken)
    {
        var result = await services.Movies.AssignRoleAsync(movieId, actorId, request.Role, cancellationToken);
        return result switch
        {
            CastAssignmentResult.Created => StatusCode(StatusCodes.Status201Created),
            CastAssignmentResult.Updated => NoContent(),
            CastAssignmentResult.ResourceMissing => Problem(
                statusCode: StatusCodes.Status404NotFound,
                detail: "The movie, actor, or cast assignment no longer exists."),
            CastAssignmentResult.RoleAlreadyAssigned => Problem(
                statusCode: StatusCodes.Status409Conflict,
                detail: "This actor already has a role for this movie."),
            _ => throw new InvalidOperationException($"Unexpected cast assignment result: {result}")
        };
    }

    /// <summary>Creates a movie from its catalog fields.</summary>
    /// <param name="request">The values for the new movie.</param>
    /// <param name="cancellationToken">Cancels work for the request.</param>
    /// <returns>HTTP 201 with the movie summary and a location for the new resource.</returns>
    [HttpPost]
    [Authorize(Policy = CatalogAuthorization.ApiEditorPolicy)]
    public async Task<ActionResult<MovieDto>> PostMovie(MovieCreateDto request, CancellationToken cancellationToken)
    {
        var summary = await services.Movies.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetMovie), new { id = summary.Id }, summary);
    }

    /// <summary>Replaces the catalog fields of a movie.</summary>
    /// <param name="id">The movie identifier.</param>
    /// <param name="request">The replacement catalog fields.</param>
    /// <param name="cancellationToken">Cancels work for the request.</param>
    /// <returns>HTTP 204 on success or 404 if the movie is missing.</returns>
    [HttpPut("{id:int}")]
    [Authorize(Policy = CatalogAuthorization.ApiEditorPolicy)]
    public async Task<IActionResult> PutMovie(int id, MovieUpdateDto request, CancellationToken cancellationToken) =>
        await services.Movies.UpdateAsync(id, request, cancellationToken) ? NoContent() : NotFound();

    /// <summary>Deletes a movie.</summary>
    /// <param name="id">The movie identifier.</param>
    /// <param name="cancellationToken">Cancels work for the request.</param>
    /// <returns>HTTP 204 on success or 404 if the movie is missing.</returns>
    [HttpDelete("{id:int}")]
    [Authorize(Policy = CatalogAuthorization.ApiEditorPolicy)]
    public async Task<IActionResult> DeleteMovie(int id, CancellationToken cancellationToken) =>
        await services.Movies.DeleteAsync(id, cancellationToken) ? NoContent() : NotFound();
}
