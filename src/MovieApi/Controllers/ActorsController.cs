using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MovieApi.Data;
using MovieApi.DTOs;
using MovieApi.Models;
using MovieApi.Repositories;
using MovieApi.Security;

namespace MovieApi.Controllers;

/// <summary>Exposes standalone actor profile endpoints.</summary>
[ApiController]
[Route("api/actors")]
public class ActorsController(MovieDbContext context, IActorRepository actors) : ControllerBase
{
    /// <summary>Lists standalone actor profiles ordered by identifier.</summary>
    /// <param name="cancellationToken">Cancels work for the request.</param>
    /// <returns>The actor profiles, or an empty list.</returns>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<ActorDto>>> GetActors(CancellationToken cancellationToken)
    {
        return await actors.ListAsync(cancellationToken);
    }

    /// <summary>Reads a standalone actor profile.</summary>
    /// <param name="id">The actor identifier.</param>
    /// <param name="cancellationToken">Cancels work for the request.</param>
    /// <returns>The actor profile or HTTP 404.</returns>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ActorDto>> GetActor(int id, CancellationToken cancellationToken)
    {
        var actor = await actors.FindAsync(id, cancellationToken);

        return actor is null ? NotFound() : actor;
    }

    /// <summary>Creates an actor profile.</summary>
    /// <param name="request">The values for the new actor.</param>
    /// <param name="cancellationToken">Cancels work for the request.</param>
    /// <returns>HTTP 201 with the profile and its resource location.</returns>
    [HttpPost]
    [Authorize(Policy = CatalogAuthorization.ApiEditorPolicy)]
    public async Task<ActionResult<ActorDto>> PostActor(ActorCreateDto request, CancellationToken cancellationToken)
    {
        var actor = new Actor { Name = request.Name, BirthYear = request.BirthYear };
        actors.Add(actor);
        await context.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetActor), new { id = actor.Id }, new ActorDto(actor.Id, actor.Name, actor.BirthYear));
    }

    /// <summary>Replaces the name and birth year of an actor.</summary>
    /// <param name="id">The actor identifier.</param>
    /// <param name="request">The replacement profile fields.</param>
    /// <param name="cancellationToken">Cancels work for the request.</param>
    /// <returns>HTTP 204 on success or 404 if the actor is missing.</returns>
    [HttpPut("{id:int}")]
    [Authorize(Policy = CatalogAuthorization.ApiEditorPolicy)]
    public async Task<IActionResult> PutActor(int id, ActorUpdateDto request, CancellationToken cancellationToken)
    {
        return await actors.UpdateAsync(id, request, cancellationToken) ? NoContent() : NotFound();
    }
}
