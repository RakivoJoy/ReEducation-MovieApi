using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MovieApi.DTOs;
using MovieApi.Models;
using MovieApi.Repositories;
using MovieApi.Service.Contracts;

namespace MovieApi.Services;

/// <summary>Queries and updates actor profiles and saves new actors through the unit of work.</summary>
public sealed class ActorService(IUnitOfWork work) : IActorService
{
    public Task<List<ActorDto>> ListAsync(CancellationToken cancellationToken) =>
        work.Actors.ListAsync(cancellationToken);

    public Task<ActorDto?> FindAsync(int id, CancellationToken cancellationToken) =>
        work.Actors.FindAsync(id, cancellationToken);

    public async Task<ActorDto> CreateAsync(ActorCreateDto request, CancellationToken cancellationToken)
    {
        var actor = new Actor { Name = request.Name, BirthYear = request.BirthYear };
        work.Actors.Add(actor);
        await work.CompleteAsync(cancellationToken);
        return new ActorDto(actor.Id, actor.Name, actor.BirthYear);
    }

    public Task<bool> UpdateAsync(int id, ActorUpdateDto request, CancellationToken cancellationToken) =>
        work.Actors.UpdateAsync(id, request, cancellationToken);
}
