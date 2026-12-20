using Microsoft.AspNetCore.Authorization;
using MovieApi.Security;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;
using MovieApi.DTOs;
using MovieApi.Presentation;
using MovieApi.Service.Contracts;

namespace MovieApi.Controllers;

/// <summary>Exposes standalone actor profile endpoints.</summary>
[ApiController]
[ApiVersion(1.0)]
[Route("api/actors")]
public class ActorsController(IServiceManager services) : ControllerBase
{
    private const string LegacyActorReadRoute = "LegacyActorRead";

    /// <summary>Lists a page of standalone actor profiles ordered by identifier.</summary>
    /// <param name="pagination">The requested page and page size.</param>
    /// <param name="cancellationToken">Cancels work for the request.</param>
    /// <returns>The actor profiles, or an empty list.</returns>
    [HttpGet]
    [ProducesResponseType(200)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    public async Task<ActionResult<IEnumerable<ActorDto>>> GetActors(
        [FromQuery] PaginationQuery pagination, CancellationToken cancellationToken)
    {
        var result = await services.Actors.ListAsync(pagination.ToPageRequest(), cancellationToken);
        PaginationHeaders.Write(Response, result);
        return Ok(result.Items);
    }

    /// <summary>Reads a standalone actor profile.</summary>
    /// <param name="id">The actor identifier.</param>
    /// <param name="cancellationToken">Cancels work for the request.</param>
    /// <returns>The actor profile or HTTP 404.</returns>
    [HttpGet("{id:int}", Name = LegacyActorReadRoute)]
    [HttpGet("/api/v{version:apiVersion}/actors/{id:int}")]
    [ProducesResponseType(200)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    public async Task<ActionResult<ActorDto>> GetActor(int id, CancellationToken cancellationToken)
    {
        var actor = await services.Actors.FindAsync(id, cancellationToken);

        return actor is null ? NotFound() : actor;
    }

    /// <summary>Creates an actor profile.</summary>
    /// <param name="request">The values for the new actor.</param>
    /// <param name="cancellationToken">Cancels work for the request.</param>
    /// <returns>HTTP 201 with the profile and its resource location.</returns>
    [Authorize(Policy = CatalogAuthorization.Write)]
    [HttpPost]
    [ProducesResponseType(201)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 415)]
    public async Task<ActionResult<ActorDto>> PostActor(ActorCreateDto request, CancellationToken cancellationToken)
    {
        var actor = await services.Actors.CreateAsync(request, cancellationToken);
        return CreatedAtRoute(LegacyActorReadRoute, new { id = actor.Id }, actor);
    }

    /// <summary>Replaces the name and birth year of an actor.</summary>
    /// <param name="id">The actor identifier.</param>
    /// <param name="request">The replacement profile fields.</param>
    /// <param name="cancellationToken">Cancels work for the request.</param>
    /// <returns>HTTP 204 on success or 404 if the actor is missing.</returns>
    [Authorize(Policy = CatalogAuthorization.Write)]
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(void), 204)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    [ProducesResponseType(typeof(ProblemDetails), 415)]
    public async Task<IActionResult> PutActor(int id, ActorUpdateDto request, CancellationToken cancellationToken)
    {
        return await services.Actors.UpdateAsync(id, request, cancellationToken) ? NoContent() : NotFound();
    }
}
