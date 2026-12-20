using Microsoft.AspNetCore.Authorization;
using MovieApi.Security;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using MovieApi.DTOs;
using MovieApi.Presentation;
using MovieApi.Repositories;
using MovieApi.Service.Contracts;

namespace MovieApi.Controllers;

/// <summary>Exposes movie-scoped review collections and individual review resources.</summary>
[ApiController]
public class ReviewsController(IServiceManager services) : ControllerBase
{
    /// <summary>Lists a page of reviews for a movie ordered by review identifier.</summary>
    /// <param name="movieId">The parent movie identifier.</param>
    /// <param name="pagination">The requested page and page size.</param>
    /// <param name="cancellationToken">Cancels work for the request.</param>
    /// <returns>The review list, which can be empty, or HTTP 404 if the movie is missing.</returns>
    [HttpGet("api/movies/{movieId:int}/reviews")]
    [ProducesResponseType(200)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    public async Task<ActionResult<IEnumerable<ReviewDto>>> GetReviews(
        int movieId, [FromQuery] PaginationQuery pagination, CancellationToken cancellationToken)
    {
        var result = await services.Reviews.ListAsync(movieId, pagination.ToPageRequest(), cancellationToken);
        if (result is null)
        {
            return NotFound();
        }

        PaginationHeaders.Write(Response, result);
        return Ok(result.Items);
    }

    /// <summary>Adds a review to a movie.</summary>
    /// <param name="movieId">The parent movie identifier.</param>
    /// <param name="request">The reviewer name, comment, and rating.</param>
    /// <param name="cancellationToken">Cancels work for the request.</param>
    /// <returns>HTTP 201 with the review and its location, 404 for a missing movie, or 409 at the review limit.</returns>
    [Authorize(Policy = CatalogAuthorization.CreateReview)]
    [HttpPost("api/movies/{movieId:int}/reviews")]
    [ProducesResponseType(201)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    [ProducesResponseType(typeof(ProblemDetails), 409)]
    [ProducesResponseType(typeof(ProblemDetails), 415)]
    public async Task<ActionResult<ReviewDto>> PostReview(
        int movieId, ReviewCreateDto request, CancellationToken cancellationToken)
    {
        var result = await services.Reviews.CreateAsync(movieId, request, cancellationToken);
        return result.Status switch
        {
            ReviewCreationStatus.Created => CreatedAtAction(nameof(GetReview),
                new { id = result.Review!.Id }, result.Review),
            ReviewCreationStatus.MissingMovie => NotFound(),
            ReviewCreationStatus.LimitReached => Problem(statusCode: StatusCodes.Status409Conflict,
                detail: "The movie has reached its review limit."),
            _ => throw new InvalidOperationException($"Unexpected review creation result: {result.Status}")
        };
    }

    /// <summary>Reads an individual review by its own identifier.</summary>
    /// <param name="id">The review identifier.</param>
    /// <param name="cancellationToken">Cancels work for the request.</param>
    /// <returns>The review or HTTP 404.</returns>
    [HttpGet("api/reviews/{id:int}")]
    [ProducesResponseType(200)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    public async Task<ActionResult<ReviewDto>> GetReview(int id, CancellationToken cancellationToken)
    {
        var review = await services.Reviews.FindAsync(id, cancellationToken);

        return review is null ? NotFound() : review;
    }

    /// <summary>Deletes an individual review by its own identifier.</summary>
    /// <param name="id">The review identifier.</param>
    /// <param name="cancellationToken">Cancels work for the request.</param>
    /// <returns>HTTP 204 on success or 404 if the review is missing.</returns>
    [Authorize(Policy = CatalogAuthorization.DeleteReview)]
    [HttpDelete("api/reviews/{id:int}")]
    [ProducesResponseType(typeof(void), 204)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    public async Task<IActionResult> DeleteReview(int id, CancellationToken cancellationToken)
    {
        return await services.Reviews.DeleteAsync(id, cancellationToken) ? NoContent() : NotFound();
    }
}
