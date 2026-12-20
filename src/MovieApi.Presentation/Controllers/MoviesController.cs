using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using MovieApi.DTOs;
using MovieApi.Presentation;
using MovieApi.Repositories;
using MovieApi.Security;
using MovieApi.Service.Contracts;

namespace MovieApi.Controllers;

// ASP.NET Core replaces [controller] with the class name minus the Controller suffix.
// ApiController enables automatic request binding and returns HTTP 400 for invalid model state.
// Dependency injection supplies the scoped service manager through the primary constructor.
/// <summary>
/// Exposes movie catalog and cast assignment endpoints.
/// </summary>
[Route("api/[controller]")]
[ApiController]
[ApiVersion(1.0)]
[ApiVersion(2.0)]
public partial class MoviesController(IServiceManager services, ILogger<MoviesController> logger) : ControllerBase
{
    private const string LegacyMovieReadRoute = "LegacyMovieRead";
    private const string VersionedMovieReadRoute = "VersionedMovieRead";

    [LoggerMessage(1, LogLevel.Debug, "Movie list requested page size {RequestedPageSize}, effective size {EffectivePageSize}")]
    private partial void LogPageSize(int requestedPageSize, int effectivePageSize);

    /// <summary>Lists a page of movie summaries matching all supplied filters.</summary>
    /// <param name="genre">The optional genre.</param>
    /// <param name="year">The optional release year.</param>
    /// <param name="actor">The optional cast actor name.</param>
    /// <param name="pagination">The paging options read from the query string.</param>
    /// <param name="cancellationToken">
    /// ASP.NET Core supplies <see cref="HttpContext.RequestAborted"/>. Passing it through the service
    /// lets EF Core cancel the count or page query if the client disconnects.
    /// </param>
    /// <returns>The page as a JSON array, with totals and page information in the X-Pagination header.</returns>
    /// <remarks>
    /// <para>
    /// <see cref="FromQueryAttribute"/> tells the model binder to read values from the part of the URL
    /// after the question mark. For <c>GET /api/movies?genre=Drama&amp;page=2&amp;pageSize=20</c>,
    /// it binds <c>genre</c> to the string parameter and puts the two integers in <see cref="PaginationQuery"/>.
    /// </para>
    /// <para>
    /// Missing paging values default to page 1 and size 10. The controller's API validation
    /// returns HTTP 400 for invalid values such as <c>page=0</c>. Converting to <see cref="PageRequest"/>
    /// caps the page size at 100 before the service receives it.
    /// </para>
    /// </remarks>
    [HttpGet]
    [HttpGet("/api/v{version:apiVersion}/movies")]
    [MapToApiVersion(1.0)]
    [ProducesResponseType(200)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    public async Task<ActionResult<IEnumerable<MovieDto>>> GetMovies(
        [FromQuery] string? genre, [FromQuery] int? year, [FromQuery] string? actor,
        [FromQuery] PaginationQuery pagination, CancellationToken cancellationToken)
    {
        var page = pagination.ToPageRequest();
        LogPageSize(pagination.PageSize, page.PageSize);
        var result = await services.Movies.ListAsync(genre, year, actor, page, cancellationToken);
        PaginationHeaders.Write(Response, result);
        return Ok(result.Items);
    }

    /// <summary>Reads a movie's detailed representation through the details route.</summary>
    /// <param name="id">The movie identifier.</param>
    /// <param name="cancellationToken">Cancels work for the request.</param>
    /// <returns>The same representation as GetMovie, or HTTP 404.</returns>
    [HttpGet("{id:int}/details")]
    [MapToApiVersion(1.0)]
    [ProducesResponseType(200)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    public Task<ActionResult<MovieDetailDto>> GetMovieDetails(int id, CancellationToken cancellationToken) =>
        FindMovieDetailAsync(id, cancellationToken);

    /// <summary>Reads a movie with optional details, reviews, and cast.</summary>
    /// <param name="id">The movie identifier.</param>
    /// <param name="cancellationToken">Cancels work for the request.</param>
    /// <returns>The detailed representation, or HTTP 404.</returns>
    [HttpGet("{id:int}", Name = LegacyMovieReadRoute)]
    [MapToApiVersion(1.0)]
    [ProducesResponseType(200)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    public Task<ActionResult<MovieDetailDto>> GetMovie(int id, CancellationToken cancellationToken) =>
        FindMovieDetailAsync(id, cancellationToken);

    /// <summary>Reads the movie details linked from a versioned creation response.</summary>
    [HttpGet("/api/v{version:apiVersion}/movies/{id:int}", Name = VersionedMovieReadRoute)]
    [ProducesResponseType(200)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    public Task<ActionResult<MovieDetailDto>> GetVersionedMovie(int id, CancellationToken cancellationToken) =>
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
    [Authorize(Policy = CatalogAuthorization.Write)]
    [HttpPost("{movieId:int}/actors/{actorId:int}")]
    [MapToApiVersion(1.0)]
    [ProducesResponseType(typeof(void), 201)]
    [ProducesResponseType(typeof(void), 204)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    [ProducesResponseType(typeof(ProblemDetails), 409)]
    [ProducesResponseType(typeof(ProblemDetails), 415)]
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
            CastAssignmentResult.LimitReached => Problem(
                statusCode: StatusCodes.Status409Conflict,
                detail: "The movie has reached its cast size limit."),
            CastAssignmentResult.MovieChanged => MovieChanged(),
            _ => throw new InvalidOperationException($"Unexpected cast assignment result: {result}")
        };
    }

    /// <summary>Creates a movie from its catalog fields.</summary>
    /// <param name="request">The values for the new movie.</param>
    /// <param name="cancellationToken">Cancels work for the request.</param>
    /// <returns>HTTP 201 with the movie summary and a location for the new resource.</returns>
    [Authorize(Policy = CatalogAuthorization.Write)]
    [HttpPost]
    [MapToApiVersion(1.0)]
    [ProducesResponseType(201)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 409)]
    [ProducesResponseType(typeof(ProblemDetails), 415)]
    public Task<ActionResult<MovieDto>> PostMovie(MovieCreateDto request, CancellationToken cancellationToken) =>
        CreateMovieAsync(request, version: null, cancellationToken);

    /// <summary>Creates a movie with the original request contract and returns a v1 resource link.</summary>
    [Authorize(Policy = CatalogAuthorization.Write)]
    [HttpPost("/api/v{version:apiVersion}/movies")]
    [MapToApiVersion(1.0)]
    [ProducesResponseType(201)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 409)]
    [ProducesResponseType(typeof(ProblemDetails), 415)]
    public Task<ActionResult<MovieDto>> PostMovieV1(MovieCreateDto request, CancellationToken cancellationToken) =>
        CreateMovieAsync(request, version: "1", cancellationToken);

    /// <summary>Creates a movie with nested release information and returns a v2 resource link.</summary>
    [Authorize(Policy = CatalogAuthorization.Write)]
    [HttpPost("/api/v{version:apiVersion}/movies")]
    [MapToApiVersion(2.0)]
    [ProducesResponseType(201)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 409)]
    [ProducesResponseType(typeof(ProblemDetails), 415)]
    public Task<ActionResult<MovieDto>> PostMovieV2(MovieCreateV2Dto request, CancellationToken cancellationToken) =>
        CreateMovieAsync(new MovieCreateDto
        {
            Title = request.Title,
            Genres = request.Genres,
            ContentRating = request.ContentRating,
            Year = request.Release.Year,
            Duration = request.Release.Duration
        }, version: "2", cancellationToken);

    private async Task<ActionResult<MovieDto>> CreateMovieAsync(
        MovieCreateDto request, string? version, CancellationToken cancellationToken)
    {
        var result = await services.Movies.CreateAsync(request, cancellationToken);
        if (result.Status == MovieWriteStatus.InvalidGenres)
        {
            return GenreValidationProblem(result.GenreError!);
        }

        if (result.Status == MovieWriteStatus.DuplicateTitle)
        {
            return DuplicateMovieTitle();
        }

        var summary = result.Movie!;
        return version is null
            ? CreatedAtRoute(LegacyMovieReadRoute, new { id = summary.Id }, summary)
            : CreatedAtRoute(VersionedMovieReadRoute, new { version, id = summary.Id }, summary);
    }

    /// <summary>Replaces the catalog fields of a movie.</summary>
    /// <param name="id">The movie identifier.</param>
    /// <param name="request">The replacement catalog fields.</param>
    /// <param name="cancellationToken">Cancels work for the request.</param>
    /// <returns>HTTP 204 on success, 400 for invalid genres, 404 for a missing movie, or 409 for a concurrent edit.</returns>
    [Authorize(Policy = CatalogAuthorization.Write)]
    [HttpPut("{id:int}")]
    [MapToApiVersion(1.0)]
    [ProducesResponseType(typeof(void), 204)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    [ProducesResponseType(typeof(ProblemDetails), 409)]
    [ProducesResponseType(typeof(ProblemDetails), 415)]
    public async Task<IActionResult> PutMovie(int id, MovieUpdateDto request, CancellationToken cancellationToken)
    {
        var result = await services.Movies.UpdateAsync(id, request, cancellationToken);
        return result.Status switch
        {
            MovieWriteStatus.Saved => NoContent(),
            MovieWriteStatus.Missing => NotFound(),
            MovieWriteStatus.InvalidGenres => GenreValidationProblem(result.GenreError!),
            MovieWriteStatus.InvalidBudget => BudgetValidationProblem(result.BudgetError!),
            MovieWriteStatus.DuplicateTitle => DuplicateMovieTitle(),
            MovieWriteStatus.Conflict => MovieChanged(),
            _ => throw new InvalidOperationException($"Unexpected movie write result: {result.Status}")
        };
    }

    /// <summary>Atomically changes the allowed fields on a movie and its details.</summary>
    /// <param name="id">The movie identifier.</param>
    /// <param name="body">The JSON Patch operations.</param>
    /// <param name="cancellationToken">Cancels work for the request.</param>
    /// <returns>HTTP 204 on success, or Problem Details when the request fails.</returns>
    [Authorize(Policy = CatalogAuthorization.Write)]
    [HttpPatch("{id:int}")]
    [MapToApiVersion(1.0)]
    [Consumes(MoviePatchContract.MediaType)]
    [ProducesResponseType(typeof(void), 204)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    [ProducesResponseType(typeof(ProblemDetails), 409)]
    [ProducesResponseType(typeof(ProblemDetails), 415)]
    public async Task<IActionResult> PatchMovie(int id, [FromBody] JsonElement body, CancellationToken cancellationToken)
    {
        var document = MoviePatchContract.Read(body, ModelState);
        if (document is null)
        {
            return ValidationProblem(ModelState);
        }

        var result = await services.Movies.PatchAsync(id, input =>
        {
            document.ApplyTo(input, error => ModelState.AddModelError("patch", error.ErrorMessage));
            return ModelState.IsValid && TryValidateModel(input);
        }, cancellationToken);

        return result.Status switch
        {
            MovieWriteStatus.Saved => NoContent(),
            MovieWriteStatus.Missing => Problem(statusCode: StatusCodes.Status404NotFound, detail: "The movie does not exist."),
            MovieWriteStatus.InvalidPatch => ValidationProblem(ModelState),
            MovieWriteStatus.InvalidGenres => GenreValidationProblem(result.GenreError!),
            MovieWriteStatus.InvalidBudget => BudgetValidationProblem(result.BudgetError!),
            MovieWriteStatus.DuplicateTitle => DuplicateMovieTitle(),
            MovieWriteStatus.Conflict => MovieChanged(),
            _ => throw new InvalidOperationException($"Unexpected movie patch result: {result.Status}")
        };
    }

    private ActionResult GenreValidationProblem(string error)
    {
        ModelState.AddModelError(nameof(MovieCreateDto.Genres), error);
        return ValidationProblem(ModelState);
    }

    private ActionResult BudgetValidationProblem(string error)
    {
        ModelState.AddModelError("Details.Budget", error);
        return ValidationProblem(ModelState);
    }

    private ObjectResult MovieChanged() => Problem(statusCode: StatusCodes.Status409Conflict,
        detail: "The movie changed during this request. Reload it and try again.");

    private ObjectResult DuplicateMovieTitle() => Problem(statusCode: StatusCodes.Status409Conflict,
        detail: "A movie with this title already exists.");

    /// <summary>Deletes a movie.</summary>
    /// <param name="id">The movie identifier.</param>
    /// <param name="cancellationToken">Cancels work for the request.</param>
    /// <returns>HTTP 204 on success, 404 if the movie is missing, or 409 for a concurrent edit.</returns>
    [Authorize(Policy = CatalogAuthorization.DeleteMovie)]
    [HttpDelete("{id:int}")]
    [MapToApiVersion(1.0)]
    [ProducesResponseType(typeof(void), 204)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    [ProducesResponseType(typeof(ProblemDetails), 409)]
    public async Task<IActionResult> DeleteMovie(int id, CancellationToken cancellationToken)
    {
        return await services.Movies.DeleteAsync(id, cancellationToken) switch
        {
            MovieWriteStatus.Saved => NoContent(),
            MovieWriteStatus.Missing => NotFound(),
            MovieWriteStatus.Conflict => MovieChanged(),
            var result => throw new InvalidOperationException($"Unexpected movie delete result: {result}")
        };
    }
}
